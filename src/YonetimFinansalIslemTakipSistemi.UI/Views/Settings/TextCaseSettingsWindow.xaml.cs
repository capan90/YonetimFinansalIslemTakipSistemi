using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using YonetimFinansalIslemTakipSistemi.Application.Features.Settings.UserPreferences;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;
using YonetimFinansalIslemTakipSistemi.UI.Abstractions;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Settings;

/// <summary>
/// Ayarlar → Harf Duyarlılığı. Kullanıcı bazlı tercih; kaydedilince oturuma anında uygulanır.
/// </summary>
public partial class TextCaseSettingsWindow : Window
{
    private readonly IServiceProvider _services;
    private readonly IDialogService _dialogService;

    public TextCaseSettingsWindow(IServiceProvider services)
    {
        _services      = services;
        _dialogService = services.GetRequiredService<IDialogService>();
        InitializeComponent();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var handler = _services.GetRequiredService<GetUserPreferenceHandler>();

        SelectPreference(await handler.HandleAsync());
        SelectLockTimeout(await handler.GetLockTimeoutMinutesAsync());
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        // Çift tıklama koruması: işlem sürerken buton devre dışı
        SaveButton.IsEnabled = false;

        var tag = (PreferenceCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "Preserve";
        var preference = Enum.TryParse<TextCasePreference>(tag, out var parsed)
            ? parsed
            : TextCasePreference.Preserve;

        var handler = _services.GetRequiredService<SaveUserPreferenceHandler>();
        var result  = await handler.HandleAsync(preference);

        if (!result.Success)
        {
            // Başarısız kayıt: pencere açık kalır, kullanıcı tekrar deneyebilir
            SaveButton.IsEnabled = true;
            _dialogService.ShowError(result.ErrorMessage ?? "Harf duyarlılığı ayarı kaydedilemedi.");
            return;
        }

        // Kilit süresi AYRI kaydedilir: iki ayar bağımsızdır ve biri başarısız
        // olduğunda diğerinin kaydı geri alınmaz.
        var lockMinutes = int.TryParse((LockTimeoutCombo.SelectedItem as ComboBoxItem)?.Tag as string, out var m)
            ? m
            : 0;

        var lockResult = await handler.SaveLockTimeoutAsync(lockMinutes);

        if (!lockResult.Success)
        {
            SaveButton.IsEnabled = true;
            _dialogService.ShowError(lockResult.ErrorMessage ?? "Ekran kilidi ayarı kaydedilemedi.");
            return;
        }

        // Başarı mesajı kısaca gösterilir, ardından pencere otomatik kapanır
        // (CargoNotificationPreviewWindow ile aynı desen)
        StatusText.Text       = "Ayarlar kaydedildi.";
        StatusText.Visibility = Visibility.Visible;
        await Task.Delay(800);
        DialogResult = true;
        Close();
    }

    private void SelectPreference(TextCasePreference preference)
    {
        var tag = preference.ToString();
        foreach (ComboBoxItem item in PreferenceCombo.Items)
        {
            if (item.Tag as string == tag)
            {
                PreferenceCombo.SelectedItem = item;
                return;
            }
        }
        PreferenceCombo.SelectedIndex = 0; // fallback: Olduğu Gibi
    }

    /// <summary>
    /// Kayıtlı süre listede yoksa (elle başka bir değer girilmişse) EN YAKIN
    /// seçenek değil "Kapalı" gösterilmez — kullanıcının ayarını yanlış yansıtmamak
    /// için listeye eklenir ve seçilir.
    /// </summary>
    private void SelectLockTimeout(int minutes)
    {
        foreach (ComboBoxItem item in LockTimeoutCombo.Items)
        {
            if (item.Tag as string == minutes.ToString())
            {
                LockTimeoutCombo.SelectedItem = item;
                return;
            }
        }

        var custom = new ComboBoxItem { Content = $"{minutes} dakika", Tag = minutes.ToString() };
        LockTimeoutCombo.Items.Add(custom);
        LockTimeoutCombo.SelectedItem = custom;
    }
}
