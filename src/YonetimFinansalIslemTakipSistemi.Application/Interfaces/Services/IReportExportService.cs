using YonetimFinansalIslemTakipSistemi.Application.Features.Reports.Queries.GetReport;

namespace YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

/// <summary>
/// Raporun kim tarafından, ne zaman ve hangi kurum adına üretildiği.
///
/// Rapor kâğıda basılıp elden ele dolaştığında "bunu kim, ne zaman aldı" sorusunun
/// cevabı belgenin üstünde yazılı olmalı; aksi halde eski bir çıktı güncel sanılabilir.
/// Logo BAYT olarak taşınır — Infrastructure katmanı görsel kaynak sistemine (WPF)
/// bağımlı olmamalıdır.
/// </summary>
public record ReportHeaderInfo(
    byte[]?  Logo,
    string?  GeneratedBy,
    DateTime GeneratedAt);

/// <summary>
/// Rapor dışa aktarma sözleşmesi. Infrastructure katmanı QuestPDF ve ClosedXML ile implemente eder.
/// </summary>
public interface IReportExportService
{
    void ExportToPdf(ReportDto report, string filePath, ReportHeaderInfo? header = null);
    void ExportToExcel(ReportDto report, string filePath, ReportHeaderInfo? header = null);

    /// <summary>CSV dosyası — Excel'e ihtiyaç duymayan sistemlere aktarım için.</summary>
    void ExportToCsv(ReportDto report, string filePath);

    /// <summary>
    /// Raporun ayraçlı metin hâli. Panoya kopyalama sekme ayracıyla bunu kullanır;
    /// böylece Excel'e yapıştırıldığında hücrelere düzgün dağılır. CSV dosyası da
    /// aynı üreticiden gelir — iki ayrı biçimlendirme kodu tutulmaz.
    /// </summary>
    string BuildDelimitedText(ReportDto report, string delimiter);
}
