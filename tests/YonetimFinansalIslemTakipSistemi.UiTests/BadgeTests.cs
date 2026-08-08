using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// ROZETLER — durum / öncelik / seviye etiketleri (Faz G4).
///
/// EN ÖNEMLİ KURAL: ANLAM YALNIZ RENKLE TAŞINMAZ.
///
/// Rozet renk taşır ama renk TEK sinyal olamaz. Kullanıcıların bir kısmı
/// renkleri ayırt edemez; liste gri yazdırıldığında da renk kaybolur. Bu
/// yüzden her rozet METİN gösterir (Bilgi/Uyarı/Hata/Kritik,
/// Normal/Orta/Acil/Çok Acil) ve en yüksek öncelik ayrıca bir işaret alır.
///
/// İkinci kural: biçim TEK KAYNAKTAN gelir. Rozet iki ekranda ayrı ayrı
/// yazılmıştı; ölçüler birbirinden kayabiliyordu ve üçüncü bir rozet
/// dördüncü bir uygulama demekti.
/// </summary>
public class BadgeTests
{
    private static string Markup(params string[] path) =>
        Regex.Replace(
            File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8),
            @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

    private const string CargoList = "CargoShipmentListScreen.xaml";
    private const string SysLogs   = "SystemLogsScreen.xaml";

    // ── Anlam renkten bağımsız ───────────────────────────────────────────

    /// <summary>
    /// Öncelik rozeti METNİ her zaman gösterir. Yalnızca dolgu rengi
    /// değişseydi, renk körlüğünde "Acil" ile "Çok Acil" ayırt edilemezdi.
    /// </summary>
    [Fact]
    public void Oncelik_rozeti_metni_her_zaman_gosteriyor()
    {
        var markup = Markup("Views", "Cargo", "CargoShipmentListScreen.xaml");

        var column = Regex.Match(markup,
            @"<DataGridTemplateColumn Header=""Öncelik""[\s\S]*?</DataGridTemplateColumn>").Value;

        Assert.NotEmpty(column);

        // Metin bağlaması var ve koşula bağlı GİZLENMİYOR
        Assert.Contains(@"Text=""{Binding PriorityDisplay}""", column, StringComparison.Ordinal);

        var textBlock = Regex.Match(column,
            @"<TextBlock Text=""\{Binding PriorityDisplay\}""[\s\S]*?</TextBlock>").Value;

        Assert.NotEmpty(textBlock);
        Assert.DoesNotContain(@"Property=""Visibility""", textBlock, StringComparison.Ordinal);
    }

    /// <summary>
    /// En yüksek öncelik ayrıca bir İŞARET alır — renk ve metne ek üçüncü
    /// sinyal. Listeye göz gezdirirken "Çok Acil" satırlar okumadan seçilsin.
    /// </summary>
    [Fact]
    public void En_yuksek_oncelik_ayrica_isaret_tasiyor()
    {
        var markup = Markup("Views", "Cargo", "CargoShipmentListScreen.xaml");

        Assert.Matches(
            @"Text=""!""[\s\S]{0,600}?DataTrigger Binding=""\{Binding PriorityDisplay\}"" Value=""Çok Acil""",
            markup);
    }

