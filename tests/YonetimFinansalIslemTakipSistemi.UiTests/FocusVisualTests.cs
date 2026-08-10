using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// GÖRÜNÜR ODAK HALKASI (Faz G8).
///
/// Klavyeyle çalışan kullanıcı nerede olduğunu görebilmeli. WPF'in varsayılan
/// odak göstergesi ince noktalı bir çerçevedir; koyu zeminlerde ve yüksek DPI
/// ölçeğinde pratikte görünmez.
///
/// Altyapı zaten kuruluydu (AppFocusVisual) ama KAPSAM eksikti: menü öğeleri,
/// açılır liste öğeleri, liste öğeleri ve sekmeler halkasızdı.
///
/// İKİNCİ ODAK SİSTEMİ ÜRETİLMEDİ. NavFocusVisual aynı mekanizmanın koyu
/// yüzey türevidir — yalnızca çizgi rengi farklı. Gerekçesi ölçüldü:
/// AppFocusVisual'ın çizgisi açık temada ray zemininde 1,77:1 veriyor.
/// </summary>
public class FocusVisualTests
{
    public static TheoryData<string> Themes() => [ThemeTestHost.Light, ThemeTestHost.Dark];

    private static Color Resolve(string key) =>
        ((SolidColorBrush)WpfApp.Current.FindResource(key)).Color;

    /// <summary>
    /// Arayüz bileşeni (çizgi/kenarlık) eşiği: WCAG 1.4.11 → 3:1.
    /// Metin değil, o yüzden AA (4,5) değil.
    /// </summary>
    private const double ComponentThreshold = Contrast.AALarge;

    // ── Halka gerçekten görünüyor mu ─────────────────────────────────────

