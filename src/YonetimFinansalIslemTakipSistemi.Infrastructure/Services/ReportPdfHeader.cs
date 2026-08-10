using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

namespace YonetimFinansalIslemTakipSistemi.Infrastructure.Services;

/// <summary>
/// TÜM PDF raporlarının ortak künye başlığı — finans ve kargo aynı üreticiyi kullanır.
///
/// Tek üretici olmasının sebebi somut: kargo raporunda logo ve oluşturan kullanıcı
/// hiç basılmıyordu, çünkü künye finans tarafına eklenmiş, kargoya ulaşmamıştı.
///
/// YERLEŞİM
///   sol   : logo
///   orta  : uygulama adı · rapor adı · Oluşturan
///   sağ   : Rapor Tarihi · Tarih          (alt alta, istenen sıra)
///   alt   : Filtreler                     (tarih HARİÇ — üstte zaten yazılı)
/// </summary>
internal static class ReportPdfHeader
{
    private const string AppTitle = "Yönetim Finansal İşlem Takip Sistemi";

    public static void Compose(IContainer container, ReportHeaderInfo? header, string fallbackTitle)
    {
        var info    = header ?? new ReportHeaderInfo(null, null, DateTime.Now);
        var title   = string.IsNullOrWhiteSpace(info.ReportTitle) ? fallbackTitle : info.ReportTitle!;
        var hasLogo = info.ShowLogo && info.Logo is { Length: > 0 };
        var filters = StripPeriod(info.Filters);

        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                if (hasLogo)
                {
                    // FitArea: en-boy oranını KORUYARAK alana sığdırır. Arka plan
                    // verilmez — PNG'nin saydamlığı korunur, beyaz kutu oluşmaz.
                    row.ConstantItem(60).AlignMiddle().MaxHeight(42).Image(info.Logo!).FitArea();
                }

                row.RelativeItem().PaddingLeft(hasLogo ? 10 : 0).Column(t =>
                {
                    t.Item().Text(AppTitle).FontSize(8).FontColor(Colors.Grey.Darken1);
                    t.Item().Text(title).FontSize(14).Bold();

                    if (info.ShowGeneratedBy && !string.IsNullOrWhiteSpace(info.GeneratedBy))
                        t.Item().PaddingTop(2).Text($"Oluşturan: {info.GeneratedBy}")
                         .FontSize(8).FontColor(Colors.Grey.Darken1);
                });

                row.ConstantItem(190).AlignRight().Column(meta =>
                {
                    // "Rapor Tarihi" ÜSTTE, "Tarih" hemen ALTINDA — istenen sıra.
                    if (info.ShowGeneratedAt)
                        meta.Item().AlignRight()
                            .Text($"Rapor Tarihi : {info.GeneratedAt:dd.MM.yyyy HH:mm}")
                            .FontSize(8).FontColor(Colors.Grey.Darken1);

                    if (info.ShowPeriod && !string.IsNullOrWhiteSpace(info.Period))
                        meta.Item().AlignRight()
                            .Text($"Tarih : {info.Period}")
                            .FontSize(8).FontColor(Colors.Grey.Darken1);
                });
            });

            // Uygulanan filtreler: çıktının hangi veri kümesini gösterdiğini söyler.
            // TARİH BURADA TEKRARLANMAZ — yukarıda "Tarih" satırında zaten var.
            if (!string.IsNullOrWhiteSpace(filters))
                col.Item().PaddingTop(3).Text($"Filtreler: {filters}")
                   .FontSize(8).Italic().FontColor(Colors.Grey.Darken1);

            col.Item().PaddingTop(4).Height(1).Background(Colors.Grey.Lighten2);
        });
    }

    /// <summary>
    /// Rapor dönemini tek biçimde yazar. Finans ve kargo AYNI ifadeyi kullanır;
    /// iki rapor yan yana konduğunda dönem satırı farklı okunmamalı.
    /// </summary>
    public static string FormatPeriod(DateTime? from, DateTime? to)
    {
        if (from.HasValue && to.HasValue) return $"{from:dd.MM.yyyy} – {to:dd.MM.yyyy}";
        if (from.HasValue)                return $"{from:dd.MM.yyyy} tarihinden itibaren";
        if (to.HasValue)                  return $"{to:dd.MM.yyyy} tarihine kadar";
        return "Tüm zamanlar";
    }

    /// <summary>
    /// Filtre özetinden TARİH parçasını ayıklar.
    ///
    /// Kargo filtre özeti "Tarih: 01.01.2026 — 31.03.2026 | Yön: Gelen | …" biçiminde
    /// üretilir ve tarihi kendi içinde taşır. Künyede "Tarih" satırı zaten olduğu için
    /// aynı bilgi iki kez görünüyordu. Ayıklama BURADA yapılır; kargo iş kuralı
    /// (FilterSummary üretimi) değiştirilmez — o özet başka yerlerde de kullanılabilir.
    /// </summary>
    internal static string? StripPeriod(string? filters)
    {
        if (string.IsNullOrWhiteSpace(filters)) return null;

        var kept = filters
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => !Regex.IsMatch(part, @"^Tarih\s*:", RegexOptions.IgnoreCase))
            .ToList();

        return kept.Count == 0 ? null : string.Join(" | ", kept);
    }
}
