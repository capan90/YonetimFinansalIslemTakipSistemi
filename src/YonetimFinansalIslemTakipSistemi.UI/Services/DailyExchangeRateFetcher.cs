using Serilog;
using YonetimFinansalIslemTakipSistemi.Application.Features.ExchangeRates.Commands.FetchTcmbExchangeRates;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

namespace YonetimFinansalIslemTakipSistemi.UI.Services;

/// <summary>
/// TCMB kurlarını GÜNDE BİR KEZ kendiliğinden çeker.
///
/// Kur çekme mantığı zaten vardı ama yalnızca Kur ekranındaki düğmeye basılınca
/// çalışıyordu; kimse basmazsa kur girilmemiş kalıyordu. Bu sınıf aynı işleyiciyi
/// açılışta çağırır — YENİ BİR ÇEKME YOLU ÜRETMEZ.
///
/// Kurallar:
/// • Günde bir kez. Aynı gün ikinci açılışta TCMB'ye tekrar gidilmez; işaret
///   uygulama ayarlarında (application_settings) tutulur, yani ilk açan kimse
///   onun çekmesi herkes için yeterlidir.
/// • SESSİZ ÇALIŞIR. Başarısızlık kullanıcıya diyalog açmaz; TCMB erişilemiyor
///   olabilir ve bu, uygulamayı kullanmaya engel değildir. Hata loglanır.
/// • Kullanıcının elle giriş yetkisi ve Kur ekranındaki düğme aynen kalır.
/// </summary>
public class DailyExchangeRateFetcher
{
    /// <summary>Son otomatik çekmenin tarihi. Anahtar-değer ayar tablosunda tutulur.</summary>
    private const string LastFetchKey = "ExchangeRates:LastAutoFetchDate";

    private readonly FetchTcmbExchangeRatesHandler _handler;
    private readonly IApplicationSettingRepository _settings;
    private readonly IUserContext                  _userContext;

    public DailyExchangeRateFetcher(
        FetchTcmbExchangeRatesHandler handler,
        IApplicationSettingRepository settings,
        IUserContext                  userContext)
    {
        _handler     = handler;
        _settings    = settings;
        _userContext = userContext;
    }

    /// <summary>
    /// Gerekiyorsa kurları çeker. Çekildiyse true döner (çağıran ekranını tazeleyebilir).
    /// Hiçbir durumda dışarı istisna sızdırmaz.
    /// </summary>
    public async Task<bool> FetchIfDueAsync()
    {
        try
        {
            var today = DateTime.Today;

            if (await AlreadyFetchedTodayAsync(today))
                return false;

            var result = await _handler.HandleAsync(today);

            if (!result.Success)
            {
                // Hafta sonu/tatilde TCMB o güne kur yayımlamaz — bu bir hata değildir.
                Log.Information("TCMB kuru otomatik çekilemedi: {Reason}", result.ErrorMessage);
                return false;
            }

            // İşaret YALNIZCA başarıda yazılır: başarısız günde yarın tekrar denenir.
            await _settings.UpsertAsync(LastFetchKey, today.ToString("yyyy-MM-dd"),
                                        isEncrypted: false, _userContext.UserId);

            Log.Information("TCMB kuru otomatik çekildi: {Count} kayıt ({Date:dd.MM.yyyy})",
                            result.Data!.SavedCount, result.Data.RateDate);

            return result.Data.SavedCount > 0;
        }
        catch (Exception ex)
        {
            // Açılışı hiçbir koşulda engellemez.
            Log.Warning(ex, "TCMB kuru otomatik çekme adımı başarısız");
            return false;
        }
    }

    private async Task<bool> AlreadyFetchedTodayAsync(DateTime today)
    {
        var setting = await _settings.GetByKeyAsync(LastFetchKey);

        return DateTime.TryParse(setting?.Value, out var last) && last.Date == today;
    }
}
