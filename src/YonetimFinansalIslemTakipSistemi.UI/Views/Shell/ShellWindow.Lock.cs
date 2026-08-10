using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using YonetimFinansalIslemTakipSistemi.Application.Features.Settings.UserPreferences;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Shell;

/// <summary>
/// EKRAN KİLİDİ — kabuk penceresinin kilit davranışı.
///
/// Ayrı dosyada tutuluyor: kabuk zaten sekme, gezinme ve kısayol sorumluluklarını
/// taşıyor; kilidin kendi durumu ve zamanlayıcısı var ve bunlar karışmamalı.
///
/// TASARIM KARARLARI:
/// • Kilit oturumu SONLANDIRMAZ. Ekranı örter, veriyi olduğu gibi bırakır.
///   Çıkış yapsaydı kaydedilmemiş işlem kaybolurdu — kilit güvenlik için var,
///   veri kaybettirmek için değil.
/// • Süre KULLANICI AYARINDAN gelir; 0 = kapalı ve bu varsayılandır.
/// • Sayaç yalnızca kabuk penceresindeki girdiyle sıfırlanır. Modal bir diyalog
///   açıkken kullanıcı orada çalışıyordur; kilit o sırada devreye girerse
///   diyalogun üstünü örtemez, bu yüzden pencere etkin değilken beklenir.
/// </summary>
public partial class ShellWindow
{
    private DispatcherTimer? _lockTimer;
    private DateTime         _lastActivityUtc = DateTime.UtcNow;
    private int              _lockTimeoutMinutes;
    private bool             _isLocked;

    /// <summary>Kilit ekranda mı — testler ve kapanış akışı için.</summary>
    internal bool IsLocked => _isLocked;

    private async void InitializeLock()
    {
        try
        {
            _lockTimeoutMinutes = await _services
                .GetRequiredService<GetUserPreferenceHandler>()
                .GetLockTimeoutMinutesAsync();
        }
        catch (Exception ex)
        {
            // Tercih okunamazsa kilit KAPALI kalır: kullanıcıyı beklenmedik bir
            // kilit ekranıyla karşılaştırmaktansa özelliği devre dışı bırakmak yeğdir.
            Log.Warning(ex, "Ekran kilidi süresi okunamadı; kilit devre dışı");
            _lockTimeoutMinutes = 0;
        }

        if (_lockTimeoutMinutes <= 0) return;

        // Girdi izleme: yalnızca ÖNİZLEME olaylarına bağlanır, böylece ekranların
        // kendi işleyicileri etkilenmez ve hiçbir tıklama yutulmaz.
        PreviewMouseMove    += OnUserActivity;
        PreviewMouseDown    += OnUserActivity;
        PreviewKeyDown      += OnUserActivity;
        PreviewTextInput    += OnUserActivity;

        _lastActivityUtc = DateTime.UtcNow;

        // Dakikada bir yeterli: saniyelik kontrol boşuna uyandırma yapar.
        _lockTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(20)
        };
        _lockTimer.Tick += OnLockTimerTick;
        _lockTimer.Start();

        // Pencere kapanınca zamanlayıcı durur; aksi halde kapalı pencereye tik atardı.
        Closed += (_, _) => StopLockTimer();
    }

    private void StopLockTimer()
    {
        if (_lockTimer is null) return;

        _lockTimer.Stop();
        _lockTimer.Tick -= OnLockTimerTick;
        _lockTimer       = null;
    }

    private void OnUserActivity(object sender, EventArgs e)
    {
        if (_isLocked) return;   // kilit ekranındaki yazma sayacı sıfırlamaz
        _lastActivityUtc = DateTime.UtcNow;
    }

    private void OnLockTimerTick(object? sender, EventArgs e)
    {
        if (_isLocked || _lockTimeoutMinutes <= 0) return;

        // Modal bir diyalog açıkken kabuk etkin değildir; kullanıcı orada çalışıyor
        // olabilir ve kilit o pencerenin üstünü örtemez. Kapanınca sayaç yeniden işler.
        if (!IsActive && OwnedWindowOpen()) return;

        if (DateTime.UtcNow - _lastActivityUtc < TimeSpan.FromMinutes(_lockTimeoutMinutes)) return;

        Lock();
    }

    private bool OwnedWindowOpen() => OwnedWindows.Count > 0;

    private void Lock()
    {
        _isLocked                = true;
        LockErrorText.Text       = string.Empty;
        LockPasswordBox.Password = string.Empty;

        LockUserText.Text = _services.GetService<IUserContext>() is { } ctx
            ? ctx.FullName
            : string.Empty;

        LockOverlay.Visibility = Visibility.Visible;
        LockPasswordBox.Focus();
    }

    private void LockPassword_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        e.Handled = true;
        _ = TryUnlockAsync();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e) => _ = TryUnlockAsync();

    private async Task TryUnlockAsync()
    {
        var password = LockPasswordBox.Password;

        if (string.IsNullOrEmpty(password))
        {
            LockErrorText.Text = "Şifrenizi girin.";
            return;
        }

        var userContext = _services.GetService<IUserContext>();
        if (userContext is null)
        {
            LockErrorText.Text = "Oturum bilgisi okunamadı. Oturumu kapatıp tekrar girin.";
            return;
        }

        bool verified;
        try
        {
            verified = await _services.GetRequiredService<IAuthenticationService>()
                                      .VerifyPasswordAsync(userContext.UserId, password);
        }
        catch (Exception ex)
        {
            // Veritabanına ulaşılamıyorsa kilit AÇILMAZ; "bağlantı yok" diye
            // açmak kilidi anlamsız kılardı.
            Log.Warning(ex, "Ekran kilidi doğrulaması yapılamadı");
            LockErrorText.Text = "Doğrulama yapılamadı. Bağlantınızı kontrol edin.";
            return;
        }

        if (!verified)
        {
            LockErrorText.Text       = "Şifre hatalı.";
            LockPasswordBox.Password = string.Empty;
            LockPasswordBox.Focus();
            return;
        }

        Unlock();
    }

    private void Unlock()
    {
        _isLocked                = false;
        _lastActivityUtc         = DateTime.UtcNow;
        LockPasswordBox.Password = string.Empty;
        LockErrorText.Text       = string.Empty;
        LockOverlay.Visibility   = Visibility.Collapsed;
    }

    /// <summary>
    /// Şifresini hatırlamayan kullanıcı için çıkış yolu. Kilit kaldırılır ve
    /// MEVCUT çıkış akışı çalışır — kaydedilmemiş değişiklikler yine sorulur,
    /// ikinci bir çıkış yolu üretilmez.
    /// </summary>
    private void LockLogout_Click(object sender, RoutedEventArgs e)
    {
        Unlock();
        _vm.LogoutCommand.Execute(null);
    }
}
