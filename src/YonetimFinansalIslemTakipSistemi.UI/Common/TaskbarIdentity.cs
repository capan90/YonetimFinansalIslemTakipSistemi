using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Serilog;

namespace YonetimFinansalIslemTakipSistemi.UI.Common;

/// <summary>
/// Görev çubuğu kimliği — ClickOnce güncellemelerinde sabitlenen (pin) simgenin kırılmaması için.
///
/// SORUN: ClickOnce uygulaması her sürümde başka bir klasörden çalışır
/// (%LocalAppData%\Apps\2.0\&lt;hash&gt;\...&lt;sürüm&gt;\). Windows, kullanıcı görev çubuğuna
/// sabitlediğinde neyi başlatacağını pencerenin property store'undan okur; orada bir
/// RelaunchCommand yoksa ÇALIŞAN EXE'nin yolunu yazar. O yol bir sonraki güncellemede
/// silinir → pin ölür, uygulama ayrı bir simge olarak açılır.
///
/// ÇÖZÜM iki parçadır ve ikisi de sürümden bağımsız olmak zorundadır:
///   1) RelaunchCommand → ClickOnce'ın .appref-ms başlatıcısı (kimlik-tabanlı, sürümsüz).
///   2) RelaunchIconResource → sabit yoldaki ikon kopyası (sürümlü exe DEĞİL).
///
/// AppUserModelID tek başına YETMEZ: o yalnızca pencereleri gruplar, "neyle başlatılır"
/// bilgisini taşımaz. Sprint 22'de AUMID eklendi ama pin kırılmaya devam etti; eksik olan
/// parça buydu.
/// </summary>
internal static class TaskbarIdentity
{
    /// <summary>
    /// Sabit görev çubuğu kimliği. DEĞİŞTİRİLMEMELİ — değişirse mevcut tüm pin'lerin bağı kopar.
    /// tools/Installer/Create-PinnableShortcut.ps1 içindeki $AppUserModelId ile aynı olmalıdır.
    /// </summary>
    public const string AppUserModelId = "ErdemSoftTekstil.YonetimFinansalIslemTakip";

    // Publish-ClickOnce.ps1 -> -Publisher "YonetimApp" ve $AppName. ClickOnce, Başlat Menüsü'nde
    // "Programs\<Publisher>\<AppName>.appref-ms" üretir; bu üç değer birlikte değişmelidir.
    private const string PublisherFolder = "YonetimApp";
    private const string ApprefName      = "Yonetim Finansal Islem Takip Sistemi";

    // Görev çubuğunda ve atlama listesinde görünen ad.
    private const string DisplayName = "Yönetim Finansal İşlem Takip Sistemi";