    /// <summary>
    /// Log seviyesi rozeti de metin gösterir.
    /// </summary>
    [Fact]
    public void Log_seviyesi_rozeti_metni_gosteriyor()
    {
        var markup = Markup("Views", "SystemLogs", "SystemLogsScreen.xaml");

        Assert.Contains("LogLevelBadgeText", markup, StringComparison.Ordinal);
        Assert.Contains("LevelDisplay", markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// BEKÇİ: bir rozet YALNIZCA renkle ayrışıyorsa yakalanmalı. Dolgu
    /// tetikleyicisi olan her rozetin metin bağlaması da olmalı.
    /// </summary>
    [Theory]
    [InlineData("Views", "Cargo", "CargoShipmentListScreen.xaml")]
    [InlineData("Views", "SystemLogs", "SystemLogsScreen.xaml")]
    public void Rozet_dolgusu_olan_yerde_metin_de_var(params string[] path)
    {
        var markup = Markup(path);

        // BasedOn="{StaticResource Badge}" olan her stil bir metinle eşleşmeli
        var badgeStyles = Regex.Matches(markup, @"BasedOn=""\{StaticResource Badge\}""").Count;
        var badgeTexts  = Regex.Matches(markup, @"BasedOn=""\{StaticResource BadgeText\}""").Count;

        Assert.True(badgeStyles > 0, $"{path[^1]}: ortak Badge stili kullanılmıyor.");
        Assert.True(badgeTexts >= badgeStyles,
            $"{path[^1]}: {badgeStyles} rozet dolgusu var ama {badgeTexts} rozet metni — anlam renge kalmış olabilir.");
    }

    // ── Biçim tek kaynaktan ──────────────────────────────────────────────

    /// <summary>
    /// Rozet biçimi (köşe, iç boşluk, kenarlık) ortak stilde olmalı. Ekranın
    /// içinde tekrar tanımlanırsa ölçüler zamanla ayrışır.
    /// </summary>
    [Theory]
    [InlineData("Views", "Cargo", "CargoShipmentListScreen.xaml")]
    [InlineData("Views", "SystemLogs", "SystemLogsScreen.xaml")]
    public void Rozet_bicimi_ortak_stilden_geliyor(params string[] path)
    {
        Assert.Contains(@"BasedOn=""{StaticResource Badge}""", Markup(path), StringComparison.Ordinal);
    }

    [Fact]
    public void Ortak_rozet_stilleri_tanimli() => ThemeTestHost.Run(() =>
    {
        Assert.True(WpfApp.Current.TryFindResource("Badge")     is Style, "Badge stili yok.");
        Assert.True(WpfApp.Current.TryFindResource("BadgeText") is Style, "BadgeText stili yok.");
    });

    // ── Kontrast: her iki tema ───────────────────────────────────────────

    public static TheoryData<string> Themes() => [ThemeTestHost.Light, ThemeTestHost.Dark];

    /// <summary>
    /// Rozet metni kendi dolgusunun üstünde AA geçmeli — HER İKİ TEMADA.
    ///
    /// UX raporunun B-21 bulgusu tam buydu: "beyaz metin gri zeminde ≈1,9:1".
    /// Token çiftleri Faz B'de düzeltildi; bu test o düzeltmenin geri
    /// gelmemesini sabitler.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public void Rozet_metni_dolgusunun_ustunde_okunuyor(string themeName) => ThemeTestHost.Run(() =>
    {
        ThemeTestHost.ApplyTheme(themeName);

        (string Fg, string Bg, string Label)[] pairs =
        [
            ("Theme.Info.Text",     "Theme.Info.BackgroundStrong",     "Bilgi"),
            ("Theme.Warning.Text",  "Theme.Warning.BackgroundStrong",  "Uyarı / Acil"),
            ("Theme.Danger.Text",   "Theme.Danger.BackgroundStrong",   "Hata / Çok Acil"),
            ("Theme.Critical.Text", "Theme.Critical.BackgroundStrong", "Kritik"),
        ];

        var failures = new List<string>();

        foreach (var (fg, bg, label) in pairs)
        {
            var ratio = Contrast.Ratio(Resolve(fg), Resolve(bg));
            if (ratio < Contrast.AA)
                failures.Add($"{label}: {fg} / {bg} = {ratio:F2}:1");
        }

        Assert.True(failures.Count == 0,
            $"{themeName} — okunmayan rozet:{Environment.NewLine}" + string.Join(Environment.NewLine, failures));
    });

    /// <summary>
    /// DOLGUSUZ rozet ("Normal" öncelik) satır zemininin üstünde durur.
    /// Seçili satır dahil: seçim rengi rozetin altından geçer ve metni
    /// yutabilir.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public void Dolgusuz_rozet_satir_zemininde_okunuyor(string themeName) => ThemeTestHost.Run(() =>
    {
        ThemeTestHost.ApplyTheme(themeName);

        string[] rowSurfaces =
        [
            "Theme.DataGridRow", "Theme.DataGridAltRow",
            "Theme.DataGridSelectedRow", "Theme.DataGridHoverRow"
        ];

        var failures = new List<string>();

        foreach (var surface in rowSurfaces)
        {
            var ratio = Contrast.Ratio(Resolve("Theme.LabelText"), Resolve(surface));
            if (ratio < Contrast.AA)
                failures.Add($"{surface} = {ratio:F2}:1");
        }

        Assert.True(failures.Count == 0,
            $"{themeName} — dolgusuz rozet metni okunmuyor:{Environment.NewLine}" +
            string.Join(Environment.NewLine, failures));
    });

    private static Color Resolve(string key) =>
        ((SolidColorBrush)WpfApp.Current.FindResource(key)).Color;
}
