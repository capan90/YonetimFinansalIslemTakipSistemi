using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// İKONOGRAFİ (Faz G1).
///
/// Emoji karakterleri ikon yerine kullanılıyordu. Üç somut sorun:
///   1. Emoji sistem fontundan RENKLİ gelir — tema rengini almaz, koyu temada
///      olduğu gibi kalır.
///   2. Buton devre dışıyken grileşmez; renkli emoji aktif görünmeye devam eder.
///   3. Farklı DPI ölçeklerinde metin taban çizgisine göre kayar.
///
/// Çözüm zaten kuruluydu (Icons.xaml + IconPath); eksik olan, emoji
/// kullanımlarının oraya taşınmasıydı.
///
/// DÖNÜŞTÜRÜLMEYENLER — bilinçli: ● ✓ ⚠ ✗ gibi düz Unicode işaretler emoji
/// DEĞİL. Metin rengini aynen alırlar, tema ve devre dışı durumlarında doğru
/// davranırlar. Onları geometriye çevirmek görünür bir sorunu çözmez, yalnızca
/// geometri kalabalığı üretir.
/// </summary>
public class IconographyTests
{
    /// <summary>
    /// Gerçek EMOJİ aralıkları. Ok/onay/geometrik şekil gibi düz sembolleri
    /// bilerek dışarıda bırakır — onlar metin rengiyle çalışır.
    /// </summary>
    private const string EmojiPattern =
        @"[\uD83C-􏰀-\uDFFF]|[☀-⛿]|[✀-➿]|️";

    private static IEnumerable<string> XamlFiles() =>
        Directory.EnumerateFiles(UiSourceLocator.UiProjectDirectory, "*.xaml", SearchOption.AllDirectories)
                 .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                 .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    /// <summary>
    /// BEKÇİ: kullanıcıya görünen hiçbir metin özniteliği emoji taşımamalı.
    ///
    /// Yalnızca GÖRÜNEN öznitelikler taranır (Content / Text / Header).
    /// ToolTip ve açıklama metinleri kapsam dışı: oradaki "→" gibi işaretler
    /// cümlenin parçası, ikon değil.
    /// </summary>
    [Fact]
    public void Gorunen_metinlerde_emoji_yok()
    {
        var violations = new List<string>();

        foreach (var file in XamlFiles())
        {
            var markup = File.ReadAllText(file, Encoding.UTF8);
            markup = Regex.Replace(markup, @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

            foreach (Match m in Regex.Matches(markup, @"(?:Content|Text|Header)=""([^""]*)"""))
            {
                var value = m.Groups[1].Value;
                if (Regex.IsMatch(value, EmojiPattern))
                    violations.Add($"{Path.GetFileName(file)}: {value}");
            }
        }

        Assert.True(violations.Count == 0,
            "Emoji yerine Icons.xaml geometrisi kullanılmalı:\n  " + string.Join("\n  ", violations));
    }

    /// <summary>
    /// ViewModel'ler de kullanıcıya emoji göstermemeli — grid hücreleri
    /// oradan besleniyor.
    /// </summary>
    [Fact]
    public void Viewmodel_metinlerinde_emoji_yok()
    {
        var violations = new List<string>();

        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(UiSourceLocator.UiProjectDirectory, "ViewModels"), "*.cs", SearchOption.AllDirectories))
        {
            var code = File.ReadAllText(file, Encoding.UTF8);
            code = Regex.Replace(code, @"//[^\r\n]*", string.Empty);
            code = Regex.Replace(code, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

            foreach (Match m in Regex.Matches(code, @"""([^""\r\n]*)"""))
                if (Regex.IsMatch(m.Groups[1].Value, EmojiPattern))
                    violations.Add($"{Path.GetFileName(file)}: {m.Groups[1].Value}");
        }

        Assert.True(violations.Count == 0,
            "ViewModel kullanıcıya emoji gösteriyor:\n  " + string.Join("\n  ", violations));
    }