    /// <summary>
    /// ClickOnce başlatıcısının beklenen yolu. Sürüm içermez — güncellemeden etkilenmez.
    /// </summary>
    public static string ApprefPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        PublisherFolder,
        ApprefName + ".appref-ms");

    /// <summary>
    /// İkonun sürümden bağımsız kopyası. Sürümlü exe'yi ikon kaynağı göstermek, o klasör
    /// bir sonraki güncellemede silindiği için simgeyi boşa düşürür — bu yol o tuzağı kapatır.
    /// </summary>
    public static string StableIconPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        PublisherFolder,
        "AppIcon.ico");

    /// <summary>
    /// Windows'un .appref-ms dosyalarını açmak için kullandığı komutun birebir aynısı
    /// (HKLM\SOFTWARE\Classes\Application.Reference\shell\open\command):
    /// <code>"…\rundll32.exe" "…\dfshim.dll",ShOpenVerbShortcut &lt;yol&gt;|</code>
    /// Biçim hassastır: DLL yolu tırnaklı, .appref-ms yolu TIRNAKSIZ ve sonunda boru
    /// işareti olmalıdır. rundll32 giriş noktasından sonrasını ham dize olarak geçirir;
    /// tırnak eklemek dfshim'e tırnak karakterlerini de taşır ve başlatma sessizce başarısız olur.
    /// </summary>
    public static string BuildRelaunchCommand(string apprefPath)
    {
        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);

        return $"\"{Path.Combine(system, "rundll32.exe")}\" " +
               $"\"{Path.Combine(system, "dfshim.dll")}\",ShOpenVerbShortcut {apprefPath}|";
    }

    /// <summary>
    /// Süreç kimliğini sabitler. İLK PENCEREDEN ÖNCE çağrılmalıdır; sonra atamak etkisizdir.
    /// </summary>
    public static void SetProcessIdentity()
    {
        try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); }
        catch (Exception ex) { Log.Warning(ex, "AppUserModelID ayarlanamadı (görev çubuğu gruplaması)"); }
    }

    /// <summary>
    /// Gömülü uygulama ikonunu sabit yola kopyalar ve o yolu döndürür.
    /// İçerik aynıysa DOKUNMAZ: dosya Explorer tarafından ikon kaynağı olarak açık olabilir ve
    /// her açılışta yeniden yazmak hem gereksiz hem de kilitlenme riskidir.
    /// </summary>
    public static string? EnsureStableIcon()
    {
        var target = StableIconPath;

        try
        {
            byte[]? embedded = null;

            // Assembly adı AÇIKÇA verilir: adsız pack URI'si GİRİŞ assembly'sine bakar ve
            // uygulama dışından (testler, barındırılan senaryolar) çağrıldığında ikonu bulamaz.
            var resource = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/YonetimFinansalIslemTakipSistemi.UI;component/Assets/AppIcon.ico",
                        UriKind.Absolute));

            if (resource is not null)
            {
                using var stream = resource.Stream;
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                embedded = buffer.ToArray();
            }

            if (embedded is null || embedded.Length == 0)
                return File.Exists(target) ? target : null;

            if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(embedded))
                return target;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            // ATOMİK YERLEŞTİRME: önce yan dosyaya yaz, sonra tek hamlede yerine taşı.
            // Doğrudan üzerine yazmak, kısayollar bu dosyayı ikon kaynağı gösterdiği için
            // yarıda kesilirse BOZUK bir ikon bırakır — kabuk da onu önbelleğe alır.
            var staging = target + ".new";

            File.WriteAllBytes(staging, embedded);
            File.Move(staging, target, overwrite: true);

            return target;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Sabit görev çubuğu ikonu yazılamadı: {Path}", target);

            // Yazamadıysak eskisi duruyorsa o da iş görür.
            return File.Exists(target) ? target : null;
        }
    }

    /// <summary>
    /// Pencereye görev çubuğu kimliğini damgalar. Görev çubuğunda görünen her pencerede
    /// çağrılır; kurulum durumunu kendisi belirler, çağıranın servis bağımlılığı olmaz.
    /// </summary>
    public static void Apply(Window window) =>
        Apply(window, DeploymentSettings.IsClickOnceDeployment);

    /// <summary>
    /// Kurulum durumu dışarıdan verilen biçim — testler her iki yolu da ölçebilsin diye.
    /// Pencere henüz oluşmadıysa <see cref="Window.SourceInitialized"/> beklenir; HWND
    /// olmadan property store alınamaz.
    /// </summary>
    /// <param name="isClickOnceDeployment">
    /// ClickOnce ile kurulu DEĞİLKEN (Visual Studio'dan çalıştırma) RelaunchCommand yazılmaz:
    /// geliştirme makinesinde .appref-ms yoktur, yazmak kullanıcıyı açılmayan bir pin'e mahkûm eder.
    /// </param>
    internal static void Apply(Window window, bool isClickOnceDeployment)
    {
        if (new WindowInteropHelper(window).Handle != IntPtr.Zero)
        {
            Stamp(window, isClickOnceDeployment);
            return;
        }

        window.SourceInitialized += OnSourceInitialized;

        void OnSourceInitialized(object? sender, EventArgs e)
        {
            window.SourceInitialized -= OnSourceInitialized;
            Stamp(window, isClickOnceDeployment);
        }
    }

    private static void Stamp(Window window, bool isClickOnceDeployment)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        IPropertyStore? store = null;

        try
        {
            var iid = IidPropertyStore;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out store) != 0 || store is null)
                return;

            SetString(store, PkeyAppUserModelId, AppUserModelId);

            if (isClickOnceDeployment)
            {
                var appref = ApprefPath;

                if (File.Exists(appref))
                {
                    SetString(store, PkeyRelaunchCommand, BuildRelaunchCommand(appref));
                    SetString(store, PkeyRelaunchDisplayNameResource, DisplayName);

                    var icon = EnsureStableIcon();
                    if (icon is not null)
                        SetString(store, PkeyRelaunchIconResource, icon + ",0");
                }
                else
                {
                    // Kurulum var ama başlatıcı yok: kullanıcı Başlat Menüsü kısayolunu silmiş olabilir.
                    // Pin'i sürümlü exe'ye bağlamaktansa hiç yazmamak daha az zararlıdır.
                    Log.Warning("ClickOnce başlatıcısı bulunamadı, görev çubuğu pin'i sürüme bağlı kalacak: {Path}", appref);
                }
            }

            store.Commit();

            // SESSİZ BAŞARISIZLIĞA KARŞI: SetValue/Commit hata döndürmeden de etkisiz kalabilir.
            // Geri okunamıyorsa pin yine sürümlü exe'ye bağlanır ve bunu ancak kullanıcı fark eder.
            if (!string.Equals(GetString(store, PkeyAppUserModelId), AppUserModelId, StringComparison.Ordinal))
                Log.Warning("Görev çubuğu kimliği yazıldı ama geri okumada doğrulanamadı");
        }
        catch (Exception ex)
        {
            // Görev çubuğu damgası bir iyileştirmedir; başarısız olması uygulamayı engellememeli.
            Log.Warning(ex, "Görev çubuğu kimliği pencereye yazılamadı");
        }
        finally
        {
            if (store is not null)
                Marshal.ReleaseComObject(store);
        }
    }

    /// <summary>
    /// Pencereye yazılmış görev çubuğu değerlerini geri okur. Damganın gerçekten kalıcı
    /// olduğunu doğrulamak için kullanılır (uygulama içinde uyarı, testlerde ölçüm).
    /// </summary>
    internal static (string? AppUserModelId, string? RelaunchCommand, string? IconResource) ReadStamp(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return (null, null, null);

        IPropertyStore? store = null;

        try
        {
            var iid = IidPropertyStore;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out store) != 0 || store is null)
                return (null, null, null);

            return (GetString(store, PkeyAppUserModelId),
                    GetString(store, PkeyRelaunchCommand),
                    GetString(store, PkeyRelaunchIconResource));
        }
        catch
        {
            return (null, null, null);
        }
        finally
        {
            if (store is not null)
                Marshal.ReleaseComObject(store);
        }
    }

    // ── Win32 / COM ──────────────────────────────────────────────────────

    private static void SetString(IPropertyStore store, PropertyKey key, string value)
    {
        var variant = new PropVariant();

        try
        {
            variant.VarType = VtLpwstr;
            variant.Pointer = Marshal.StringToCoTaskMemUni(value);

            store.SetValue(ref key, ref variant);
        }
        finally
        {
            PropVariantClear(ref variant);
        }
    }

    private static string? GetString(IPropertyStore store, PropertyKey key)
    {
        var variant = new PropVariant();

        try
        {
            store.GetValue(ref key, out variant);

            return variant.VarType == VtLpwstr && variant.Pointer != IntPtr.Zero
                ? Marshal.PtrToStringUni(variant.Pointer)
                : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            PropVariantClear(ref variant);
        }
    }

    private const ushort VtLpwstr = 31;

    // propkey.h — FMTID_AppUserModel. PID'ler sabittir, sırayla:
    // 2 RelaunchCommand · 3 RelaunchIconResource · 4 RelaunchDisplayNameResource · 5 ID
    private static readonly Guid AppUserModelFmtid = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

    private static readonly PropertyKey PkeyRelaunchCommand             = new(AppUserModelFmtid, 2);
    private static readonly PropertyKey PkeyRelaunchIconResource        = new(AppUserModelFmtid, 3);
    private static readonly PropertyKey PkeyRelaunchDisplayNameResource = new(AppUserModelFmtid, 4);
    private static readonly PropertyKey PkeyAppUserModelId              = new(AppUserModelFmtid, 5);

    private static readonly Guid IidPropertyStore = new("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey(Guid formatId, int propertyId)
    {
        public Guid FormatId = formatId;
        public int  PropertyId = propertyId;
    }

    // PROPVARIANT: 32/64 bit'te farklı boyuttadır (16 / 24 bayt). Rezerve alanları açıkça
    // yazmak, sıralı yerleşimin iki mimaride de yerel düzenle eşleşmesini sağlar.
    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public  ushort VarType;
        private ushort _reserved1;
        private ushort _reserved2;
        private ushort _reserved3;
        public  IntPtr Pointer;
        private IntPtr _padding;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropVariant value);
        void SetValue(ref PropertyKey key, ref PropVariant value);
        void Commit();
    }

    [DllImport("shell32.dll", PreserveSig = false)]
    private static extern void SetCurrentProcessExplicitAppUserModelID(
        [MarshalAs(UnmanagedType.LPWStr)] string appId);

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(
        IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? propertyStore);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant variant);
}
