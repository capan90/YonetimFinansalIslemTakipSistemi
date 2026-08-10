using System.IO;
using System.Runtime.InteropServices;
using Serilog;

namespace YonetimFinansalIslemTakipSistemi.UI.Common;

/// <summary>
/// Kısayol ikonu ONARIMI — zaten oluşmuş <c>.lnk</c> dosyalarındaki sürümlü exe ikonunu
/// sabit ikonla değiştirir.
///
/// NEDEN AYRI BİR ADIM: <see cref="TaskbarIdentity"/> pencerenin property store'una
/// <c>RelaunchIconResource</c> yazar. Windows bunu YALNIZCA çalışan pencereden YENİ bir pin
/// oluştururken okur. Kullanıcı daha önce bir kısayolu sabitlediyse, görev çubuğundaki
/// <c>.lnk</c> o kısayolun kopyasıdır ve ikonunu kendi içinde taşır — property store onu
/// geriye dönük düzeltmez.
///
/// Ölçülen durum (1.0.1.3 gerçek kurulumu): görev çubuğu <c>.lnk</c>'sinin hedefi DOĞRU
/// (<c>.appref-ms</c>) ama <c>IconLocation</c> hâlâ silinmiş sürüm klasörünü gösteriyordu:
/// <code>
/// Icon    : …\Apps\2.0\…\app_…_a5bf1943d50a7e29\…UI.exe,0
/// IkonVar : False        → görev çubuğunda beyaz/boş simge
/// </code>
/// Aynı <c>.lnk</c>'de yalnızca <c>IconLocation</c> sabit ikona çevrilince simge anında düzeldi.
/// Yani kusur ne ikon dosyasında ne ICO biçiminde ne de Windows önbelleğindeydi; kusur
/// <c>.lnk</c> yaşam döngüsünde, kimsenin mevcut kısayolu onarmamasındaydı.
/// </summary>
internal static class TaskbarShortcutIcons
{
    /// <summary>Onarım uygulama ömründe bir kez denenir; her pencere açılışında tekrarlanmaz.</summary>
    private static bool _attempted;

    /// <summary>
    /// Kullanıcının kısayol taşıyabileceği konumlar. Hiçbiri sabit kullanıcı adı içermez —
    /// hepsi kabuk klasör API'sinden türer, farklı profil/APPDATA yollarında da doğrudur.
    /// </summary>
    internal static IReadOnlyList<string> DefaultShortcutFolders()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        // Görev çubuğu ve Hızlı Başlat için kabuk API'si yok; konum Windows'ta sabittir.
        var quickLaunch = Path.Combine(appData, "Microsoft", "Internet Explorer", "Quick Launch");

