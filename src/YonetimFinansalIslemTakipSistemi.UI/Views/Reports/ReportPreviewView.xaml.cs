using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using YonetimFinansalIslemTakipSistemi.Application.Features.Reports.Queries.GetReport;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;
using YonetimFinansalIslemTakipSistemi.Domain.Extensions;
using YonetimFinansalIslemTakipSistemi.UI.Common;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Reports;

/// <summary>
/// Rapor önizlemesi — rapor ekranının sağ panelinde canlı durur.
///
/// Ayrı bir önizleme PENCERESİNDEN buraya taşındı (1.0.1.4). Modal pencere,
/// filtreyi düzeltmek isteyen kullanıcıyı önce pencereyi kapatmaya zorluyordu;
/// panelde önizleme filtre değiştikçe yenilenir.
///
/// GÖRÜNEN ŞEY ÇIKTININ AYNISIDIR: baskı katmanı token'ları iki temada da aynı
/// olduğu için önizleme, PDF'te ne çıkacaksa onu gösterir.
/// </summary>
public partial class ReportPreviewView : UserControl
{
    public ReportPreviewView() => InitializeComponent();

    /// <summary>
    /// Önizlemeyi verilen raporla doldurur. <c>null</c> ise boş duruma döner —
    /// eski bir raporun kalıntısını göstermek, kullanıcının güncel sandığı yanlış
    /// rakamlara bakmasına yol açardı.
    /// </summary>
    public void Show(ReportDto? report, ReportHeaderInfo? header = null)
    {
        if (report is null)
        {
            PaperScroller.Visibility = Visibility.Collapsed;
            EmptyState.Visibility    = Visibility.Visible;
            return;
        }

        EmptyState.Visibility    = Visibility.Collapsed;
        PaperScroller.Visibility = Visibility.Visible;

        // Dönem künyedeki "Tarih" satırından gelir; burada İKİNCİ KEZ yazılmaz.
        ApplyHeader(header is null
            ? new ReportHeaderInfo(null, null, DateTime.Now, "Finansal Rapor", FormatDateRange(report))
            : header with { Period = header.Period ?? FormatDateRange(report) });

        FilterSummaryText.Text = BuildFilterSummary(report);
        FilterSummaryText.Visibility = string.IsNullOrEmpty(FilterSummaryText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        SummaryGrid.Children.Clear();
        SummaryGrid.Columns = Math.Max(1, report.CurrencySummaries.Count);
        foreach (var cs in report.CurrencySummaries)
            SummaryGrid.Children.Add(BuildCurrencyCard(cs));

        TypeDataGrid.ItemsSource = report.TransactionTypeSummaries.Select(ts =>
        {
            decimal tryAmt = 0, usdAmt = 0, eurAmt = 0;
            int tryCnt = 0, usdCnt = 0, eurCnt = 0;

            foreach (var ca in ts.AmountsByCurrency)
            {
                switch (ca.Currency)
                {
                    case CurrencyType.TRY: tryAmt = ca.TotalAmount; tryCnt = ca.Count; break;
                    case CurrencyType.USD: usdAmt = ca.TotalAmount; usdCnt = ca.Count; break;
                    case CurrencyType.EUR: eurAmt = ca.TotalAmount; eurCnt = ca.Count; break;
                }
            }

            // Giriş = Borç (alan borçludur), Çıkış = Alacak (veren alacaklıdır).
            // Ekran tablosu, önizleme ve PDF/Excel bu kuralda BİRLİKTE hareket eder.
            var isInflow = ts.TransactionType.GetFinancialDirection() == FinancialDirection.Inflow;
            return new TypeRow(
                ts.TypeDisplay,
                TryBorc:   isInflow ? tryAmt : 0m,
                TryAlacak: isInflow ? 0m     : tryAmt,
                TryCount:  tryCnt,
                UsdBorc:   isInflow ? usdAmt : 0m,
                UsdAlacak: isInflow ? 0m     : usdAmt,
                UsdCount:  usdCnt,
                EurBorc:   isInflow ? eurAmt : 0m,
                EurAlacak: isInflow ? 0m     : eurAmt,
                EurCount:  eurCnt);
        }).ToList();

        if (report.TransactionDetails is { Count: > 0 })
        {
            DetailSection.Visibility = Visibility.Visible;
            DetailDataGrid.ItemsSource = report.TransactionDetails.Select(d => new DetailRow(
                d.TransactionDate.ToString("dd.MM.yyyy"),
                d.Description,
                d.TypeDisplay,
                d.CurrencyDisplay,
                d.Borc,
                d.Alacak,
                d.Balance)).ToList();
        }
        else
        {
            DetailSection.Visibility   = Visibility.Collapsed;
            DetailDataGrid.ItemsSource = null;
        }

        BuildTotalsPanel(report);
    }

    /// <summary>
    /// Künyeyi uygular. Kullanıcının "Raporda Gösterilecek Bilgiler" seçimleri
    /// burada da geçerlidir — önizleme ile PDF ayrışırsa kullanıcı gördüğünden
    /// farklı bir belge basar.
    ///
    /// İKİ TARİH, İKİ ANLAM:
    ///   "Rapor Tarihi" = belgenin üretildiği an (GeneratedAt)
    ///   "Tarih"        = filtrede seçilen dönem  (Period)
    /// </summary>
    private void ApplyHeader(ReportHeaderInfo? header)
    {
        var showLogo = header?.ShowLogo != false && header?.Logo is { Length: > 0 };

        if (showLogo)
        {
            HeaderLogo.Source     = LoadImage(header!.Logo!);
            HeaderLogo.Visibility = HeaderLogo.Source is null ? Visibility.Collapsed : Visibility.Visible;
        }
        else
        {
            HeaderLogo.Visibility = Visibility.Collapsed;
        }

        var showBy = header?.ShowGeneratedBy != false && !string.IsNullOrWhiteSpace(header?.GeneratedBy);

        GeneratedByText.Text       = showBy ? $"Oluşturan: {header!.GeneratedBy}" : string.Empty;
        GeneratedByText.Visibility = showBy ? Visibility.Visible : Visibility.Collapsed;

        if (header?.ShowGeneratedAt != false)
        {
            var stamp = header?.GeneratedAt ?? DateTime.Now;
            GeneratedAtText.Text       = $"Rapor Tarihi : {stamp:dd.MM.yyyy HH:mm}";
            GeneratedAtText.Visibility = Visibility.Visible;
        }
        else
        {
            GeneratedAtText.Visibility = Visibility.Collapsed;
        }

        var showPeriod = header?.ShowPeriod != false && !string.IsNullOrWhiteSpace(header?.Period);

        PeriodText.Text       = showPeriod ? $"Tarih : {header!.Period}" : string.Empty;
        PeriodText.Visibility = showPeriod ? Visibility.Visible : Visibility.Collapsed;
    }

    private static BitmapImage? LoadImage(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption  = BitmapCacheOption.OnLoad;   // akış kapandıktan sonra da geçerli kalsın
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            // Logo okunamazsa rapor yine gösterilir; başlık logosuz kalır.
            return null;
        }
    }