    /// <summary>
    /// EKRANLARDAKİ her ikon TEK KAYNAKTAN gelmeli. Path'e gömülü ham
    /// geometri, ikon setini ikiye böler: biri düzeltilir, diğeri eski kalır.
    ///
    /// KONTROL ŞABLONLARI kapsam dışı: Controls.xaml'deki ComboBox oku,
    /// CheckBox tiki gibi işaretler ikon değil, kontrolün kendi çizimidir —
    /// şablonun içinde durmaları doğru ve ikon setine taşınmaları anlamsız
    /// olurdu.
    /// </summary>
    [Fact]
    public void Ekranlarda_ikonlar_tek_kaynaktan_geliyor()
    {
        var violations = new List<string>();

        foreach (var file in XamlFiles())
        {
            var name = Path.GetFileName(file);
            if (name is "Icons.xaml" or "Controls.xaml" or "AppStyles.xaml") continue;

            var markup = Regex.Replace(
                File.ReadAllText(file, Encoding.UTF8), @"<!--.*?-->", string.Empty, RegexOptions.Singleline);

            // <Path ... Data="M12 3 ..."/>  → ham geometri
            foreach (Match m in Regex.Matches(markup, @"<Path\b[^>]*?Data=""(?<d>[^""]+)"""))
                if (!m.Groups["d"].Value.TrimStart().StartsWith("{", StringComparison.Ordinal))
                    violations.Add($"{Path.GetFileName(file)}: {m.Groups["d"].Value[..Math.Min(40, m.Groups["d"].Value.Length)]}…");
        }

        Assert.True(violations.Count == 0,
            "Ham geometri — Icons.xaml'e taşınmalı:\n  " + string.Join("\n  ", violations));
    }

    /// <summary>
    /// Icons.xaml'deki her geometri gerçekten ayrıştırılabilmeli. Bozuk bir
    /// yol dizesi XAML'i patlatmaz; ikon sessizce KAYBOLUR.
    /// </summary>
    [Fact]
    public void Tum_ikon_geometrileri_ayristirilabiliyor() => ThemeTestHost.Run(() =>
    {
        var dictionary = new ResourceDictionary
        {
            Source = new Uri(
                "pack://application:,,,/YonetimFinansalIslemTakipSistemi.UI;component/Resources/Icons.xaml",
                UriKind.Absolute)
        };

        var geometries = dictionary.Keys.OfType<string>()
            .Where(k => k.StartsWith("Icon.", StringComparison.Ordinal))
            .ToList();

        Assert.True(geometries.Count >= 20, $"Yalnızca {geometries.Count} ikon var — set beklenenden dar.");

        foreach (var key in geometries)
        {
            var geometry = dictionary[key] as Geometry;
            Assert.True(geometry is not null, $"{key} bir Geometry değil.");
            Assert.False(geometry!.Bounds.IsEmpty, $"{key} boş çiziyor — yol dizesi bozuk olabilir.");
        }
    });

    /// <summary>
    /// Faz G1'de eklenen ikonlar sette olmalı; biri eksikse onu kullanan
    /// ekranda ikon hiç çizilmez.
    /// </summary>
    [Theory]
    [InlineData("Icon.Close")]
    [InlineData("Icon.ChevronLeft")]
    [InlineData("Icon.ChevronRight")]
    [InlineData("Icon.Mail")]
    [InlineData("Icon.Phone")]
    [InlineData("Icon.Location")]
    [InlineData("Icon.Chat")]
    [InlineData("Icon.Tag")]
    [InlineData("Icon.Building")]
    [InlineData("Icon.Globe")]
    [InlineData("Icon.Link")]
    public void Yeni_ikon_sette_var(string key) => ThemeTestHost.Run(() =>
    {
        var dictionary = new ResourceDictionary
        {
            Source = new Uri(
                "pack://application:,,,/YonetimFinansalIslemTakipSistemi.UI;component/Resources/Icons.xaml",
                UriKind.Absolute)
        };

        Assert.True(dictionary.Contains(key), $"{key} ikon setinde yok.");
    });
}
