using System.Text;
using System.Text.RegularExpressions;
using YonetimFinansalIslemTakipSistemi.UI.Common;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// GÖREV ÇUBUĞU KİMLİĞİ — ClickOnce güncellemesinde pin'in kırılmaması.
///
/// Belirti (kullanıcı bildirimi): her yayından sonra güncelleme iniyor, ama görev
/// çubuğundaki simge bozuluyor; kullanıcı eskiyi kaldırıp yeniden sabitlemek zorunda kalıyor.
///
/// Ölçülen iki kök neden:
///
///   1) SABİTLENEN KISAYOLUN İKONU SÜRÜMLÜ EXE'Yİ GÖSTERİYORDU. Gerçek makinede okundu:
///      IconLocation = ...app_..._a5bf1943d50a7e29\...UI.exe,0 → Test-Path False.
///      O klasör bir sonraki güncellemede siliniyor; ikon boşa düşüyor.
///
///   2) RelaunchCommand YOKTU. AppUserModelID pencereleri yalnızca GRUPLAR; Windows'un
///      "bu uygulamayı neyle başlatayım" sorusunu pencerenin property store'undaki
///      RelaunchCommand yanıtlar. Yoksa Windows çalışan exe'nin (sürümlü) yolunu yazar.
///
/// Bu testler ikisinin de geri gelmesini engeller.
/// </summary>
public class TaskbarIdentityTests
{
    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(UiSourceLocator.UiProjectDirectory, "..", ".."));

    private static string ReadRepoFile(params string[] relative) =>
        File.ReadAllText(Path.Combine([RepoRoot, .. relative]), Encoding.UTF8);

    private static string ReadUiFile(params string[] relative) =>
        File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. relative]), Encoding.UTF8);

    // Boşluk içeren örnek — gerçek yol da boşlukludur ("Yonetim Finansal Islem Takip Sistemi").
    private const string SampleAppref =
        @"C:\Users\Test Kullanici\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\YonetimApp\Yonetim Finansal Islem Takip Sistemi.appref-ms";

    // ── 1) Yeniden başlatma komutunun biçimi ─────────────────────────────

    /// <summary>
    /// Komut, Windows'un .appref-ms için kullandığı biçimin BİREBİR aynısı olmalı.
    /// Biçim ölçülerek bulundu; üç varyant denendi, yalnızca bu uygulamayı başlattı.
    /// </summary>
    [Fact]
    public void Relaunch_komutu_rundll32_dfshim_bicimini_kullaniyor()
    {
        var command = TaskbarIdentity.BuildRelaunchCommand(SampleAppref);

        Assert.Matches(@"^""[^""]+\\rundll32\.exe"" ""[^""]+\\dfshim\.dll"",ShOpenVerbShortcut ", command);
    }

    /// <summary>
    /// KRİTİK: .appref-ms yolu TIRNAKSIZ olmalı ve komut BORU işaretiyle bitmeli.
    ///
    /// rundll32, giriş noktasından sonrasını ham dize olarak geçirir. Yolu tırnak içine
    /// almak dfshim'e tırnak karakterlerini de taşır; ölçümde uygulama sessizce
    /// başlamadı (süreç sayısı 0). Boru işareti kayıt defterindeki "%1|%2" kalıbından gelir.
    /// </summary>
    [Fact]
    public void Appref_yolu_tirnaksiz_ve_boru_ile_bitiyor()
    {
        var command = TaskbarIdentity.BuildRelaunchCommand(SampleAppref);

        Assert.EndsWith(SampleAppref + "|", command, StringComparison.Ordinal);
        Assert.DoesNotContain($"\"{SampleAppref}\"", command, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ürettiğimiz komut, işletim sisteminin kendi kayıtlı komutuyla aynı çalıştırılabilir
    /// ve giriş noktasını kullanmalı. Windows bu ilişkilendirmeyi değiştirirse test düşer.
    /// </summary>
    [Fact]
    public void Relaunch_komutu_isletim_sisteminin_kaydiyla_ayni_giris_noktasini_kullaniyor()
    {
        var registered = ReadShellOpenCommandForApprefMs();

        // Kayıt okunamıyorsa (kısıtlı ortam) sözleşmeyi doğrulayacak referans yok.
        if (string.IsNullOrWhiteSpace(registered))
            return;

        var command = TaskbarIdentity.BuildRelaunchCommand(SampleAppref);

        Assert.Contains("rundll32.exe", registered!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ShOpenVerbShortcut", registered!, StringComparison.Ordinal);

        Assert.Contains("rundll32.exe", command, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ShOpenVerbShortcut", command, StringComparison.Ordinal);
    }

    private static string? ReadShellOpenCommandForApprefMs()
    {
        try
        {
            using var extension = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(".appref-ms");
            var progId = extension?.GetValue(null) as string;
            if (string.IsNullOrWhiteSpace(progId)) return null;

            using var command = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey($@"{progId}\shell\open\command");
            return command?.GetValue(null) as string;
        }
        catch
        {
            return null;
        }
    }

    // ── 2) İkon sürümden bağımsız olmalı ─────────────────────────────────

    /// <summary>
    /// ASIL HATA BUYDU: ikon sürümlü kurulum klasörünü gösteriyordu.
    /// Sabit ikon yolu ClickOnce'ın sürümlü ağacının DIŞINDA olmalı.
    /// </summary>
    [Fact]
    public void Sabit_ikon_yolu_surumlu_kurulum_agacinda_degil()
    {
        var iconPath = TaskbarIdentity.StableIconPath.Replace('/', '\\');

        Assert.DoesNotContain(@"\Apps\2.0", iconPath, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(@"\YonetimApp\AppIcon.ico", iconPath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Kısayol script'i ikonu bir daha ASLA kurulu sürümün exe'sinden türetmemeli.
    /// </summary>
    [Fact]
    public void Kisayol_scripti_surumlu_exeden_ikon_turetmiyor()
    {
        var script = StripPowerShellComments(ReadRepoFile("tools", "Installer", "Create-PinnableShortcut.ps1"));

        Assert.DoesNotContain("YonetimFinansalIslemTakipSistemi.UI.exe", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"Apps\2.0", script, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Script ile uygulama aynı sabit ikon yolunda buluşmalı; biri değişip diğeri kalırsa
    /// kısayol yine ikonsuz kalır.
    /// </summary>
    [Fact]
    public void Kisayol_scripti_uygulamayla_ayni_sabit_ikon_yolunu_kullaniyor()
    {
        var script = StripPowerShellComments(ReadRepoFile("tools", "Installer", "Create-PinnableShortcut.ps1"));

        Assert.Contains(@"YonetimApp\AppIcon.ico", script, StringComparison.OrdinalIgnoreCase);
    }

    // ── 3) Kimlik değerleri senkron kalmalı ──────────────────────────────

    /// <summary>
    /// AUMID DEĞİŞMEMELİ ve iki yerde AYNI olmalı — değişirse mevcut tüm pin'lerin bağı kopar.
    /// </summary>
    [Fact]
    public void AUMID_kisayol_scriptiyle_ayni()
    {
        Assert.Equal("ErdemSoftTekstil.YonetimFinansalIslemTakip", TaskbarIdentity.AppUserModelId);

        var script = ReadRepoFile("tools", "Installer", "Create-PinnableShortcut.ps1");

        Assert.Contains($"\"{TaskbarIdentity.AppUserModelId}\"", script, StringComparison.Ordinal);
    }

    /// <summary>
    /// Başlatıcı yolu, yayın script'inin ürettiği Başlat Menüsü yapısıyla eşleşmeli:
    /// Programs\&lt;Publisher&gt;\&lt;AppName&gt;.appref-ms. Üçü birlikte değişmezse pin çalışmaz.
    /// </summary>
    [Fact]
    public void Appref_yolu_yayin_scriptindeki_ad_ve_yayinciyla_eslesiyor()
    {
        var publish = ReadRepoFile("Publish-ClickOnce.ps1");

        var appName   = Regex.Match(publish, @"\$AppName\s*=\s*""([^""]+)""").Groups[1].Value;
        var publisher = Regex.Match(publish, @"-Publisher\s+""([^""]+)""").Groups[1].Value;

        Assert.False(string.IsNullOrWhiteSpace(appName),   "Publish script'inde $AppName bulunamadı.");
        Assert.False(string.IsNullOrWhiteSpace(publisher), "Publish script'inde -Publisher bulunamadı.");

        Assert.EndsWith($@"\{publisher}\{appName}.appref-ms", TaskbarIdentity.ApprefPath, StringComparison.Ordinal);
    }

    /// <summary>
    /// KİMLİK ÇATALLANMASI KAPISI: imzasız üretim paketi PublicKeyToken=0000... üretir; bu,
    /// kullanıcıda güncelleme değil AYRI BİR UYGULAMA kurulması demektir (Sprint 22 bulgusu).
    /// </summary>
    [Fact]
    public void Production_yayini_imzasiz_yapilamiyor()
    {
        var publish = ReadRepoFile("Publish-ClickOnce.ps1");

        Assert.Matches(@"if\s*\(\s*\$Environment\s+-eq\s+""Production""\s+-and\s+-not\s+\$Sign\s*\)", publish);
    }

    // ── 4) Çalışma zamanı: damga gerçekten kalıcı mı ─────────────────────

    /// <summary>
    /// ASIL RİSKLİ KISIM BURASI: property store COM çağrısı ve PROPVARIANT yerleşimi.
    /// Yanlış marshalling hata FIRLATMAZ — değer sessizce yazılmaz ve pin yine kırılır.
    /// Bu yüzden yazıp GERİ OKUYORUZ.
    /// </summary>
    [Fact]
    public void Pencereye_yazilan_kimlik_geri_okunabiliyor() => ThemeTestHost.Run(() =>
    {
        var window = new System.Windows.Window { Width = 200, Height = 150 };
        window.Show();

        try
        {
            TaskbarIdentity.Apply(window, isClickOnceDeployment: false);

            var stamp = TaskbarIdentity.ReadStamp(window);

            Assert.Equal(TaskbarIdentity.AppUserModelId, stamp.AppUserModelId);
        }
        finally
        {
            window.Close();
        }
    });

    /// <summary>
    /// ClickOnce DIŞINDA yeniden başlatma komutu yazılmamalı — geliştirme makinesinde
    /// .appref-ms yoktur; yazmak açılmayan bir pin üretir.
    /// </summary>
    [Fact]
    public void ClickOnce_disinda_yeniden_baslatma_komutu_yazilmiyor() => ThemeTestHost.Run(() =>
    {
        var window = new System.Windows.Window { Width = 200, Height = 150 };
        window.Show();

        try
        {
            TaskbarIdentity.Apply(window, isClickOnceDeployment: false);

            var stamp = TaskbarIdentity.ReadStamp(window);

            Assert.Null(stamp.RelaunchCommand);
            Assert.Null(stamp.IconResource);
        }
        finally
        {
            window.Close();
        }
    });

    /// <summary>
    /// ClickOnce kurulumunda pin, .appref-ms başlatıcısına bağlanmalı ve ikon sürümlü
    /// klasörü göstermemeli. Bu makinede kurulum yoksa doğrulayacak referans yoktur.
    /// </summary>
    [Fact]
    public void ClickOnce_kurulumunda_pin_baslaticiya_ve_sabit_ikona_baglaniyor() => ThemeTestHost.Run(() =>
    {
        if (!File.Exists(TaskbarIdentity.ApprefPath))
            return;

        var window = new System.Windows.Window { Width = 200, Height = 150 };
        window.Show();

        try
        {
            TaskbarIdentity.Apply(window, isClickOnceDeployment: true);

            var stamp = TaskbarIdentity.ReadStamp(window);

            Assert.NotNull(stamp.RelaunchCommand);
            Assert.Contains("ShOpenVerbShortcut", stamp.RelaunchCommand!, StringComparison.Ordinal);
            Assert.Contains(".appref-ms", stamp.RelaunchCommand!, StringComparison.Ordinal);

            // İkon gerçekten çıkarılmış ve sabit yola yazılmış olmalı.
            Assert.NotNull(stamp.IconResource);
            Assert.StartsWith(TaskbarIdentity.StableIconPath, stamp.IconResource!, StringComparison.OrdinalIgnoreCase);
            Assert.True(File.Exists(TaskbarIdentity.StableIconPath),
                $"Sabit ikon yazılmamış: {TaskbarIdentity.StableIconPath}");

            // Sürümlü kurulum ağacı ne komutta ne ikonda geçmeli — hatanın kökü oydu.
            Assert.DoesNotContain(@"\Apps\2.0", stamp.RelaunchCommand!, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(@"\Apps\2.0", stamp.IconResource!, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            window.Close();
        }
    });

    // ── 5) Bağlantı: kimlik gerçekten uygulanıyor mu ─────────────────────

    /// <summary>
    /// Süreç kimliği İLK PENCEREDEN ÖNCE atanmalı — sonra atamak etkisizdir.
    /// </summary>
    [Fact]
    public void Surec_kimligi_ilk_pencereden_once_ayarlaniyor()
    {
        var app = ReadUiFile("App.xaml.cs");

        var identityIndex = app.IndexOf("TaskbarIdentity.SetProcessIdentity()", StringComparison.Ordinal);
        var loginIndex    = app.IndexOf("new LoginWindow(", StringComparison.Ordinal);

        Assert.True(identityIndex >= 0, "App.xaml.cs süreç kimliğini ayarlamıyor.");
        Assert.True(loginIndex    >= 0, "App.xaml.cs login penceresini açmıyor (test varsayımı bozuldu).");
        Assert.True(identityIndex < loginIndex, "Süreç kimliği ilk pencereden SONRA ayarlanıyor — etkisiz kalır.");
    }

    /// <summary>
    /// Görev çubuğunda görünen HER pencere damgalanmalı. Login penceresi de sabitlenebilir;
    /// yalnızca kabuğu damgalamak kullanıcının login ekranından sabitlemesi hâlinde açık kalır.
    /// </summary>
    [Theory]
    [InlineData("LoginWindow.xaml.cs")]
    [InlineData("Views/Shell/ShellWindow.xaml.cs")]
    public void Gorev_cubugunda_gorunen_pencereler_damgalaniyor(string relative)
    {
        var code = ReadUiFile(relative.Split('/'));

        Assert.Contains("TaskbarIdentity.Apply(this)", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Pencereler kurulum durumunu ELLE geçirmemeli. Kabuk için bu ayrıca mimari bir
    /// kuraldır: güncelleme kontrolü kabukta değil UpdateCheckFlow'da yaşar
    /// (bkz. ShellFullMigrationTests.Guncelleme_kontrolu_tek_yerde).
    /// </summary>
    [Theory]
    [InlineData("LoginWindow.xaml.cs")]
    [InlineData("Views/Shell/ShellWindow.xaml.cs")]
    public void Pencereler_kurulum_durumunu_elle_gecirmiyor(string relative)
    {
        var code = ReadUiFile(relative.Split('/'));

        Assert.DoesNotContain("TaskbarIdentity.Apply(this,", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// ClickOnce kurulum tespiti TEK YERDE olmalı. İki ayrı kopya kalırsa biri değişip
    /// diğeri kalabilir; o zaman güncelleme akışı ile görev çubuğu kimliği farklı
    /// şeye inanır — hata da ancak kullanıcıda görünür.
    /// </summary>
    [Fact]
    public void Kurulum_tespiti_tek_yerde()
    {
        var owners = UiSourceLocator.CsFiles()
            .Where(p => File.ReadAllText(p, Encoding.UTF8)
                            .Contains(@"Environment.SpecialFolder.LocalApplicationData), ""Apps""",
                                      StringComparison.Ordinal))
            .Select(UiSourceLocator.Relative)
            .ToList();

        Assert.Equal(["DeploymentSettings.cs"], owners);
    }

    /// <summary>
    /// Yorumlar taramadan muaf: kaldırılan hatayı ANLATAN açıklamalar da eski yolu yazıyor.
    /// Hem blok (&lt;# … #&gt;) hem satır yorumları temizlenir.
    /// </summary>
    private static string StripPowerShellComments(string script)
    {
        var withoutBlocks = Regex.Replace(script, @"<#[\s\S]*?#>", string.Empty);

        return string.Join('\n', withoutBlocks
            .Split('\n')
            .Select(line => Regex.Replace(line, @"(?<!`)#.*$", string.Empty)));
    }
}
