using YonetimFinansalIslemTakipSistemi.Application.Features.CashTransactions.Queries.GetCurrentBalances;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;

namespace YonetimFinansalIslemTakipSistemi.Application.Features.CashTransactions.Queries.GetConsolidatedBalance;

/// <summary>
/// Üç para birimindeki bakiyenin TL karşılığı toplamı.
///
/// Üç ayrı rakama bakıp kafadan toplamak mümkün değildi; "elimizde toplam ne kadar
/// var" sorusunun tek bir cevabı olsun diye eklendi.
///
/// ÇEVRİM KURU İŞ KURALIDIR, bu yüzden açıkça yazılıyor:
/// • Kullanılan kur, her para birimi için KAYITLI EN SON kurdur.
/// • DÖVİZ ALIŞ kuru kullanılır — elde tutulan dövizin bozdurulduğunda getireceği
///   tutar budur; satış kuru kurumun döviz alırken ödediği fiyattır.
/// • Bir para biriminin kuru hiç girilmemişse o bakiye toplama KATILMAZ ve bu
///   durum çağırana bildirilir. Eksik kuru 1 varsaymak ya da sessizce atlamak,
///   olduğundan farklı bir toplam gösterirdi.
/// </summary>
public class GetConsolidatedBalanceHandler
{
    private readonly GetCurrentBalancesHandler _balancesHandler;
    private readonly IExchangeRateRepository   _rateRepository;

    public GetConsolidatedBalanceHandler(
        GetCurrentBalancesHandler balancesHandler,
        IExchangeRateRepository   rateRepository)
    {
        _balancesHandler = balancesHandler;
        _rateRepository  = rateRepository;
    }

    public async Task<ConsolidatedBalanceDto> HandleAsync()
    {
        var balances = await _balancesHandler.HandleAsync();

        var usdRate = await LatestRateAsync(CurrencyType.USD);
        var eurRate = await LatestRateAsync(CurrencyType.EUR);

        var total   = balances.TlBalance;
        var missing = new List<string>();

        if (balances.UsdBalance != 0m)
        {
            if (usdRate is null) missing.Add("USD");
            else                 total += balances.UsdBalance * usdRate.Value.Rate;
        }

        if (balances.EurBalance != 0m)
        {
            if (eurRate is null) missing.Add("EUR");
            else                 total += balances.EurBalance * eurRate.Value.Rate;
        }

        // Kur tarihi olarak çevrimde KULLANILAN en eski tarih bildirilir: toplam
        // ancak en bayat kur kadar günceldir, kullanıcı bunu görmeli.
        var rateDates = new DateTime?[] { usdRate?.Date, eurRate?.Date }
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();

        return new ConsolidatedBalanceDto(
            TotalInTry:     total,
            RateDate:       rateDates.Count == 0 ? null : rateDates.Min(),
            MissingRates:   missing,
            UsedUsdRate:    usdRate?.Rate,
            UsedEurRate:    eurRate?.Rate);
    }

    private async Task<(decimal Rate, DateTime Date)?> LatestRateAsync(CurrencyType currency)
    {
        var rates = await _rateRepository.GetFilteredAsync(null, null, currency);

        var latest = rates.OrderByDescending(r => r.RateDate).FirstOrDefault();

        return latest is null ? null : (latest.ForexBuying, latest.RateDate);
    }
}

/// <summary>
/// Konsolide varlık sonucu. <see cref="MissingRates"/> doluysa toplam EKSİKTİR ve
/// ekran bunu kullanıcıya söylemek zorundadır.
/// </summary>
public record ConsolidatedBalanceDto(
    decimal              TotalInTry,
    DateTime?            RateDate,
    IReadOnlyList<string> MissingRates,
    decimal?             UsedUsdRate,
    decimal?             UsedEurRate)
{
    public bool IsComplete => MissingRates.Count == 0;
}
