using Microsoft.Extensions.DependencyInjection;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

namespace YonetimFinansalIslemTakipSistemi.UI.Common;

/// <summary>
/// Künyede hangi bilgilerin görüneceği — rapor ekranındaki onay kutularının karşılığı.
///
/// Ayrı bir tercih sistemi DEĞİLDİR: rapor şablonunun filtre durumuyla birlikte
/// saklanır (bkz. ReportFilterState). Böylece "Aylık kasa özeti" şablonu hangi
/// künye bilgileriyle basılacağını da hatırlar.
/// </summary>
public record ReportHeaderOptions(
    bool ShowLogo        = true,
    bool ShowGeneratedBy = true,
    bool ShowGeneratedAt = true,
    bool ShowPeriod      = true)
{
    public static readonly ReportHeaderOptions All = new();
}

/// <summary>
/// Rapor künyesini kuran TEK yer. Finans ve kargo ekranları buradan geçer;
/// logo kaynağı, oluşturan kullanıcı ve zaman damgası iki raporda ayrışamaz.
///
/// Daha önce künye yalnızca finans ekranında kuruluyordu ve kargo dışa aktarma
/// çağrısı künyeyi hiç geçmiyordu — kargo PDF'i bu yüzden logosuz ve
/// "oluşturan" bilgisi olmadan basılıyordu.
/// </summary>
public static class ReportHeader
{
    public static ReportHeaderInfo Build(
        IServiceProvider      services,
        string                reportTitle,
        string?               period,
        string?               filters,
        ReportHeaderOptions?  options = null)
    {
        var opt = options ?? ReportHeaderOptions.All;

        return new ReportHeaderInfo(
            Logo:            opt.ShowLogo ? CompanyLogo.Load() : null,
            GeneratedBy:     services.GetService<IUserContext>()?.FullName,
            GeneratedAt:     DateTime.Now,
            ReportTitle:     reportTitle,
            Period:          period,
            Filters:         filters,
            ShowLogo:        opt.ShowLogo,
            ShowGeneratedBy: opt.ShowGeneratedBy,
            ShowGeneratedAt: opt.ShowGeneratedAt,
            ShowPeriod:      opt.ShowPeriod);
    }
}
