using System.Text;
using System.Text.RegularExpressions;
using YonetimFinansalIslemTakipSistemi.UI.Common;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.Reports;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// 1.0.1.4 sprinti — rapor ve günlük kullanım kalemlerinin davranış sözleşmeleri.
/// </summary>
public class SprintReportsUxTests
{
    private static string UiFile(params string[] path) =>
        File.ReadAllText(Path.Combine([UiSourceLocator.UiProjectDirectory, .. path]), Encoding.UTF8);

    private static string RepoFile(params string[] path) =>
        File.ReadAllText(Path.Combine(
            [Path.GetFullPath(Path.Combine(UiSourceLocator.UiProjectDirectory, "..", "..")), .. path]), Encoding.UTF8);

    // ── Borç / Alacak yönü ───────────────────────────────────────────────

    /// <summary>
    /// ÜÇ KOD YOLU AYNI YÖNDE OLMALI.
    ///
    /// Bulunan hata: rapor ekranındaki tablo Giriş'i ALACAK kolonuna, önizleme ve
    /// PDF/Excel ise BORÇ kolonuna yazıyordu. Aynı rapor ekranda ve belgede farklı
    /// görünüyordu; hiçbir test bunu kapsamıyordu.
    ///
    /// Kural: Giriş = Borç (alan borçludur), Çıkış = Alacak (veren alacaklıdır).
    /// </summary>
    [Theory]
    [InlineData("ViewModels", "Reports", "ReportViewModel.cs")]
    [InlineData("Views", "Reports", "ReportPreviewView.xaml.cs")]
    public void Giris_borc_kolonuna_yaziliyor(params string[] path)
    {
        var source = UiFile(path);

        // Ekran ve önizleme aynı ifadeyi kullanır: Borç alanı inflow'da DOLU olur.
        Assert.Matches(@"TryBorc:\s*isInflow\s*\?\s*tryAmt\s*:\s*0m", source);
        Assert.Matches(@"TryAlacak:\s*isInflow\s*\?\s*0m\s*:\s*tryAmt", source);

        // Ters eşleme geri gelmesin
        Assert.DoesNotContain("TryBorc:   isInflow ? 0m     : tryAmt", source, StringComparison.Ordinal);
    }

    /// <summary>PDF/Excel üreticisi de aynı yönde olmalı.</summary>
    [Fact]
    public void Disa_aktarmada_da_giris_borc()
    {
        var source = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                              "Services", "ReportExportService.cs");