        return
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Path.Combine(quickLaunch, "User Pinned", "TaskBar"),
            quickLaunch,
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        ];
    }

    /// <summary>
    /// Bilinen konumlardaki kısayolları onarır. En iyi çaba: başarısızlık uygulamayı engellemez.
    /// </summary>
    public static void RepairOnce()
    {
        if (_attempted) return;
        _attempted = true;

        try
        {
            var icon = TaskbarIdentity.EnsureStableIcon();
            if (icon is null) return;

            var repaired = Repair(DefaultShortcutFolders(), TaskbarIdentity.ApprefPath, icon);

            if (repaired > 0)
            {
                Log.Information("Kısayol ikonu onarıldı ({Count} adet) → {Icon}", repaired, icon);
                RefreshIconCache();
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Kısayol ikonu onarımı yapılamadı");
        }
    }

    /// <summary>
    /// Verilen klasörlerdeki uygun kısayolların ikonunu <paramref name="stableIconPath"/>
    /// yapar ve onarılan sayısını döndürür. Klasör listesi dışarıdan alınır ki testler
    /// gerçek kullanıcı klasörlerine dokunmadan ölçebilsin.
    /// </summary>
    internal static int Repair(IReadOnlyList<string> folders, string apprefPath, string stableIconPath)
    {
        var expectedIcon = stableIconPath;
        var repaired     = 0;

        foreach (var folder in folders)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                continue;

            IEnumerable<string> links;
            try
            {
                links = Directory.EnumerateFiles(folder, "*.lnk", SearchOption.TopDirectoryOnly);
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Kısayol klasörü okunamadı: {Folder}", folder);
                continue;
            }

            foreach (var link in links)
            {
                try
                {
                    if (RepairLink(link, apprefPath, expectedIcon))
                        repaired++;
                }
                catch (Exception ex)
                {
                    // Tek bir kısayol onarılamazsa diğerleri denenmeye devam eder.
                    Log.Debug(ex, "Kısayol onarılamadı: {Link}", link);
                }
            }
        }

        return repaired;
    }

    /// <summary>
    /// Tek bir kısayolu inceler ve GEREKİYORSA ikonunu düzeltir.
    /// Hedef (TargetPath) ASLA değiştirilmez — yalnızca ikon alanına dokunulur.
    /// </summary>
    private static bool RepairLink(string linkPath, string apprefPath, string stableIconPath)
    {
        var link = (IShellLinkW)new ShellLink();
        var file = (IPersistFile)link;

        try
        {
            file.Load(linkPath, StgmRead);

            if (!TargetsOurLauncher(link, apprefPath))
                return false;

            if (!NeedsIconRepair(link, stableIconPath))
                return false;

            // Yazmak için yeniden okuma-yazma kipinde açılır.
            Marshal.ReleaseComObject(file);
            Marshal.ReleaseComObject(link);

            link = (IShellLinkW)new ShellLink();
            file = (IPersistFile)link;
            file.Load(linkPath, StgmReadWrite);

            link.SetIconLocation(stableIconPath, 0);
            file.Save(linkPath, true);
        }
        finally
        {
            Marshal.ReleaseComObject(file);
            Marshal.ReleaseComObject(link);
        }

        // GERİ OKUYUP DOĞRULA: SetIconLocation/Save hata vermeden de etkisiz kalabilir.
        var written = ReadIconLocation(linkPath);

        if (!string.Equals(written, stableIconPath, StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning("Kısayol ikonu yazıldı ama doğrulanamadı: {Link} (okunan: {Read})", linkPath, written);
            return false;
        }

        return true;
    }

    /// <summary>Kısayol BİZİM başlatıcımızı mı gösteriyor? Yabancı kısayola dokunulmaz.</summary>
    private static bool TargetsOurLauncher(IShellLinkW link, string apprefPath)
    {
        var buffer = new char[MaxPath];
        link.GetPath(buffer, buffer.Length, IntPtr.Zero, SlgpRawPath);

        var target = new string(buffer).TrimEnd('\0');

        if (string.IsNullOrWhiteSpace(target))
            return false;

        // Tam eşleşme yeterli; ayrıca aynı adlı başlatıcı başka profilde de aynı dosya adını taşır.
        return string.Equals(target, apprefPath, StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetFileName(target), Path.GetFileName(apprefPath), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// İkon onarım GEREKTİRİYOR mu? Yalnızca üç durumda dokunuruz:
    /// ikon yok, ikon dosyası kayıp, ya da ikon ClickOnce'ın SÜRÜMLÜ ağacını gösteriyor.
    /// Kullanıcının bilinçli olarak koyduğu başka bir ikon ezilmez.
    /// </summary>
    private static bool NeedsIconRepair(IShellLinkW link, string stableIconPath)
    {
        var buffer = new char[MaxPath];
        link.GetIconLocation(buffer, buffer.Length, out _);

        var current = new string(buffer).TrimEnd('\0');

        if (string.Equals(current, stableIconPath, StringComparison.OrdinalIgnoreCase))
            return false;   // zaten doğru

        if (string.IsNullOrWhiteSpace(current))
            return true;

        if (IsVersionedClickOncePath(current))
            return true;

        return !File.Exists(current);
    }

    /// <summary>
    /// Yol ClickOnce'ın SÜRÜMLÜ kurulum ağacında mı? Kök tek kaynaktan okunur
    /// (bkz. <see cref="DeploymentSettings.ClickOnceInstallRoot"/>).
    /// </summary>
    internal static bool IsVersionedClickOncePath(string path) =>
        path.StartsWith(DeploymentSettings.ClickOnceInstallRoot, StringComparison.OrdinalIgnoreCase);

    /// <summary>Bir kısayolun ikon yolunu okur — onarım sonrası doğrulama ve testler için.</summary>
    internal static string ReadIconLocation(string linkPath)
    {
        var link = (IShellLinkW)new ShellLink();
        var file = (IPersistFile)link;

        try
        {
            file.Load(linkPath, StgmRead);

            var buffer = new char[MaxPath];
            link.GetIconLocation(buffer, buffer.Length, out _);

            return new string(buffer).TrimEnd('\0');
        }
        finally
        {
            Marshal.ReleaseComObject(file);
            Marshal.ReleaseComObject(link);
        }
    }

    /// <summary>
    /// Kabuğun ikon önbelleğini tazeler. Onarım gerçekten yapıldıysa çağrılır; aksi halde
    /// her açılışta gereksiz bir süreç doğardı.
    /// </summary>
    private static void RefreshIconCache()
    {
        try
        {
            var exe = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System), "ie4uinit.exe");

            if (!File.Exists(exe)) return;

            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName        = exe,
                Arguments       = "-show",
                UseShellExecute = false,
                CreateNoWindow  = true,
            });
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "İkon önbelleği tazelenemedi");
        }
    }

    // ── COM ──────────────────────────────────────────────────────────────

    private const int MaxPath        = 260;
    private const int SlgpRawPath    = 0x4;   // yolu ÇÖZÜMLEMEDEN oku (.appref-ms bir exe değil)
    private const int StgmRead       = 0x0;
    private const int StgmReadWrite  = 0x2;

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] file,
                     int cch, IntPtr findData, int flags);
        void GetIDList(out IntPtr idList);
        void SetIDList(IntPtr idList);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] name, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] dir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] args, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int showCmd);
        void SetShowCmd(int showCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] char[] iconPath,
                             int cch, out int iconIndex);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int iconIndex);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string relative, int reserved);
        void Resolve(IntPtr hwnd, int flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }

    [ComImport, Guid("0000010b-0000-0000-C000-000000000046"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPersistFile
    {
        void GetClassID(out Guid classId);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string fileName, int mode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string fileName, [MarshalAs(UnmanagedType.Bool)] bool remember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string fileName);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string fileName);
    }
}
