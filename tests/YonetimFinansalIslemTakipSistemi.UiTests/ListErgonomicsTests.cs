using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using YonetimFinansalIslemTakipSistemi.UI.Common;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// LİSTE ERGONOMİSİ — kırpılan hücreler (Faz G2).
///
/// UX raporunun B-22 bulgusu: "sütun metinleri kırpılıyor, ipucu yok".
///
/// Ölçüldüğünde altyapının ZATEN kurulu olduğu görüldü (EllipsisCell +
/// TextTrimmingToolTip ekli özelliği). Eksik olan KAPSAMDI: 145 metin
/// kolonundan 28'i ne kırpma ne ipucu taşıyordu — üstelik çoğu SAYISAL
/// kolondu.
///
/// Kırpılan bir TUTAR, kırpılan bir kelimeden tehlikelidir: "1.234.567,89"
/// dar kolonda sessizce "1.234.5" gibi görünür ve kullanıcı bunu gerçek
/// değer sanar. WPF varsayılanı üç nokta bile koymaz.
/// </summary>
public class ListErgonomicsTests
{
    private static IEnumerable<string> ScreenMarkupFiles() =>
        Directory.EnumerateFiles(
                Path.Combine(UiSourceLocator.UiProjectDirectory, "Views"), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

    private static readonly Regex ColumnPattern = new(
        @"<DataGridTextColumn\b(?:[^>]*?/>|[^>]*?>[\s\S]*?</DataGridTextColumn>)", RegexOptions.Compiled);

    /// <summary>
    /// BEKÇİ: her metin kolonu ya kırpma+ipucu taşıyan ortak bir hücre
    /// stilinden türemeli ya da kendi kırpmasını tanımlamalı.
    ///
    /// Kapsam dışı kalan bir kolon SESSİZCE veri gizler: kullanıcı değerin
    /// kesildiğini fark etmez.
    /// </summary>
    [Fact]
    public void Her_metin_kolonu_kirpma_ve_ipucu_kapsaminda()
    {
        string[] coveredStyles = ["EllipsisCell", "NumericCell", "Print.", "TextTrimming"];

        var gaps = new List<string>();

        foreach (var file in ScreenMarkupFiles())
        {
            var markup = Regex.Replace(
                File.ReadAllText(file, Encoding.UTF8), @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

            foreach (Match m in ColumnPattern.Matches(markup))
            {
                var column = m.Value;
                if (coveredStyles.Any(s => column.Contains(s, StringComparison.Ordinal))) continue;

                var header = Regex.Match(column, @"Header=""([^""]*)""");
                gaps.Add($"{Path.GetFileName(file)}: {(header.Success ? header.Groups[1].Value : "?")}");
            }
        }

        Assert.True(gaps.Count == 0,
            "Kırpma/ipucu kapsamı dışında kolon:\n  " + string.Join("\n  ", gaps));
    }

    /// <summary>
    /// Sayısal hücre stili kırpma VE ipucu taşımalı. Bu stil tüm tutar
    /// kolonlarının tek kaynağı; buradaki bir eksik onlarca kolona yayılır.
    /// </summary>
    [Fact]
    public void Sayisal_hucre_stili_kirpma_ve_ipucu_tasiyor() => ThemeTestHost.Run(() =>
    {
        var style = (Style)WpfApp.Current.FindResource("NumericCell");

        var setters = style.Setters.OfType<Setter>().ToList();

        Assert.Contains(setters, s => s.Property == TextBlock.TextTrimmingProperty);
        Assert.Contains(setters, s => s.Property == TextTrimmingToolTip.EnabledProperty
                                      && Equals(s.Value, true));
    });

    [Fact]
    public void Metin_hucre_stili_kirpma_ve_ipucu_tasiyor() => ThemeTestHost.Run(() =>
    {
        var style = (Style)WpfApp.Current.FindResource("EllipsisCell");

        var setters = style.Setters.OfType<Setter>().ToList();

        Assert.Contains(setters, s => s.Property == TextBlock.TextTrimmingProperty);
        Assert.Contains(setters, s => s.Property == TextTrimmingToolTip.EnabledProperty
                                      && Equals(s.Value, true));
    });

    // ── İpucu davranışı: ölçülür, varsayılmaz ────────────────────────────

    /// <summary>
    /// Ölçüm barındırıcı thread'inde TAMAMLANIR: WPF nesneleri thread'e
    /// bağlıdır, ToolTip'i dışarıdan okumak erişim hatası verir.
    /// </summary>
    private static string? ToolTipOf(string text, double width) => ThemeTestHost.Run(() =>
    {
        var block = new TextBlock
        {
            Text  = text,
            Style = (Style)WpfApp.Current.FindResource("EllipsisCell")
        };

        // Ekli özellik SizeChanged dinliyor — olay ancak GERÇEK bir yerleşim
        // geçişinde tetiklenir; kopuk Measure/Arrange yetmez.
        var host   = new Border { Child = block, Width = width };
        var window = new Window { Content = host, Width = width + 40, Height = 120 };

        window.Show();
        window.UpdateLayout();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(
            () => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);

        // İpucu ToolTipService ekli özelliğine yazılır, FrameworkElement.ToolTip'e değil
        var toolTip = ToolTipService.GetToolTip(block)?.ToString();

        window.Close();
        return toolTip;
    });

    /// <summary>
    /// Metin sığmıyorsa ipucu KURULUR — tam değer erişilebilir kalır.
    /// </summary>
    [Fact]
    public void Kirpilan_metinde_ipucu_var()
    {
        var toolTip = ToolTipOf("Çok uzun bir firma adı — dar kolona kesinlikle sığmaz", width: 60);

        Assert.NotNull(toolTip);
        Assert.Contains("Çok uzun", toolTip!, StringComparison.Ordinal);
    }

    /// <summary>
    /// Metin SIĞIYORSA ipucu kurulmaz. Her hücreye koşulsuz balon koymak
    /// gürültüdür: zaten okunabilen değerde fare üstüne gelince kutu çıkar.
    /// </summary>
    [Fact]
    public void Sigan_metinde_ipucu_yok()
    {
        Assert.Null(ToolTipOf("Kısa", width: 400));
    }

    // ── Kayıt sayacı (Faz G3) ────────────────────────────────────────────

    /// <summary>
    /// Her liste ekranı kaç kayıt gösterdiğini söylemeli. Kullanıcı ekrandaki
    /// satırı saymak zorunda kalmamalı.
    /// </summary>
    [Theory]
    [InlineData("Views", "CashTransactions", "CashTransactionsScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoShipmentListScreen.xaml")]
    [InlineData("Views", "Cargo", "CompanyDirectoryListScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoCompanyListScreen.xaml")]
    [InlineData("Views", "WhatsApp", "WhatsAppContactListScreen.xaml")]
    [InlineData("Views", "Mail", "MailContactListScreen.xaml")]
    [InlineData("Views", "Users", "UserManagementScreen.xaml")]
    [InlineData("Views", "AuditLogs", "AuditLogScreen.xaml")]
    public void Liste_kac_kayit_gosterdigini_soyluyor(params string[] path)
    {
        var markup = Regex.Replace(
            File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8),
            @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

        // Metin ya doğrudan XAML'de ya da ViewModel'in özet dizesinde
        // (Nakit İşlemler borç/alacak toplamını da eklediği için orada üretiliyor).
        var shown = markup.Contains("Gösterilen:", StringComparison.Ordinal)
                 || markup.Contains("ListSummary", StringComparison.Ordinal);

        Assert.True(shown, $"{path[^1]}: kaç kayıt gösterildiği yazmıyor.");
    }

    /// <summary>
    /// ViewModel'de üretilen özet de aynı dili kullanmalı.
    /// </summary>
    [Fact]
    public void Viewmodel_ozeti_de_gosterilen_diyor()
    {
        var vm = File.ReadAllText(Path.Combine(UiSourceLocator.UiProjectDirectory,
            "ViewModels", "CashTransactions", "CashTransactionListViewModel.cs"), Encoding.UTF8);

        Assert.Contains("Gösterilen:", vm, StringComparison.Ordinal);
    }

    /// <summary>
    /// SAYININ NEYİ TEMSİL ETTİĞİ AÇIK OLMALI.
    ///
    /// "Toplam 37 kayıt" filtreli bir listede yanıltır: kullanıcı bunu
    /// "sistemde 37 kayıt var" diye okur. Sayaç FİLTRE UYGULANDIKTAN SONRA
    /// görüneni saydığı için hem metin hem ipucu bunu söylemeli.
    /// </summary>
    [Theory]
    [InlineData("Views", "Cargo", "CargoShipmentListScreen.xaml")]
    [InlineData("Views", "Cargo", "CompanyDirectoryListScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoCompanyListScreen.xaml")]
    [InlineData("Views", "WhatsApp", "WhatsAppContactListScreen.xaml")]
    [InlineData("Views", "Mail", "MailContactListScreen.xaml")]
    [InlineData("Views", "Users", "UserManagementScreen.xaml")]
    [InlineData("Views", "AuditLogs", "AuditLogScreen.xaml")]
    public void Sayacin_filtreli_gorunumu_temsil_ettigi_yaziyor(params string[] path)
    {
        var markup = File.ReadAllText(
            Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8);

        var strip = Regex.Match(markup,
            @"<Border[^>]*ListSummaryStrip[\s\S]*?</Border>").Value;

        Assert.NotEmpty(strip);
        Assert.Contains("Filtre uygulandıktan sonra", strip, StringComparison.Ordinal);
    }

    /// <summary>
    /// "Toplam" kelimesi sayaç metninde KULLANILMAMALI — filtreli listede
    /// veritabanı toplamı sanılır.
    /// </summary>
    [Fact]
    public void Sayac_metninde_yaniltici_toplam_ifadesi_yok()
    {
        var violations = new List<string>();

        foreach (var file in ScreenMarkupFiles())
        {
            var markup = Regex.Replace(
                File.ReadAllText(file, Encoding.UTF8), @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

            foreach (Match m in Regex.Matches(markup, @"StringFormat='([^']*kayıt[^']*)'"))
                if (m.Groups[1].Value.Contains("Toplam", StringComparison.Ordinal))
                    violations.Add($"{Path.GetFileName(file)}: {m.Groups[1].Value}");
        }

        Assert.True(violations.Count == 0,
            "Filtreli sayaçta 'Toplam' yanıltıcı:\n  " + string.Join("\n  ", violations));
    }

    /// <summary>
    /// Nakit ekranındaki şerit borç/alacak toplamı da gösterir. Bu, üstteki
    /// BAKİYE KARTLARINDAN farklı bir şeydir (kartlar filtreden bağımsız,
    /// kümülatif). Ayrım kaybolursa kullanıcı iki sayıyı karşılaştırıp
    /// "tutmuyor" der. G3'te yeni bir toplam kavramı ÜRETİLMEDİ.
    /// </summary>
    [Fact]
    public void Nakit_seridi_bakiye_kartlarindan_ayrildigini_soyluyor()
    {
        var markup = File.ReadAllText(Path.Combine(UiSourceLocator.UiProjectDirectory,
            "Views", "CashTransactions", "CashTransactionsScreen.xaml"), Encoding.UTF8);

        Assert.Contains("kartlar filtreden bağımsız", markup, StringComparison.Ordinal);
        Assert.Contains("ListSummary", markup, StringComparison.Ordinal);
    }

    // ── Liste davranış tutarlılığı (Faz G10) ─────────────────────────────

    private static string GridMarkup(params string[] path)
    {
        var markup = Regex.Replace(
            File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8),
            @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

        var m = Regex.Match(markup, @"<DataGrid\b[\s\S]*?(?:/>|>)");
        return m.Value;
    }

    /// <summary>
    /// Listeler TEK SEÇİM olmalı.
    ///
    /// WPF varsayılanı Extended'dır: kullanıcı Ctrl/Shift ile birden çok satır
    /// seçebilir. Ama hiçbir ekranda toplu işlem yok — Sil/Düzenle tek kayıt
    /// üzerinde çalışıyor. Çoklu seçime izin vermek "5 satır seçtim, Sil'e
    /// bastım, biri silindi" gibi sessiz bir yanlış anlama üretir.
    /// </summary>
    [Theory]
    [InlineData("Views", "CashTransactions", "CashTransactionsScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoShipmentListScreen.xaml")]
    [InlineData("Views", "Cargo", "CompanyDirectoryListScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoCompanyListScreen.xaml")]
    [InlineData("Views", "WhatsApp", "WhatsAppContactListScreen.xaml")]
    [InlineData("Views", "Mail", "MailContactListScreen.xaml")]
    [InlineData("Views", "Users", "UserManagementScreen.xaml")]
    [InlineData("Views", "AuditLogs", "AuditLogScreen.xaml")]
    [InlineData("Views", "SystemLogs", "SystemLogsScreen.xaml")]
    [InlineData("Views", "ExchangeRates", "ExchangeRateScreen.xaml")]
    public void Listeler_tek_secim(params string[] path)
    {
        Assert.Contains(@"SelectionMode=""Single""", GridMarkup(path), StringComparison.Ordinal);
    }

    /// <summary>
    /// Listeler salt okunur ve satır eklenemez olmalı — kayıt formdan açılır.
    /// DataGrid'in kendi satır ekleme yeteneği açık kalırsa listenin sonunda
    /// boş bir satır belirir ve kullanıcı oraya yazmayı dener.
    /// </summary>
    [Theory]
    [InlineData("Views", "CashTransactions", "CashTransactionsScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoShipmentListScreen.xaml")]
    [InlineData("Views", "Cargo", "CompanyDirectoryListScreen.xaml")]
    [InlineData("Views", "Cargo", "CargoCompanyListScreen.xaml")]
    [InlineData("Views", "WhatsApp", "WhatsAppContactListScreen.xaml")]
    [InlineData("Views", "Mail", "MailContactListScreen.xaml")]
    [InlineData("Views", "Users", "UserManagementScreen.xaml")]
    [InlineData("Views", "AuditLogs", "AuditLogScreen.xaml")]
    [InlineData("Views", "SystemLogs", "SystemLogsScreen.xaml")]
    [InlineData("Views", "ExchangeRates", "ExchangeRateScreen.xaml")]
    public void Listeler_salt_okunur_ve_satir_eklenemez(params string[] path)
    {
        var grid = GridMarkup(path);

        Assert.Contains(@"IsReadOnly=""True""", grid, StringComparison.Ordinal);
        Assert.Contains(@"CanUserAddRows=""False""", grid, StringComparison.Ordinal);
    }

    // ── Kolon gizleme: KULLANICININ kararı ───────────────────────────────

    /// <summary>
    /// BOŞ KOLON OTOMATİK GİZLENMEZ — bilinçli karar (Faz G2).
    ///
    /// Bir kolonun "anlamsız" olduğu ancak o anki VERİ KÜMESİNE bakılarak
    /// söylenebilir; filtre değişince aynı kolon dolabilir. Otomatik gizleme
    /// kolonların gözden kaybolup geri gelmesine yol açardı.
    ///
    /// Daha önemlisi: kullanıcının KENDİ kolon düzeni var ve kalıcı olarak
    /// saklanıyor (UserGridLayout + sütun başlığı sağ tık menüsü + "Gizlenen
    /// Kolonlar" bölümü + "Varsayılan Tasarıma Dön"). Otomatik gizleme o
    /// tercihi ezerdi.
    ///
    /// Bu test mevcut MANUEL mekanizmanın yerinde durduğunu sabitler.
    /// </summary>
    [Fact]
    public void Kolon_gizleme_kullanicinin_kontrolunde()
    {
        var code = File.ReadAllText(Path.Combine(UiSourceLocator.UiProjectDirectory,
            "Views", "CashTransactions", "CashTransactionsScreen.xaml.cs"), Encoding.UTF8);

        Assert.Contains("Gizlenen Kolonlar", code, StringComparison.Ordinal);
        Assert.Contains("Varsayılan Tasarıma Dön", code, StringComparison.Ordinal);
        Assert.Contains("SaveGridLayoutAsync", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Otomatik gizleme kodu EKLENMEMELİ: kullanıcı tercihini ezmemesi için
    /// bilinçli olarak yapılmadı.
    /// </summary>
    [Fact]
    public void Otomatik_bos_kolon_gizleme_yok()
    {
        var violations = new List<string>();

        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(UiSourceLocator.UiProjectDirectory, "Views"), "*.xaml.cs", SearchOption.AllDirectories))
        {
            var code = Regex.Replace(File.ReadAllText(file, Encoding.UTF8), @"//[^\r\n]*", string.Empty);

            if (Regex.IsMatch(code, @"(AutoHide|HideEmptyColumns|BosKolonGizle)"))
                violations.Add(Path.GetFileName(file));
        }

        Assert.True(violations.Count == 0,
            "Otomatik kolon gizleme eklenmiş — kullanıcının kolon düzenini ezer: " + string.Join(", ", violations));
    }
}