    /// <summary>
    /// Standart halka, uygulamanın normal yüzeylerinde görünmeli.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public void Odak_halkasi_normal_yuzeylerde_gorunuyor(string themeName) => ThemeTestHost.Run(() =>
    {
        ThemeTestHost.ApplyTheme(themeName);

        string[] surfaces = ["Theme.AppBackground", "Theme.Surface", "Theme.SurfaceAlt", "Theme.DataGridRow"];

        var failures = new List<string>();

        foreach (var surface in surfaces)
        {
            var ratio = Contrast.Ratio(Resolve("Theme.PrimaryHover"), Resolve(surface));
            if (ratio < ComponentThreshold)
                failures.Add($"{surface} = {ratio:F2}:1");
        }

        Assert.True(failures.Count == 0,
            $"{themeName} — odak halkası görünmüyor:{Environment.NewLine}" + string.Join(Environment.NewLine, failures));
    });

    /// <summary>
    /// ÖLÇÜMÜN KANITI: standart halka KOYU RAY zemininde yetersiz kalıyor.
    /// NavFocusVisual'ın varlık sebebi budur; bu gerçek değişirse türev
    /// gereksizleşir ve bu test önce düşer.
    /// </summary>
    [Fact]
    public void Standart_halka_ray_zemininde_yetersiz() => ThemeTestHost.Run(() =>
    {
        ThemeTestHost.ApplyTheme(ThemeTestHost.Light);

        var ratio = Contrast.Ratio(Resolve("Theme.PrimaryHover"), Resolve("Theme.Nav.Background"));

        Assert.True(ratio < ComponentThreshold,
            $"Standart halka artık rayda yeterli ({ratio:F2}:1) — NavFocusVisual gereksizleşmiş olabilir.");
    });

    /// <summary>
    /// Koyu yüzey türevi, ray zemininde HER İKİ TEMADA görünmeli.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public void Ray_odak_halkasi_gorunuyor(string themeName) => ThemeTestHost.Run(() =>
    {
        ThemeTestHost.ApplyTheme(themeName);

        var ratio = Contrast.Ratio(Resolve("Theme.Nav.ActiveBackground"), Resolve("Theme.Nav.Background"));

        Assert.True(ratio >= ComponentThreshold,
            $"{themeName} — ray odak halkası {ratio:F2}:1, eşik {ComponentThreshold}:1");
    });

    // ── Kapsam ───────────────────────────────────────────────────────────

    private static string Controls =>
        Regex.Replace(
            File.ReadAllText(Path.Combine(UiSourceLocator.UiProjectDirectory, "Resources", "Controls.xaml"),
                Encoding.UTF8),
            @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

    /// <summary>
    /// Klavyeyle gezilen öğelerin odak halkası olmalı. Halkası olmayan bir
    /// öğede kullanıcı Tab'a basar ve odağın nereye gittiğini göremez.
    /// </summary>
    [Theory]
    [InlineData("{x:Type MenuItem}")]
    [InlineData("{x:Type ComboBoxItem}")]
    [InlineData("{x:Type ListBoxItem}")]
    [InlineData("{x:Type TabItem}")]
    public void Klavyeyle_gezilen_ogenin_odak_halkasi_var(string targetType)
    {
        var style = Regex.Match(Controls,
            $@"<Style TargetType=""{Regex.Escape(targetType)}"">[\s\S]*?</Style>").Value;

        Assert.NotEmpty(style);
        Assert.Contains("FocusVisualStyle", style, StringComparison.Ordinal);
    }

    /// <summary>
    /// Koyu raydaki öğeler koyu yüzey türevini kullanmalı — standart halka
    /// orada görünmüyor.
    /// </summary>
    [Theory]
    [InlineData("NavListItem")]
    [InlineData("NavMenuItem")]
    public void Ray_ogeleri_koyu_yuzey_turevini_kullaniyor(string styleKey)
    {
        var style = Regex.Match(Controls, $@"<Style x:Key=""{styleKey}""[\s\S]*?</Style>").Value;

        Assert.NotEmpty(style);
        Assert.Contains("NavFocusVisual", style, StringComparison.Ordinal);
    }

    /// <summary>
    /// İKİNCİ ODAK SİSTEMİ YOK: yalnızca iki halka stili olmalı ve ikisi de
    /// aynı şekli çizmeli — fark yalnızca çizgi rengi.
    /// </summary>
    [Fact]
    public void Tek_odak_mekanizmasi_iki_yuzey_turevi()
    {
        var appStyles = File.ReadAllText(
            Path.Combine(UiSourceLocator.UiProjectDirectory, "Resources", "AppStyles.xaml"), Encoding.UTF8);

        var focusStyles = Regex.Matches(appStyles, @"<Style x:Key=""(\w*FocusVisual)""")
            .Select(m => m.Groups[1].Value)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(["AppFocusVisual", "NavFocusVisual"], focusStyles);

        // İkisi de aynı şekli çiziyor: kenarlıklı dikdörtgen
        Assert.Equal(2, Regex.Matches(appStyles, @"<Rectangle Margin=""-2""[\s\S]*?RadiusX=""4""").Count);
    }

    /// <summary>
    /// Odak halkası hiçbir yerde KAPATILMAMALI. Tek istisna DataGridCell:
    /// hücre zaten satır seçimiyle vurgulanıyor, ikinci bir çerçeve gürültü
    /// olurdu (bkz. AppStyles.xaml'deki gerekçe).
    /// </summary>
    [Fact]
    public void Odak_halkasi_yalnizca_bilinen_yerde_kapali()
    {
        var disabled = new List<string>();

        foreach (var file in Directory.EnumerateFiles(
                     UiSourceLocator.UiProjectDirectory, "*.xaml", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")) continue;

            var markup = Regex.Replace(
                File.ReadAllText(file, Encoding.UTF8), @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

            foreach (Match m in Regex.Matches(markup,
                         @"<Setter Property=""FocusVisualStyle"" Value=""\{x:Null\}""/>"))
            {
                // Bağlamı al: hangi stilin içinde kapatılmış
                var before = markup[..m.Index];
                var owner  = Regex.Matches(before, @"TargetType=""\{?x:Type ?(\w+)\}?""|TargetType=""(\w+)""")
                    .LastOrDefault();

                var name = owner is null
                    ? "?"
                    : (owner.Groups[1].Success ? owner.Groups[1].Value : owner.Groups[2].Value);

                disabled.Add($"{Path.GetFileName(file)}: {name}");
            }
        }

        disabled.Sort(StringComparer.Ordinal);

        // Her iki yer de DataGridCell: hücre zaten satır seçimiyle vurgulanıyor.
        // Print.Cell baskı önizlemesinin hücresi — kâğıt taklidinde odak
        // çerçevesi anlamsız.
        Assert.Equal(["AppStyles.xaml: DataGridCell", "PrintStyles.xaml: DataGridCell"], disabled);
    }
}