    private void BuildTotalsPanel(ReportDto report)
    {
        TotalsPanel.Child = null;
        var sp = new StackPanel { Orientation = Orientation.Vertical };

        sp.Children.Add(new TextBlock
        {
            Text       = "Genel Toplam",
            FontWeight = FontWeights.SemiBold,
            Margin     = new Thickness(0, 0, 0, 6)
        });

        foreach (var cs in report.CurrencySummaries)
        {
            var grid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });

            AddTotalCell(grid, cs.CurrencyDisplay, 0, FontWeights.SemiBold, null);
            AddTotalCell(grid, $"Giriş: {cs.TotalInflow:N2}", 1, FontWeights.Normal, PrintPositive);
            AddTotalCell(grid, $"Çıkış: {cs.TotalOutflow:N2}", 2, FontWeights.Normal, PrintNegative);
            AddTotalCell(grid, $"Net: {cs.NetBalance:N2}", 3, FontWeights.Bold, null);

            sp.Children.Add(grid);
        }

        TotalsPanel.Child = sp;
    }

    // Baskı katmanı token anahtarları. Bu iki değer LightTheme ve DarkTheme'de
    // BİREBİR AYNIDIR — kâğıt üzerindeki giriş/çıkış rakamları uygulama teması
    // ne olursa olsun çıktıdaki gibi görünür.
    private const string PrintPositive = "Theme.PrintPreview.Positive";
    private const string PrintNegative = "Theme.PrintPreview.Negative";

    private static void AddTotalCell(Grid grid, string text, int col, FontWeight weight, string? foregroundToken)
    {
        var tb = new TextBlock
        {
            Text              = text,
            FontWeight        = weight,
            Margin            = new Thickness(0, 0, 16, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        if (foregroundToken is not null)
            ThemeBrush.Apply(tb, TextBlock.ForegroundProperty, foregroundToken);
        Grid.SetColumn(tb, col);
        grid.Children.Add(tb);
    }

    private static GroupBox BuildCurrencyCard(CurrencySummaryDto cs)
    {
        var grid = new Grid { Margin = new Thickness(4) };
        for (var i = 0; i < 4; i++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        AddCardRow(grid, 0, "Toplam Giriş:", cs.TotalInflow.ToString("N2"), PrintPositive);
        AddCardRow(grid, 1, "Toplam Çıkış:", cs.TotalOutflow.ToString("N2"), PrintNegative);

        var sep = new Separator { Margin = new Thickness(0, 4, 0, 4) };
        Grid.SetRow(sep, 2);
        Grid.SetColumnSpan(sep, 2);
        grid.Children.Add(sep);

        AddCardRow(grid, 3, "Net Bakiye:", cs.NetBalance.ToString("N2"), null, bold: true);

        return new GroupBox
        {
            Header  = cs.CurrencyDisplay,
            Padding = new Thickness(8),
            Content = grid,
            Margin  = new Thickness(0, 0, 6, 0)
        };
    }

    private static void AddCardRow(Grid grid, int row, string label, string value, string? valueToken, bool bold = false)
    {
        var lblTb = new TextBlock
        {
            Text       = label,
            Margin     = new Thickness(0, 2, 0, 2),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
        };
        Grid.SetRow(lblTb, row);
        Grid.SetColumn(lblTb, 0);

        var valTb = new TextBlock
        {
            Text                = value,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin              = new Thickness(4, 2, 0, 2),
            FontWeight          = bold ? FontWeights.SemiBold : FontWeights.Normal
        };
        if (valueToken is not null)
            ThemeBrush.Apply(valTb, TextBlock.ForegroundProperty, valueToken);
        Grid.SetRow(valTb, row);
        Grid.SetColumn(valTb, 1);

        grid.Children.Add(lblTb);
        grid.Children.Add(valTb);
    }

    internal static string BuildFilterSummary(ReportDto report)
    {
        var parts = new List<string>();
        if (report.FilterTransactionType.HasValue)
            parts.Add($"Tür: {(report.FilterTransactionType == TransactionType.Giris ? "Giriş" : "Çıkış")}");
        if (report.FilterCurrencyType.HasValue)
            parts.Add($"Para Birimi: {report.FilterCurrencyType}");
        if (!string.IsNullOrWhiteSpace(report.FilterDescription))
            parts.Add($"Açıklama: \"{report.FilterDescription}\"");
        return parts.Count == 0 ? string.Empty : "Filtre: " + string.Join(" | ", parts);
    }

    internal static string FormatDateRange(ReportDto report)
    {
        if (report.StartDate.HasValue && report.EndDate.HasValue)
            return $"{report.StartDate:dd.MM.yyyy} – {report.EndDate:dd.MM.yyyy}";
        if (report.StartDate.HasValue)
            return $"{report.StartDate:dd.MM.yyyy} tarihinden itibaren";
        if (report.EndDate.HasValue)
            return $"{report.EndDate:dd.MM.yyyy} tarihine kadar";
        return "Tüm zamanlar";
    }

    // Önizleme DataGrid'i için yerel kayıt tipleri
    private sealed record TypeRow(
        string  TypeDisplay,
        decimal TryBorc,   decimal TryAlacak,  int TryCount,
        decimal UsdBorc,   decimal UsdAlacak,  int UsdCount,
        decimal EurBorc,   decimal EurAlacak,  int EurCount);

    private sealed record DetailRow(
        string  Date,
        string  Description,
        string  TypeDisplay,
        string  CurrencyDisplay,
        decimal Borc,
        decimal Alacak,
        decimal Balance);
}
