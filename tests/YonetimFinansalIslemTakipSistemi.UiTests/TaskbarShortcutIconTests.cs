using System.Reflection;
using System.Text;
using YonetimFinansalIslemTakipSistemi.UI.Common;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// KISAYOL İKONU ONARIMI — gerçek <c>.lnk</c> dosyaları üzerinde ölçülür.
///
/// 1.0.1.3 gerçek ClickOnce kurulumunda kalan kusur: görev çubuğu kısayolunun HEDEFİ doğruydu
/// (<c>.appref-ms</c>) ama <c>IconLocation</c> silinmiş sürüm klasörünü gösteriyordu
/// (<c>…\Apps\2.0\…\app_…_a5bf1943d50a7e29\…UI.exe,0</c> → dosya yok → beyaz simge).
/// Yalnızca o alan sabit ikona çevrilince simge anında düzeldi.
///
/// Sebep: <see cref="TaskbarIdentity"/> pencereye <c>RelaunchIconResource</c> yazar; Windows
/// bunu yalnızca YENİ pin oluştururken okur. Zaten var olan <c>.lnk</c> ikonunu kendi içinde
/// taşır ve kimse onu güncellemiyordu.
///
/// BU TESTLER KAYNAK METNİ TARAMAZ: gerçek kısayol oluşturulur, onarım çalıştırılır ve sonuç
/// <c>WScript.Shell</c> ile — yani üretim kodunun COM yolundan BAĞIMSIZ olarak — geri okunur.
/// </summary>
public class TaskbarShortcutIconTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "yonetim-lnk-" + Guid.NewGuid().ToString("N"));

    private readonly string _appref;
    private readonly string _stableIcon;

    /// <summary>Var olmayan, sürümlü ClickOnce yolu — bozuk ikonun taklidi.</summary>
    private static string VersionedIconPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Apps", "2.0", "VCWZ4WGY.8Q8", "yone...app_7ec061a7563a0fdd_0001.0000_a5bf1943d50a7e29",
        "YonetimFinansalIslemTakipSistemi.UI.exe");

    public TaskbarShortcutIconTests()
    {
        Directory.CreateDirectory(_root);

        _appref = Path.Combine(_root, "Yonetim Finansal Islem Takip Sistemi.appref-ms");
        File.WriteAllText(_appref, "file://10.0.0.169/YonetimPublish/…", Encoding.UTF8);

        _stableIcon = Path.Combine(_root, "AppIcon.ico");
        File.WriteAllBytes(_stableIcon, [0x00, 0x00, 0x01, 0x00]);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* geçici klasör */ }
        GC.SuppressFinalize(this);
    }

    // ── Bağımsız okuma/yazma: WScript.Shell (üretim COM yolundan ayrı) ───

    private static object CreateShell() =>
        Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;

    private static object OpenLink(object shell, string path) =>
        shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [path])!;

    private static void SetProp(object link, string name, string value) =>
        link.GetType().InvokeMember(name, BindingFlags.SetProperty, null, link, [value]);

    private static string GetProp(object link, string name) =>
        link.GetType().InvokeMember(name, BindingFlags.GetProperty, null, link, [])?.ToString() ?? string.Empty;

    private static void WriteShortcut(string path, string target, string? iconLocation)
    {
        var shell = CreateShell();
        var link  = OpenLink(shell, path);

        SetProp(link, "TargetPath", target);
        if (iconLocation is not null) SetProp(link, "IconLocation", iconLocation);

        link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, []);
    }

    private static (string Target, string Icon) ReadShortcut(string path)
    {
        var shell = CreateShell();
        var link  = OpenLink(shell, path);

        return (GetProp(link, "TargetPath"), GetProp(link, "IconLocation"));
    }

    private string Shortcut(string name) => Path.Combine(_root, name + ".lnk");

    private int Repair() =>
        TaskbarShortcutIcons.Repair([_root], _appref, _stableIcon);

    // ── Asıl kusur ───────────────────────────────────────────────────────

    /// <summary>
    /// KUSURUN KENDİSİ: hedefi doğru ama ikonu sürümlü exe'yi gösteren kısayol onarılmalı.
    /// </summary>
    [Fact]
    public void Surumlu_exeyi_gosteren_ikon_onariliyor() => ThemeTestHost.Run(() =>
    {
        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, VersionedIconPath + ",0");

        var repaired = Repair();

        Assert.Equal(1, repaired);

        var (_, icon) = ReadShortcut(path);
        Assert.Equal(_stableIcon + ",0", icon);
    });

    /// <summary>
    /// HEDEF DEĞİŞMEMELİ: onarım yalnızca ikona dokunur. Hedefi bozmak, RelaunchCommand
    /// düzeltmesiyle kurulan sürümsüz başlatma yolunu geri alırdı.
    /// </summary>
    [Fact]
    public void Onarim_hedef_yolunu_degistirmiyor() => ThemeTestHost.Run(() =>
    {
        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, VersionedIconPath + ",0");

        Repair();

        var (target, _) = ReadShortcut(path);
        Assert.Equal(_appref, target);
    });

    /// <summary>İkon yolu artık ClickOnce'ın sürümlü ağacına bağlı olmamalı.</summary>
    [Fact]
    public void Onarim_sonrasi_apps_yolu_sizintisi_kalmiyor() => ThemeTestHost.Run(() =>
    {
        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, VersionedIconPath + ",0");

        Repair();

        var (_, icon) = ReadShortcut(path);

        Assert.False(TaskbarShortcutIcons.IsVersionedClickOncePath(icon.Split(',')[0]),
            $"İkon hâlâ sürümlü ClickOnce ağacında: {icon}");
    });

    /// <summary>İkonu hiç olmayan kısayol da onarılmalı.</summary>
    [Fact]
    public void Ikonsuz_kisayol_onariliyor() => ThemeTestHost.Run(() =>
    {
        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, iconLocation: null);

        Repair();

        var (_, icon) = ReadShortcut(path);
        Assert.StartsWith(_stableIcon, icon, StringComparison.OrdinalIgnoreCase);
    });

    // ── Dokunulmaması gerekenler ─────────────────────────────────────────

    /// <summary>
    /// BAŞKA UYGULAMANIN kısayoluna dokunulmaz — onarım kullanıcının görev çubuğunu
    /// tarıyor; yanlış hedefe yazmak başka bir uygulamanın simgesini bozardı.
    /// </summary>
    [Fact]
    public void Yabanci_kisayola_dokunulmuyor() => ThemeTestHost.Run(() =>
    {
        var other = Path.Combine(_root, "baska.appref-ms");
        File.WriteAllText(other, "x");

        var path = Shortcut("Baska Uygulama");
        WriteShortcut(path, other, VersionedIconPath + ",0");

        var repaired = Repair();

        Assert.Equal(0, repaired);

        var (_, icon) = ReadShortcut(path);
        Assert.StartsWith(VersionedIconPath, icon, StringComparison.OrdinalIgnoreCase);
    });

    /// <summary>
    /// Kullanıcının BİLİNÇLİ olarak verdiği, var olan bir ikon ezilmez. Yalnızca kayıp ya da
    /// sürümlü yollar düzeltilir.
    /// </summary>
    [Fact]
    public void Kullanicinin_gecerli_ikonu_eziliyor_degil() => ThemeTestHost.Run(() =>
    {
        var custom = Path.Combine(_root, "ozel.ico");
        File.WriteAllBytes(custom, [0x00, 0x00, 0x01, 0x00]);

        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, custom + ",0");

        var repaired = Repair();

        Assert.Equal(0, repaired);

        var (_, icon) = ReadShortcut(path);
        Assert.StartsWith(custom, icon, StringComparison.OrdinalIgnoreCase);
    });

    /// <summary>Zaten doğru olan kısayol tekrar yazılmaz — gereksiz disk/kabuk trafiği olmasın.</summary>
    [Fact]
    public void Zaten_dogru_olan_kisayol_tekrar_yazilmiyor() => ThemeTestHost.Run(() =>
    {
        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, _stableIcon + ",0");

        Assert.Equal(0, Repair());
    });

    /// <summary>Onarım aynı klasörde ikinci kez çalıştığında iş kalmamalı (yakınsıyor).</summary>
    [Fact]
    public void Ikinci_calistirmada_onarim_kalmiyor() => ThemeTestHost.Run(() =>
    {
        var path = Shortcut("Yonetim Finansal");
        WriteShortcut(path, _appref, VersionedIconPath + ",0");

        Assert.Equal(1, Repair());
        Assert.Equal(0, Repair());
    });

    // ── Yol sözleşmeleri ─────────────────────────────────────────────────

    [Fact]
    public void Surumlu_yol_tespiti_dogru()
    {
        Assert.True(TaskbarShortcutIcons.IsVersionedClickOncePath(VersionedIconPath));
        Assert.False(TaskbarShortcutIcons.IsVersionedClickOncePath(TaskbarIdentity.StableIconPath));
    }

    /// <summary>
    /// Taranan klasörler kullanıcı profilinden TÜRETİLMELİ. Kaynağa sabit bir kullanıcı adı
    /// ya da sürücü yolu yazmak, başka profillerde onarımı sessizce devre dışı bırakırdı.
    /// </summary>
    [Fact]
    public void Klasor_listesi_profilden_turetiliyor()
    {
        var source = File.ReadAllText(
            Path.Combine(UiSourceLocator.UiProjectDirectory, "Common", "TaskbarShortcutIcons.cs"),
            Encoding.UTF8);

        Assert.DoesNotContain(@"C:\Users", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Environment.GetFolderPath", source, StringComparison.Ordinal);

        var folders = TaskbarShortcutIcons.DefaultShortcutFolders();

        Assert.Contains(folders, f => f.Contains("TaskBar", StringComparison.OrdinalIgnoreCase));
        Assert.All(folders, f => Assert.False(string.IsNullOrWhiteSpace(f)));
    }

    // ── Onarım nerede tetikleniyor ───────────────────────────────────────

    /// <summary>
    /// PENCERE DAMGASI KISAYOL KLASÖRLERİNE DOKUNMAMALI.
    ///
    /// Onarım ilk yazıldığında <c>TaskbarIdentity.Stamp</c> içinden çağrılıyordu. Sonuç:
    /// pencere testi bu makinede gerçek <c>.appref-ms</c>'i bulunca kullanıcının GERÇEK
    /// masaüstü kısayolunu değiştirdi. Onarım uygulama yaşam döngüsüne aittir; pencere
    /// kurulumuna değil.
    /// </summary>
    [Fact]
    public void Pencere_damgasi_kisayol_onarimi_tetiklemiyor()
    {
        var identity = File.ReadAllText(
            Path.Combine(UiSourceLocator.UiProjectDirectory, "Common", "TaskbarIdentity.cs"), Encoding.UTF8);

        Assert.DoesNotContain("TaskbarShortcutIcons", identity, StringComparison.Ordinal);
    }

    /// <summary>Onarım uygulama başlangıcında ve YALNIZCA ClickOnce kurulumunda çalışmalı.</summary>
    [Fact]
    public void Onarim_baslangicta_ve_yalnizca_clickonce_kurulumunda_calisiyor()
    {
        var app = File.ReadAllText(
            Path.Combine(UiSourceLocator.UiProjectDirectory, "App.xaml.cs"), Encoding.UTF8);

        var guardIndex = app.IndexOf("DeploymentSettings.IsClickOnceDeployment", StringComparison.Ordinal);
        var callIndex  = app.IndexOf("TaskbarShortcutIcons.RepairOnce()", StringComparison.Ordinal);

        Assert.True(callIndex  >= 0, "App.xaml.cs kısayol onarımını çağırmıyor.");
        Assert.True(guardIndex >= 0, "Onarım ClickOnce koşuluyla korunmuyor.");
        Assert.True(guardIndex < callIndex, "Koşul çağrıdan sonra geliyor — onarım her ortamda çalışır.");
    }

    /// <summary>Onarım kısayol bulunmayan klasörlerde sessizce geçmeli — hata fırlatmamalı.</summary>
    [Fact]
    public void Olmayan_klasor_hata_uretmiyor() => ThemeTestHost.Run(() =>
    {
        var missing = Path.Combine(_root, "yok-boyle-bir-klasor");

        Assert.Equal(0, TaskbarShortcutIcons.Repair([missing], _appref, _stableIcon));
    });
}
