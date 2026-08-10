using System.Text;
using System.Windows;
using System.Windows.Controls;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.UI.Common;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.Reports;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// 1.0.1.4 ikinci manuel test turu — künye, logo, dışa aktar düğmesi ve mail menüsü.
/// </summary>
public class ReportHeaderRevisionTests
{
    private static string UiFile(params string[] path) =>
        File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8);

    private static string RepoFile(params string[] path) =>
        File.ReadAllText(Path.Combine(
            [Path.GetFullPath(Path.Combine(UiSourceLocator.UiProjectDirectory, "..", "..")), .. path]), Encoding.UTF8);

    // ── 1) Dışa Aktar düğmesi ────────────────────────────────────────────

    /// <summary>
    /// Vurgu görünümü TOKEN'lardan gelmeli — ham renk eklenmemeli.
    /// </summary>
    [Fact]
    public void Disa_aktar_stili_token_kullaniyor()
    {
        var style = ExportMenuStyleMarkup();

        Assert.Contains("Theme.Primary",           style, StringComparison.Ordinal);
        Assert.Contains("Theme.PrimaryHover",      style, StringComparison.Ordinal);
        Assert.Contains("Theme.PrimaryPressed",    style, StringComparison.Ordinal);
        Assert.Contains("Theme.DisabledBackground",style, StringComparison.Ordinal);
        Assert.Contains("Theme.OnPrimary",         style, StringComparison.Ordinal);

        // Ham hex yasak: tema değişince donuk kalırdı.
        Assert.DoesNotMatch("#[0-9A-Fa-f]{6}", style);
    }

    /// <summary>Hover, basılı ve devre dışı durumları TANIMLI olmalı.</summary>
    [Theory]
    [InlineData("IsMouseOver")]
    [InlineData("IsSubmenuOpen")]
    [InlineData("IsEnabled")]
    public void Disa_aktar_durumlari_tanimli(string trigger) =>
        Assert.Contains($"Property=\"{trigger}\"", ExportMenuStyleMarkup(), StringComparison.Ordinal);

    /// <summary>Mevcut ikon sisteminden dışa aktarma ikonu kullanılmalı.</summary>
    [Fact]
    public void Disa_aktar_mevcut_ikon_sistemini_kullaniyor()
    {
        var style = ExportMenuStyleMarkup();

        Assert.Contains("Icon.Download",    style, StringComparison.Ordinal);
        Assert.Contains("Icon.ChevronDown", style, StringComparison.Ordinal);

        // Ham geometri yazılmamalı — ikon seti tek kaynak.
        Assert.DoesNotContain("Data=\"M", style, StringComparison.Ordinal);
    }

    /// <summary>
    /// İkon anahtarları DynamicResource ile çözülmeli: bu sözlük Icons.xaml'ın
    /// KARDEŞİDİR ve StaticResource kardeş sözlüğü ayrıştırma anında göremez.
    /// </summary>
    [Fact]
    public void Ikonlar_dinamik_cozuluyor()
    {
        var style = ExportMenuStyleMarkup();

        Assert.Contains("{DynamicResource Icon.Download}", style, StringComparison.Ordinal);
        Assert.DoesNotContain("{StaticResource Icon.", style, StringComparison.Ordinal);
    }

    [Fact]
    public void Rapor_ekrani_vurgu_stilini_kullaniyor() =>
        Assert.Contains("Style=\"{StaticResource ExportMenu}\"",
                        UiFile("Views", "Reports", "ReportScreen.xaml"), StringComparison.Ordinal);

    /// <summary>Stil iki temada da yüklenebilmeli.</summary>
    [Theory]
    [InlineData("LightTheme")]
    [InlineData("DarkTheme")]
    public void Disa_aktar_stili_iki_temada_yukleniyor(string theme)
    {
        ThemeTestHost.ApplyTheme(theme);

        ThemeTestHost.Run(() =>
        {
            var style = WpfApp.Current.TryFindResource("ExportMenu") as Style;

            Assert.NotNull(style);
            Assert.Equal(typeof(MenuItem), style!.TargetType);
        });
    }

    private static string ExportMenuStyleMarkup()
    {
        var markup = UiFile("Resources", "AppStyles.xaml");

        var start = markup.IndexOf("x:Key=\"ExportMenu\"", StringComparison.Ordinal);
        Assert.True(start >= 0, "ExportMenu stili bulunamadı.");

        var end = markup.IndexOf("</Style>", start, StringComparison.Ordinal);
        return markup[start..end];
    }

    // ── 2) Logo ──────────────────────────────────────────────────────────

    /// <summary>
    /// TEK LOGO KAYNAĞI: finans ve kargo aynı kurucudan geçer, iki ayrı
    /// logo yükleme yolu yoktur.
    /// </summary>
    [Fact]
    public void Logo_tek_kaynaktan_geliyor()
    {
        var users = UiSourceLocator.CsFiles()
            .Where(p => File.ReadAllText(p, Encoding.UTF8).Contains("CompanyLogo.Load()", StringComparison.Ordinal))
            .Select(UiSourceLocator.Relative)
            .ToList();

        // Yalnızca ortak kurucu logoyu okur; ekranlar doğrudan okumaz.
        Assert.Equal(["Common/ReportHeader.cs"], users);
    }

    [Fact]
    public void Iki_rapor_da_ortak_kunye_kurucusunu_kullaniyor()
    {
        Assert.Contains("ReportHeader.Build(", UiFile("Views", "Reports", "ReportScreen.xaml.cs"),
                        StringComparison.Ordinal);
        Assert.Contains("ReportHeader.Build(", UiFile("Views", "Cargo", "CargoDashboardScreen.xaml.cs"),
                        StringComparison.Ordinal);
    }

    /// <summary>PNG saydamlığı korunmalı: logonun arkasına zemin çizilmemeli.</summary>
    [Fact]
    public void Logo_arkasina_zemin_cizilmiyor()
    {
        var header = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                              "Services", "ReportPdfHeader.cs");

        var logoLine = header.Split('\n').First(l => l.Contains(".Image(", StringComparison.Ordinal));

        Assert.DoesNotContain("Background", logoLine, StringComparison.Ordinal);
        Assert.Contains("FitArea", logoLine, StringComparison.Ordinal);   // en-boy oranı korunur
    }

    /// <summary>Önizlemede de oran korunmalı — gerilmiş logo olmamalı.</summary>
    [Fact]
    public void Onizlemede_logo_orani_korunuyor()
    {
        var xaml = UiFile("Views", "Reports", "ReportPreviewView.xaml");

        var logo = xaml.Split('\n').SkipWhile(l => !l.Contains("x:Name=\"HeaderLogo\"", StringComparison.Ordinal))
                       .Take(8);

        Assert.Contains(logo, l => l.Contains("Stretch=\"Uniform\"", StringComparison.Ordinal));
    }

    // ── 3) Tarih düzeni ──────────────────────────────────────────────────

    /// <summary>
    /// "Alındığı Tarih" ifadesi TAMAMEN kalkmalı — karşılığı "Rapor Tarihi".
    /// Aynı anlam için ikinci bir isim dolaşmamalı.
    /// </summary>
    [Fact]
    public void Alindigi_tarih_ifadesi_kalmadi()
    {
        var offenders = UiSourceLocator.CsFiles()
            .Concat(UiSourceLocator.XamlFiles(includeResources: true))
            .Where(p => File.ReadAllText(p, Encoding.UTF8).Contains("Alındığı tarih", StringComparison.OrdinalIgnoreCase))
            .Select(UiSourceLocator.Relative)
            .ToList();

        Assert.Empty(offenders);

        var infra = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                             "Services", "ReportPdfHeader.cs");
        Assert.DoesNotContain("Alındığı tarih", infra, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>"Rapor Tarihi" üstte, "Tarih" hemen altında olmalı.</summary>
    [Fact]
    public void Rapor_tarihi_ustte_tarih_altinda()
    {
        var header = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                              "Services", "ReportPdfHeader.cs");

        var reportDate = header.IndexOf("Rapor Tarihi :", StringComparison.Ordinal);
        var period     = header.IndexOf("Tarih : {info.Period}", StringComparison.Ordinal);

        Assert.True(reportDate >= 0, "'Rapor Tarihi' satırı yok.");
        Assert.True(period     >= 0, "'Tarih' satırı yok.");
        Assert.True(reportDate < period, "'Tarih' satırı 'Rapor Tarihi'nin üstünde.");
    }

    /// <summary>
    /// FİLTRE ÖZETİNDE TARİH TEKRARLANMAZ. Kargo özeti tarihi kendi içinde
    /// taşıyor ve künyede zaten yazılı; iki kez görünüyordu.
    /// </summary>
    [Theory]
    [InlineData("Tarih: 01.01.2026 — 31.03.2026 | Yön: Gelen | Durum: Teslim", "Yön: Gelen | Durum: Teslim")]
    [InlineData("Tarih: 01.01.2026 — 31.03.2026", null)]
    [InlineData("Yön: Giden", "Yön: Giden")]
    [InlineData("", null)]
    public void Filtre_ozetinden_tarih_ayikaniyor(string input, string? expected)
    {
        var actual = InvokeStripPeriod(input);

        Assert.Equal(expected, actual);
    }

    private static string? InvokeStripPeriod(string input)
    {
        var type = Type.GetType(
            "YonetimFinansalIslemTakipSistemi.Infrastructure.Services.ReportPdfHeader, " +
            "YonetimFinansalIslemTakipSistemi.Infrastructure");

        Assert.NotNull(type);

        var method = type!.GetMethod("StripPeriod",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        Assert.NotNull(method);

        return (string?)method!.Invoke(null, [input]);
    }

    // ── 4) Kargo künyesi ─────────────────────────────────────────────────

    /// <summary>
    /// KÖK NEDEN: çağıran künyeyi hiç geçmiyordu (parametre isteğe bağlı olduğu
    /// için sessizce null kalıyordu) — kargo PDF'i logosuz ve oluşturansız basıldı.
    /// </summary>
    [Fact]
    public void Kargo_disa_aktarma_kunyeyi_geciyor()
    {
        var code = UiFile("Views", "Cargo", "CargoDashboardScreen.xaml.cs");

        Assert.Contains("exporter.Export(_lastReport, header)", code, StringComparison.Ordinal);
        Assert.DoesNotContain("exporter.Export(_lastReport)", code, StringComparison.Ordinal);
    }

    // ── 5) Künye onay kutuları ───────────────────────────────────────────

    [Theory]
    [InlineData("ShowLogo")]
    [InlineData("ShowGeneratedBy")]
    [InlineData("ShowGeneratedAt")]
    [InlineData("ShowPeriod")]
    public void Kunye_secenekleri_ekranda(string property) =>
        Assert.Contains($"Binding {property}, Mode=TwoWay",
                        UiFile("Views", "Reports", "ReportScreen.xaml").Replace("{Binding ", "Binding "),
                        StringComparison.Ordinal);

    /// <summary>Varsayılan HEPSİ AÇIK — seçenek eklendi diye mevcut çıktı değişmez.</summary>
    [Fact]
    public void Kunye_secenekleri_varsayilan_acik()
    {
        var options = ReportHeaderOptions.All;

        Assert.True(options.ShowLogo);
        Assert.True(options.ShowGeneratedBy);
        Assert.True(options.ShowGeneratedAt);
        Assert.True(options.ShowPeriod);
    }

    /// <summary>
    /// Seçim ŞABLONLA saklanır — ikinci bir tercih sistemi kurulmadı.
    /// Eski şablonlarda alan yoktur ve varsayılanıyla gelir.
    /// </summary>
    [Fact]
    public void Kunye_secenekleri_sablonla_saklaniyor()
    {
        var state = new ReportFilterState(null, null, null, null, null, false,
                                          ShowLogo: false, ShowGeneratedBy: false,
                                          ShowGeneratedAt: true, ShowPeriod: false);

        var json     = System.Text.Json.JsonSerializer.Serialize(state);
        var restored = System.Text.Json.JsonSerializer.Deserialize<ReportFilterState>(json);

        Assert.Equal(state, restored);

        // Eski şablon (alanlar yok) → hepsi açık gelir
        var legacy = System.Text.Json.JsonSerializer.Deserialize<ReportFilterState>(
            """{"StartDate":null,"EndDate":null,"ShowDetails":false}""");

        Assert.True(legacy!.ShowLogo);
        Assert.True(legacy.ShowPeriod);
    }

    /// <summary>Seçim hem önizlemede hem PDF'te AYNI şekilde uygulanmalı.</summary>
    [Fact]
    public void Secim_onizleme_ve_pdfte_ayni_uygulaniyor()
    {
        var preview = UiFile("Views", "Reports", "ReportPreviewView.xaml.cs");
        var pdf     = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                               "Services", "ReportPdfHeader.cs");

        foreach (var flag in new[] { "ShowLogo", "ShowGeneratedBy", "ShowGeneratedAt", "ShowPeriod" })
        {
            Assert.Contains(flag, preview, StringComparison.Ordinal);
            Assert.Contains(flag, pdf,     StringComparison.Ordinal);
        }
    }

    // ── 6) Mail menüsü ───────────────────────────────────────────────────

    /// <summary>
    /// Kullanıcıya AYNI ekranı iki menüden göstermeyiz. "Mail Ayarlarım" girişi
    /// kaldırıldı; tek "Mail Ayarları" kaldı.
    /// </summary>
    [Fact]
    public void Mukerrer_mail_menusu_kaldirildi()
    {
        // Yorumlar hariç: kaldırma gerekçesi doğal olarak kaldırılan girişin adını anar.
        var shell = UiSourceLocator.MarkupOnly(UiFile("Views", "Shell", "ShellWindow.xaml"));

        Assert.Contains("Content=\"Mail Ayarları\"", shell, StringComparison.Ordinal);
        Assert.DoesNotContain("Mail Ayarlarım",        shell, StringComparison.Ordinal);
        Assert.DoesNotContain("ToolPersonalMail",      shell, StringComparison.Ordinal);

        // Kod tarafında da askıda referans kalmamalı.
        Assert.DoesNotContain("ToolPersonalMail",
                              UiFile("Views", "Shell", "ShellWindow.xaml.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Kişisel VERİ YOLU silinmedi: daha önce kişisel ayar kaydetmiş kullanıcının
    /// gönderici hesabı sessizce değişmemeli.
    /// </summary>
    [Fact]
    public void Kisisel_mail_veri_yolu_korundu()
    {
        var service = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                               "Services", "MailSettingsService.cs");

        Assert.Contains("GetPersonalOnlyAsync", service, StringComparison.Ordinal);
        Assert.Contains("UserMail:",            service, StringComparison.Ordinal);
    }

    /// <summary>Yetki davranışı DEĞİŞMEDİ.</summary>
    [Fact]
    public void Mail_yetki_davranisi_korundu()
    {
        var handler = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Application",
                               "Features", "Settings", "MailSettings", "GetMailSettingsHandler.cs");

        Assert.Contains("CanManageMailSettings", handler, StringComparison.Ordinal);
    }
}
