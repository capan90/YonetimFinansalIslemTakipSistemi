using System.IO;
using Serilog;

namespace YonetimFinansalIslemTakipSistemi.UI.Common;

/// <summary>
/// Rapor başlığındaki kurum logosu.
///
/// Varsayılan olarak uygulamayla gelen logo kullanılır. Kurum kendi logosunu koymak
/// isterse dosyayı sabit bir yola bırakır; şema değişikliği ya da yeni bir ayar
/// ekranı gerektirmez.
///
/// Bayt olarak döner: hem WPF önizlemesi hem de PDF/Excel üreticisi aynı kaynağı
/// kullanır, böylece kâğıttaki logo ile ekrandaki logo ayrışamaz.
/// </summary>
internal static class CompanyLogo
{
    /// <summary>
    /// Kurum logosunun aranacağı yol. Buraya bir dosya konursa gömülü logo yerine
    /// o kullanılır — uygulamayı yeniden yayınlamak gerekmez.
    /// </summary>
    public static string CustomLogoPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YonetimApp", "ReportLogo.png");

    private static byte[]? _cached;
    private static bool    _loaded;

    /// <summary>
    /// Logoyu okur. Bir kez okunur ve önbelleğe alınır: rapor her yenilendiğinde
    /// diskten okumak gereksiz olurdu. Logo bulunamazsa null döner ve başlık
    /// logosuz basılır — rapor yine üretilir.
    /// </summary>
    public static byte[]? Load()
    {
        if (_loaded) return _cached;
        _loaded = true;

        try
        {
            if (File.Exists(CustomLogoPath))
            {
                _cached = File.ReadAllBytes(CustomLogoPath);
                return _cached;
            }

            var resource = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/YonetimFinansalIslemTakipSistemi.UI;component/Assets/LoginIcon.png",
                        UriKind.Absolute));

            if (resource is null) return _cached = null;

            using var stream = resource.Stream;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);

            return _cached = buffer.ToArray();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Rapor logosu okunamadı");
            return _cached = null;
        }
    }
}
