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
    /// Logoyu okur. TEK KAYNAK: finans ve kargo raporları bu metodu çağırır,
    /// iki ayrı logo yükleme yolu yoktur.
    ///
    /// Öncelik sırası:
    ///   1) %LocalAppData%\YonetimApp\ReportLogo.png — kurumun kendi dosyası,
    ///      uygulamayı yeniden yayınlamadan değiştirilebilir.
    ///   2) Assets\CompanyLogo.png — depoya konan kurumsal logo (varsa).
    ///   3) Assets\LoginIcon.png — hiçbiri yoksa uygulama logosu.
    ///
    /// Bir kez okunur ve önbelleğe alınır. Hiçbiri bulunamazsa null döner ve
    /// başlık logosuz basılır — rapor yine üretilir.
    /// </summary>
    public static byte[]? Load()
    {
        if (_loaded) return _cached;
        _loaded = true;

        try
        {
            if (File.Exists(CustomLogoPath))
                return _cached = File.ReadAllBytes(CustomLogoPath);

            return _cached = ReadResource("Assets/CompanyLogo.png")
                          ?? ReadResource("Assets/LoginIcon.png");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Rapor logosu okunamadı");
            return _cached = null;
        }
    }

    /// <summary>
    /// Gömülü kaynağı okur. Kaynak yoksa null döner — CompanyLogo.png depoya
    /// eklenmemiş olabilir ve bu bir hata değildir.
    /// </summary>
    private static byte[]? ReadResource(string relativePath)
    {
        try
        {
            var resource = System.Windows.Application.GetResourceStream(
                new Uri($"pack://application:,,,/YonetimFinansalIslemTakipSistemi.UI;component/{relativePath}",
                        UriKind.Absolute));

            if (resource is null) return null;

            using var stream = resource.Stream;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);

            return buffer.ToArray();
        }
        catch (IOException)
        {
            // Kaynak pakete dahil edilmemiş
            return null;
        }
    }
}
