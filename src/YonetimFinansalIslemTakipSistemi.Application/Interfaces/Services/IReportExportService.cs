using YonetimFinansalIslemTakipSistemi.Application.Features.Reports.Queries.GetReport;

namespace YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

/// <summary>
/// ORTAK RAPOR KÜNYESİ — tüm PDF çıktılarının başlığı bu modelden üretilir.
///
/// Rapor kâğıda basılıp elden ele dolaştığında "bu ne raporu, hangi dönem, hangi
/// filtrelerle, kim ve ne zaman aldı" sorularının cevabı belgenin üstünde yazılı
/// olmalı; aksi halde eski bir çıktı güncel sanılabilir.
///
/// TEK MODEL: finans ve kargo raporları aynı alanları AYNI üreticiyle basar
/// (bkz. ReportPdfHeader). İki ayrı formatter tutulsaydı biri güncellenip diğeri
/// unutulurdu — nitekim kargo raporunda logo, oluşturan ve tarih hiç yoktu.
///
/// Logo BAYT olarak taşınır: Infrastructure katmanı görsel kaynak sistemine (WPF)
/// bağımlı olmamalıdır.
/// </summary>
/// İKİ TARİH, İKİ AYRI ANLAM — karıştırılmasın diye burada açıkça yazılı:
///   • <see cref="GeneratedAt"/> = RAPOR TARİHİ. Belgenin ÜRETİLDİĞİ an.
///     Eskiden "Alındığı tarih" deniyordu; aynı şey için ikinci bir isim
///     kullanmamak adına tek ad "Rapor Tarihi" olarak sabitlendi.
///   • <see cref="Period"/> = TARİH. Kullanıcının FİLTREDE seçtiği tarih aralığı.
///     Verinin hangi döneme ait olduğunu söyler.
/// Üçüncü bir tarih alanı YOKTUR ve eklenmemelidir.
public record ReportHeaderInfo(
    byte[]?  Logo,
    string?  GeneratedBy,
    DateTime GeneratedAt,
    string?  ReportTitle = null,
    string?  Period      = null,
    string?  Filters     = null,

    // ── Künyede neyin görüneceği ──────────────────────────────────────────
    // Kullanıcı rapor ekranından seçer. Varsayılan: hepsi açık — mevcut
    // çıktıların görünümü, bu seçenek eklendi diye kendiliğinden değişmez.
    // Hem finans hem kargo AYNI bayrakları AYNI üreticide uygular.
    bool ShowLogo        = true,
    bool ShowGeneratedBy = true,
    bool ShowGeneratedAt = true,
    bool ShowPeriod      = true);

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
