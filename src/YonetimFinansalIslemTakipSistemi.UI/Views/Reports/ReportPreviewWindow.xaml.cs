using System.Windows;
using YonetimFinansalIslemTakipSistemi.Application.Features.Reports.Queries.GetReport;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Reports;

/// <summary>
/// Rapor önizleme penceresi.
///
/// 1.0.1.4'te önizleme kısa bir süre rapor ekranının sağ panelinde canlı durdu;
/// manuel testte rapor çalışma alanını daralttığı ve kullanımı zorlaştırdığı
/// görülünce ayrı pencereye GERİ ALINDI.
///
/// Pencere yalnızca BARINDIRIR: içerik <see cref="ReportPreviewView"/>'dadır.
/// Böylece önizleme görünümü tek yerde tanımlı kalır.
///
/// DIŞA AKTARMA BURADA DEĞİL: PDF/Excel/CSV/Pano rapor ekranındaki "Dışa Aktar"
/// menüsünden yapılır. Önizleme açmadan da dışa aktarılabilir; iki işlev
/// birbirine bağlı değildir.
/// </summary>
public partial class ReportPreviewWindow : Window
{
    public ReportPreviewWindow(ReportDto report, ReportHeaderInfo? header = null)
    {
        InitializeComponent();
        Preview.Show(report, header);
    }
}