        Assert.Matches(@"if\s*\(isInflow\)\s*tryBorc\s*=\s*ca\.TotalAmount;\s*else\s*tryAlacak", source);
    }

    // ── Rapor şablonu filtreleri ─────────────────────────────────────────

    /// <summary>
    /// Şablon filtreleri KAYIPSIZ dönmeli: kaydedip geri yükleyen kullanıcı aynı
    /// raporu almalı. Alan kaybı sessizce yanlış rapor üretirdi.
    /// </summary>
    [Fact]
    public void Filtre_durumu_kayipsiz_geri_yukleniyor()
    {
        var original = new ReportFilterState(
            new DateTime(2026, 1, 1), new DateTime(2026, 3, 31),
            "Giriş", "USD", "kira", true);

        var json    = System.Text.Json.JsonSerializer.Serialize(original);
        var restored = System.Text.Json.JsonSerializer.Deserialize<ReportFilterState>(json);

        Assert.Equal(original, restored);
    }

    /// <summary>
    /// Şablonlar ORTAK kullanılır: kaydetme ve silme onay ister, çünkü değişiklik
    /// herkesi etkiler.
    /// </summary>
    [Fact]
    public void Sablon_kaydetme_ve_silme_onay_istiyor()
    {
        var vm = UiFile("ViewModels", "Reports", "ReportViewModel.cs");

        Assert.Contains("ShowConfirmation", vm, StringComparison.Ordinal);
        Assert.Contains("tüm kullanıcılar", vm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Şablon seçmek raporu KENDİLİĞİNDEN çalıştırmamalı — sessiz sorgu olmaz.</summary>
    [Fact]
    public void Sablon_secimi_kendiliginden_sorgu_atmiyor()
    {
        var vm = UiFile("ViewModels", "Reports", "ReportViewModel.cs");

        var setter = Regex.Match(vm, @"public ReportTemplateDto\? SelectedTemplate[\s\S]*?\n    \}").Value;

        Assert.NotEmpty(setter);
        Assert.Contains("ApplyFilters", setter, StringComparison.Ordinal);
        Assert.DoesNotContain("LoadAsync", setter, StringComparison.Ordinal);
    }

    // ── Dışa aktarma ─────────────────────────────────────────────────────

    /// <summary>Dört biçim de tek menüden sunulmalı.</summary>
    [Theory]
    [InlineData("ExportPdf_Click")]
    [InlineData("ExportExcel_Click")]
    [InlineData("ExportCsv_Click")]
    [InlineData("CopyToClipboard_Click")]
    public void Disa_aktarma_secenekleri_ekranda_bagli(string handler)
    {
        Assert.Contains(handler, UiFile("Views", "Reports", "ReportScreen.xaml"), StringComparison.Ordinal);
        Assert.Contains(handler, UiFile("Views", "Reports", "ReportScreen.xaml.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Finansal veri dışa aktarımı DENETLENİR — hedef dosya da olsa pano da olsa.
    /// Panoya kopyalama denetlenmezse veri izsiz çıkabilirdi.
    /// </summary>
    [Fact]
    public void Panoya_kopyalama_da_denetleniyor()
    {
        var code = UiFile("Views", "Reports", "ReportScreen.xaml.cs");

        var clipboard = Regex.Match(code, @"private void CopyToClipboard_Click[\s\S]*?\n    \}").Value;

        Assert.NotEmpty(clipboard);
        Assert.Contains("WriteExportAudit", clipboard, StringComparison.Ordinal);
    }

    /// <summary>
    /// ÖNİZLEME AYRI PENCEREDE. Sağ panelde canlı önizleme denendi; manuel testte
    /// rapor çalışma alanını daralttığı için geri alındı. Ekranda görünür bir
    /// "Önizleme" düğmesi olmalı, panel ve gizle/göster durumu OLMAMALI.
    /// </summary>
    [Fact]
    public void Onizleme_ayri_pencerede_aciliyor()
    {
        var xaml = UiFile("Views", "Reports", "ReportScreen.xaml");
        var code = UiFile("Views", "Reports", "ReportScreen.xaml.cs");

        Assert.Contains("Click=\"Preview_Click\"", xaml, StringComparison.Ordinal);
        Assert.Contains("new ReportPreviewWindow(", code, StringComparison.Ordinal);

        Assert.True(File.Exists(Path.Combine(UiSourceLocator.UiProjectDirectory,
                                             "Views", "Reports", "ReportPreviewWindow.xaml")),
                    "Önizleme penceresi yok.");
    }

    /// <summary>Panel ve gizle/göster durumu tamamen kalkmalı — yarım kalmış bir kalıntı bırakılmaz.</summary>
    [Fact]
    public void Sag_panel_onizlemesi_tamamen_kaldirildi()
    {
        var xaml = UiFile("Views", "Reports", "ReportScreen.xaml");
        var code = UiFile("Views", "Reports", "ReportScreen.xaml.cs");

        Assert.DoesNotContain("PreviewPanel",   xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("PreviewColumn",  xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("GridSplitter",   xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("TogglePreview",  xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("TogglePreview",  code, StringComparison.Ordinal);
        Assert.DoesNotContain("_previewWidth",  code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Önizleme görünümü TEK yerde tanımlı kalmalı: pencere yalnızca barındırır.
    /// İki ayrı önizleme işaretlemesi tutulsaydı biri güncellenip diğeri unutulurdu.
    /// </summary>
    [Fact]
    public void Onizleme_gorunumu_tek_yerde()
    {
        var window = UiFile("Views", "Reports", "ReportPreviewWindow.xaml");

        Assert.Contains("ReportPreviewView", window, StringComparison.Ordinal);
        Assert.DoesNotContain("DataGridTextColumn", window, StringComparison.Ordinal);
    }

    /// <summary>
    /// DIŞA AKTARMA ÖNİZLEMEDEN BAĞIMSIZ: menü her zaman ekranda durur ve
    /// önizleme penceresi dışa aktarma düğmesi taşımaz.
    /// </summary>
    [Fact]
    public void Disa_aktarma_onizlemeye_bagli_degil()
    {
        Assert.Contains("Dışa Aktar", UiFile("Views", "Reports", "ReportScreen.xaml"), StringComparison.Ordinal);

        // Önizleme penceresi dışa aktarma EYLEMİ taşımamalı. Açıklama metninde
        // "PDF/Excel" geçebilir (çıktıyla aynı göründüğünü söyler) — aranan şey
        // düğme/işleyici olmalı, kelime değil.
        var window = UiFile("Views", "Reports", "ReportPreviewWindow.xaml");

        Assert.DoesNotContain("Click=\"Save",   window, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=\"Export", window, StringComparison.Ordinal);

        var code = UiFile("Views", "Reports", "ReportPreviewWindow.xaml.cs");
        Assert.DoesNotContain("IReportExportService", code, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveFileDialog",       code, StringComparison.Ordinal);
    }

    // ── Tarih kısayolları ────────────────────────────────────────────────

    [Theory]
    [InlineData("b")]
    [InlineData("bugün")]
    [InlineData("BUGUN")]
    public void Bugun_kisayollari_bugunu_veriyor(string text) =>
        Assert.Equal(DateTime.Today, DateInput.Resolve(text));

    [Theory]
    [InlineData("d")]
    [InlineData("dün")]
    public void Dun_kisayollari_dunu_veriyor(string text) =>
        Assert.Equal(DateTime.Today.AddDays(-1), DateInput.Resolve(text));

    [Fact]
    public void Yarin_kisayolu_yarini_veriyor() =>
        Assert.Equal(DateTime.Today.AddDays(1), DateInput.Resolve("y"));

    [Fact]
    public void Ay_basi_ve_sonu_kisayollari()
    {
        var start = DateInput.Resolve("ab");
        var end   = DateInput.Resolve("as");

        Assert.Equal(1, start!.Value.Day);
        Assert.Equal(DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month), end!.Value.Day);
    }

    /// <summary>Tek başına sayı AYIN GÜNÜ demektir.</summary>
    [Fact]
    public void Sayi_ayin_gunu_olarak_okunuyor() =>
        Assert.Equal(15, DateInput.Resolve("15")!.Value.Day);

    /// <summary>
    /// TANINMAYAN metne DOKUNULMAZ: DatePicker'ın kendi tam tarih ayrıştırması
    /// ("15.03.2026") çalışmaya devam etmeli.
    /// </summary>
    [Theory]
    [InlineData("15.03.2026")]
    [InlineData("filanca")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("99")]
    public void Taninmayan_metin_donusturulmuyor(string? text) =>
        Assert.Null(DateInput.Resolve(text));

    /// <summary>Kısayollar TÜM tarih alanlarında geçerli olmalı — örtük stile bağlı.</summary>
    [Fact]
    public void Kisayollar_tum_tarih_alanlarina_bagli()
    {
        var controls = UiFile("Resources", "Controls.xaml");

        var datePickerStyle = Regex.Match(controls,
            @"<Style TargetType=""\{x:Type DatePicker\}""[\s\S]*?<Setter Property=""Template""").Value;

        Assert.Contains("common:DateInput.Enabled", datePickerStyle, StringComparison.Ordinal);
    }

    // ── Login ────────────────────────────────────────────────────────────

    /// <summary>Hata alanın KENDİSİNDE görünmeli: kırmızı çerçeve + alan altı açıklama.</summary>
    [Theory]
    [InlineData("HasUserNameError")]
    [InlineData("HasPasswordError")]
    public void Login_hatali_alani_isaretliyor(string flag)
    {
        var xaml = UiFile("LoginWindow.xaml");

        Assert.Contains($"Binding {flag}", xaml.Replace("{Binding ", "Binding "), StringComparison.Ordinal);
        Assert.Contains("Theme.Danger", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Login_hata_metinleri_alan_altinda()
    {
        var xaml = UiFile("LoginWindow.xaml");

        Assert.Contains("{Binding UserNameError}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding PasswordError}", xaml, StringComparison.Ordinal);
        Assert.Contains("FieldError", xaml, StringComparison.Ordinal);
    }

    /// <summary>ŞİFRE ASLA SAKLANMAZ — "beni hatırla" yalnızca kullanıcı adını tutar.</summary>
    [Fact]
    public void Beni_hatirla_sifreyi_saklamiyor()
    {
        var code = UiFile("LoginWindow.xaml.cs");

        Assert.Contains("SaveLastUsernameAsync", code, StringComparison.Ordinal);
        Assert.DoesNotContain("SavePassword", code, StringComparison.OrdinalIgnoreCase);

        var vm = UiFile("ViewModels", "Login", "LoginViewModel.cs");
        Assert.Contains("şifre asla", vm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Kutu kapatılırsa daha önce kaydedilmiş ad da temizlenmeli.</summary>
    [Fact]
    public void Beni_hatirla_kapatilinca_ad_temizleniyor()
    {
        var code = UiFile("LoginWindow.xaml.cs");

        Assert.Contains("_vm.RememberMe &&", code, StringComparison.Ordinal);
        Assert.Contains("string.Empty", code, StringComparison.Ordinal);
    }

    // ── Ekran kilidi ─────────────────────────────────────────────────────

    /// <summary>
    /// Kilit OTURUMU SONLANDIRMAZ: üstüne katman biner, açık sekmeler ve
    /// kaydedilmemiş veri korunur.
    /// </summary>
    [Fact]
    public void Kilit_oturumu_sonlandirmiyor()
    {
        var code = UiFile("Views", "Shell", "ShellWindow.Lock.cs");

        Assert.Contains("LockOverlay.Visibility = Visibility.Visible", code, StringComparison.Ordinal);

        // Kilitlenme anında çıkış YAPILMAMALI — Lock() içinde logout çağrısı olmamalı
        var lockMethod = Regex.Match(code, @"private void Lock\(\)[\s\S]*?\n    \}").Value;
        Assert.NotEmpty(lockMethod);
        Assert.DoesNotContain("Logout", lockMethod, StringComparison.Ordinal);
    }

    /// <summary>
    /// Kilit açma YENİDEN GİRİŞ DEĞİLDİR: izinler yeniden yüklenmez, "giriş yaptı"
    /// denetim kaydı yazılmaz. Aksi halde her kilit açılışı yeni oturum gibi görünürdü.
    /// </summary>
    [Fact]
    public void Kilit_acma_yeniden_giris_degil()
    {
        var code = UiFile("Views", "Shell", "ShellWindow.Lock.cs");

        Assert.Contains("VerifyPasswordAsync", code, StringComparison.Ordinal);
        Assert.DoesNotContain("AuthenticateAsync", code, StringComparison.Ordinal);
    }

    /// <summary>Varsayılan KAPALI: özellik eklendi diye kimsenin ekranı kilitlenmemeli.</summary>
    [Fact]
    public void Kilit_varsayilan_kapali()
    {
        var handler = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Application",
                               "Features", "Settings", "UserPreferences", "GetUserPreferenceHandler.cs");

        Assert.Contains("?? 0", handler, StringComparison.Ordinal);

        var code = UiFile("Views", "Shell", "ShellWindow.Lock.cs");
        Assert.Contains("if (_lockTimeoutMinutes <= 0)", code, StringComparison.Ordinal);
        Assert.Contains("StopLockTimer();", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Süre değişince MEVCUT oturumda geçerli olmalı: kullanıcı ayarı değiştirip
    /// yeniden giriş yapmak zorunda kalmasın. Kapalıya çekilirse zamanlayıcı durur.
    /// </summary>
    [Fact]
    public void Kilit_suresi_ayardan_sonra_hemen_uygulaniyor()
    {
        var shell = UiFile("Views", "Shell", "ShellWindow.xaml.cs");
        var lockCode = UiFile("Views", "Shell", "ShellWindow.Lock.cs");

        Assert.Contains("ReloadLockSettingsAsync()", shell, StringComparison.Ordinal);
        Assert.Contains("internal async Task ReloadLockSettingsAsync()", lockCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ayar her kaydedildiğinde girdi aboneliği TEKRAR eklenmemeli; kopya abonelik
    /// birikirse aynı olay defalarca işlenir (bkz. Faz F4 tema aboneliği hatası).
    /// </summary>
    [Fact]
    public void Girdi_aboneligi_bir_kez_ekleniyor()
    {
        var code = UiFile("Views", "Shell", "ShellWindow.Lock.cs");

        Assert.Contains("if (_lockActivityHooked) return;", code, StringComparison.Ordinal);
    }

    /// <summary>Kilit ayarı kullanıcının BULABİLECEĞİ bir yerde olmalı.</summary>
    [Fact]
    public void Kilit_ayari_menuden_erisilebilir()
    {
        var shell = UiFile("Views", "Shell", "ShellWindow.xaml");

        // Menü adı yalnızca "Harf Duyarlılığı" olsaydı kullanıcı kilit ayarını
        // orada aramazdı — nitekim manuel testte bulunamadı.
        Assert.Contains("Kullanıcı Ayarlarım", shell, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"Harf Duyarlılığı\"", shell, StringComparison.Ordinal);

        var settings = UiFile("Views", "Settings", "TextCaseSettingsWindow.xaml");
        Assert.Contains("LockTimeoutCombo", settings, StringComparison.Ordinal);
    }

    // ── Mail ayarları adlandırması ───────────────────────────────────────

    /// <summary>
    /// Mail menüsünün TEK girişi olmalı.
    ///
    /// İlk turda etiketleri ayırmayı denedim ("Sistem Mail Ayarları" /
    /// "Mail Ayarlarım") ama manuel kullanımda ikisi de AYNI pencereyi AYNI
    /// alanlarla açtığı için ayrım kullanıcıya ulaşmadı. Mükerrer giriş kaldırıldı.
    /// Ayrıntılı sözleşme: ReportHeaderRevisionTests.
    /// </summary>
    [Fact]
    public void Mail_menusu_tek_giris()
    {
        var shell = UiSourceLocator.MarkupOnly(UiFile("Views", "Shell", "ShellWindow.xaml"));

        Assert.Contains("Content=\"Mail Ayarları\"", shell, StringComparison.Ordinal);
        Assert.DoesNotContain("Mail Ayarlarım",      shell, StringComparison.Ordinal);
    }

    // ── Kargo PDF künyesi ────────────────────────────────────────────────

    /// <summary>
    /// KÜNYE TEK ÜRETİCİDEN. Finans ve kargo aynı başlığı basar; iki ayrı
    /// formatter tutulduğu için künye finansa eklenmiş, kargoya hiç ulaşmamıştı.
    /// </summary>
    [Theory]
    [InlineData("ReportExportService.cs")]
    [InlineData("QuestPdfCargoReportExporter.cs")]
    public void Pdf_kunyesi_ortak_ureticiden(string file)
    {
        var source = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure", "Services", file);

        Assert.Contains("ReportPdfHeader.Compose", source, StringComparison.Ordinal);
    }

    /// <summary>Kargo künyesi istenen tüm alanları taşımalı.</summary>
    [Fact]
    public void Kargo_kunyesi_tam()
    {
        var cargo = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                             "Services", "QuestPdfCargoReportExporter.cs");

        Assert.Contains("ReportTitle = \"Kargo Raporu\"", cargo, StringComparison.Ordinal);
        Assert.Contains("Period      = ReportPdfHeader.FormatPeriod", cargo, StringComparison.Ordinal);
        Assert.Contains("Filters     = report.FilterSummary", cargo, StringComparison.Ordinal);

        var header = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                              "Services", "ReportPdfHeader.cs");

        Assert.Contains("Oluşturan:", header, StringComparison.Ordinal);
        Assert.Contains(".Image(", header, StringComparison.Ordinal);

        // Zaman damgasının adı ikinci turda "Alındığı tarih" → "Rapor Tarihi"
        // oldu; sıra ve tekrar kuralları ReportHeaderRevisionTests'te.
        Assert.Contains("Rapor Tarihi :", header, StringComparison.Ordinal);
    }

    /// <summary>Dönem ifadesi iki raporda AYNI biçimde yazılmalı.</summary>
    [Fact]
    public void Donem_bicimi_ortak()
    {
        var header = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Infrastructure",
                              "Services", "ReportPdfHeader.cs");

        Assert.Contains("public static string FormatPeriod", header, StringComparison.Ordinal);
    }

    /// <summary>Doğrulama yapılamıyorsa kilit AÇILMAZ — bağlantı yokluğu kilidi geçersiz kılmamalı.</summary>
    [Fact]
    public void Dogrulama_yapilamazsa_kilit_acilmiyor()
    {
        var code = UiFile("Views", "Shell", "ShellWindow.Lock.cs");

        var catchBlock = Regex.Match(code, @"catch \(Exception ex\)\s*\{[\s\S]*?Doğrulama yapılamadı[\s\S]*?\}").Value;

        Assert.NotEmpty(catchBlock);
        Assert.DoesNotContain("Unlock()", catchBlock, StringComparison.Ordinal);
    }

    // ── TCMB otomatik çekme ──────────────────────────────────────────────

    /// <summary>
    /// Otomatik çekme MEVCUT işleyiciyi kullanmalı — ikinci bir çekme yolu üretilmemeli.
    /// </summary>
    [Fact]
    public void Otomatik_cekme_mevcut_isleyiciyi_kullaniyor()
    {
        var code = UiFile("Services", "DailyExchangeRateFetcher.cs");

        Assert.Contains("FetchTcmbExchangeRatesHandler", code, StringComparison.Ordinal);
        Assert.DoesNotContain("HttpClient", code, StringComparison.Ordinal);
    }

    /// <summary>Günde bir kez; işaret yalnızca BAŞARIDA yazılır ki başarısız gün yarın tekrar denensin.</summary>
    [Fact]
    public void Basarisiz_cekme_gunu_isaretlemiyor()
    {
        var code = UiFile("Services", "DailyExchangeRateFetcher.cs");

        var failurePath = Regex.Match(code, @"if \(!result\.Success\)[\s\S]*?return false;").Value;

        Assert.NotEmpty(failurePath);
        Assert.DoesNotContain("UpsertAsync", failurePath, StringComparison.Ordinal);
    }

    /// <summary>Açılış BEKLEMEZ: TCMB yavaşsa kabuk yine de hemen açılmalı.</summary>
    [Fact]
    public void Kur_cekme_acilisi_bloklamiyor()
    {
        var app = UiFile("App.xaml.cs");

        Assert.Contains("_ = scope.ServiceProvider.GetRequiredService<Services.DailyExchangeRateFetcher>()",
                        app, StringComparison.Ordinal);
    }

    // ── Konsolide varlık ─────────────────────────────────────────────────

    /// <summary>
    /// Kur eksikse toplam EKSİKTİR ve bu açıkça söylenir. Eksik kuru 1 varsaymak ya
    /// da sessizce atlamak, olduğundan farklı bir varlık rakamı gösterirdi.
    /// </summary>
    [Fact]
    public void Eksik_kur_toplama_katilmiyor_ve_bildiriliyor()
    {
        var handler = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Application",
                               "Features", "CashTransactions", "Queries", "GetConsolidatedBalance",
                               "GetConsolidatedBalanceHandler.cs");

        Assert.Contains("missing.Add(\"USD\")", handler, StringComparison.Ordinal);
        Assert.Contains("missing.Add(\"EUR\")", handler, StringComparison.Ordinal);
        Assert.Contains("IsComplete", handler, StringComparison.Ordinal);

        var vm = UiFile("ViewModels", "CashTransactions", "CashTransactionListViewModel.cs");
        Assert.Contains("EKSİK", vm, StringComparison.Ordinal);
    }

    /// <summary>Çevrimde DÖVİZ ALIŞ kuru kullanılır — elde tutulan dövizin karşılığı budur.</summary>
    [Fact]
    public void Cevrimde_doviz_alis_kuru_kullaniliyor()
    {
        var handler = RepoFile("src", "YonetimFinansalIslemTakipSistemi.Application",
                               "Features", "CashTransactions", "Queries", "GetConsolidatedBalance",
                               "GetConsolidatedBalanceHandler.cs");

        Assert.Contains("latest.ForexBuying", handler, StringComparison.Ordinal);
        Assert.DoesNotContain("ForexSelling", handler, StringComparison.Ordinal);
    }

    /// <summary>Rakamın hangi tarihli kurla çevrildiği ekranda görünmeli.</summary>
    [Fact]
    public void Cevrim_kuru_ekranda_bildiriliyor()
    {
        var xaml = UiFile("Views", "CashTransactions", "CashTransactionsScreen.xaml");

        Assert.Contains("{Binding ConsolidatedTotal", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding ConsolidatedNote}", xaml, StringComparison.Ordinal);
    }
}
