using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// BOŞ / HATA DURUM DESENİ (Faz G5).
///
/// UX raporunun B-13 bulgusu: "yükleniyor / boş / hata halleri tutarsız".
///
/// Ölçüldüğünde durum şuydu: boş durum 6 liste ekranında vardı, 4'ünde
/// yoktu; hata şeridi 2 ekranda ayrı ayrı yazılmıştı.
///
/// İKİNCİ ALTYAPI ÜRETİLMEDİ. Boş durum zaten ortak bir stile (EmptyStateText)
/// sahipti — eksik olan kapsamdı. Hata şeridi ortak stile alındı ve TEKRAR
/// DENEME YOLU olarak MEVCUT yenileme mekanizması gösterildi (F5 / şerit
/// düğmesi); ayrı bir "Tekrar Dene" düğmesi eklenmedi, çünkü ikinci bir
/// yenileme yolu hangisinin ne yaptığı sorusunu doğururdu.
/// </summary>
public class StatePatternTests
{
    private static string Markup(params string[] path) =>
        File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8);

    // ── Boş durum ────────────────────────────────────────────────────────

    /// <summary>
    /// Her liste ekranı boşken ne olduğunu SÖYLEMELİ. Boş bir kutu,
    /// "yükleniyor mu, hata mı, gerçekten boş mu" sorusunu cevapsız bırakır.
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
    public void Liste_bos_durumunu_soyluyor(params string[] path)
    {
        Assert.Contains("EmptyStateText", Markup(path), StringComparison.Ordinal);
    }

    /// <summary>
    /// Boş durum TEK stilden gelmeli. Ekran içinde ayrı ayrı biçimlendirilirse
    /// aynı hâl her ekranda farklı görünür.
    /// </summary>
    [Fact]
    public void Bos_durum_ortak_stilden_geliyor() => ThemeTestHost.Run(() =>
    {
        Assert.True(WpfApp.Current.TryFindResource("EmptyStateText") is Style,
            "EmptyStateText stili yok.");
    });

    /// <summary>
    /// Boş durum yalnızca liste GERÇEKTEN boşken görünmeli — tetikleyici
    /// öğe sayısına bağlı olmalı.
    /// </summary>
    [Theory]
    [InlineData("Views", "CashTransactions", "CashTransactionsScreen.xaml")]
    [InlineData("Views", "AuditLogs", "AuditLogScreen.xaml")]
    [InlineData("Views", "SystemLogs", "SystemLogsScreen.xaml")]
    [InlineData("Views", "ExchangeRates", "ExchangeRateScreen.xaml")]
    public void Bos_durum_ogesayisina_bagli(params string[] path)
    {
        var markup = Markup(path);

        Assert.Matches(@"DataTrigger Binding=""\{Binding Items\.Count, ElementName=\w+\}"" Value=""0""", markup);
    }

    // ── Hata durumu ──────────────────────────────────────────────────────

    [Fact]
    public void Hata_seridi_ortak_stilden_geliyor() => ThemeTestHost.Run(() =>
    {
        var style = WpfApp.Current.TryFindResource("ErrorStrip") as Style;
        Assert.True(style is not null, "ErrorStrip stili yok.");
    });

    /// <summary>
    /// Hata şeridini gösteren ekranlar ortak stili kullanmalı; biçim ve
    /// gizlenme kuralı kopyalanmamalı.
    /// </summary>
    [Theory]
    [InlineData("Views", "Analysis", "AnalysisScreen.xaml")]
    [InlineData("Views", "Reports", "ReportScreen.xaml")]
    public void Hata_gosteren_ekran_ortak_stili_kullaniyor(params string[] path)
    {
        var markup = Markup(path);

        Assert.Contains(@"Style=""{StaticResource ErrorStrip}""", markup, StringComparison.Ordinal);

        // Eski kopyalanmış gizleme kuralı kalmamalı
        Assert.DoesNotContain(@"DataTrigger Binding=""{Binding ErrorMessage}"" Value=""{x:Null}""",
            markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// KULLANICIYI BLOKLAMAZ: hata modal diyalogla değil, ekranın içinde
    /// gösterilir. Modal olsaydı kullanıcı filtresini düzeltip yeniden
    /// deneyemez, sekme bile değiştiremezdi.
    /// </summary>
    [Fact]
    public void Hata_seridi_metin_ogesi_modal_degil() => ThemeTestHost.Run(() =>
    {
        var style = (Style)WpfApp.Current.FindResource("ErrorStrip");

        Assert.Equal(typeof(TextBlock), style.TargetType);
    });

    /// <summary>
    /// Mesaj yokken şerit GÖRÜNMEZ — boş kırmızı bir satır bırakmaz.
    /// </summary>
    [Fact]
    public void Mesaj_yokken_hata_seridi_gizli() => ThemeTestHost.Run(() =>
    {
        var style = (Style)WpfApp.Current.FindResource("ErrorStrip");

        var hidesOnEmpty = style.Triggers.OfType<Trigger>()
            .Where(t => t.Property == TextBlock.TextProperty)
            .SelectMany(t => t.Setters.OfType<Setter>())
            .Any(s => s.Property == UIElement.VisibilityProperty
                      && Equals(s.Value, Visibility.Collapsed));

        Assert.True(hidesOnEmpty, "Boş mesajda şerit gizlenmiyor.");
    });

    /// <summary>
    /// TEKRAR DENEME YOLU mevcut yenileme mekanizmasıdır. Ayrı bir "Tekrar
    /// Dene" düğmesi ikinci bir yenileme yolu olurdu.
    /// </summary>
    [Fact]
    public void Tekrar_deneme_mevcut_yenileme_mekanizmasi() => ThemeTestHost.Run(() =>
    {
        var style = (Style)WpfApp.Current.FindResource("ErrorStrip");

        var toolTip = style.Setters.OfType<Setter>()
            .FirstOrDefault(s => s.Property == FrameworkElement.ToolTipProperty)?.Value?.ToString();

        Assert.NotNull(toolTip);
        Assert.Contains("F5", toolTip!, StringComparison.Ordinal);
    });

    [Fact]
    public void Ayri_tekrar_dene_dugmesi_eklenmedi()
    {
        var violations = new List<string>();

        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(UiSourceLocator.UiProjectDirectory, "Views"), "*.xaml", SearchOption.AllDirectories))
        {
            var markup = Regex.Replace(
                File.ReadAllText(file, Encoding.UTF8), @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

            if (Regex.IsMatch(markup, @"Content=""\s*Tekrar Dene"))
                violations.Add(Path.GetFileName(file));
        }

        Assert.True(violations.Count == 0,
            "İkinci yenileme yolu eklenmiş: " + string.Join(", ", violations));
    }
}
