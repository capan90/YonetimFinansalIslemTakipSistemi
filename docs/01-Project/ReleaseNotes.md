# Release Notes

En son sürüm üstte. Her sürüm `v1.0.0.xx` formatındadır.

---

## v1.0.1.5 (2026-11-09) — Düzenlenebilir Mail Taslağı, HTML Mail

> **Migration içermez.** Değişiklikler mail gönderimi ve Mail Hazırla ekranıyla sınırlıdır.

**Eklendi:**
- **Mail Hazırla** ekranında mesaj metni artık **düzenlenebilir taslak**: kullanıcı
  göndermeden önce metni silebilir, değiştirebilir, yeni metin ekleyebilir. Gönderilen ve
  "Kopyala" ile alınan metin kutudaki son hâlidir. Metin tamamen boşsa mail gönderilmez.
- Kargo bildirim maili **HTML** olarak gider: yazı 12pt (Outlook varsayılanı 11pt), takip
  linki tıklanabilir. HTML göstermeyen istemciler için düz metin alternatifi korunur.

**Düzeltildi:**
- Gönderim hatası sonrası "Mail Gönder" butonu ikonunu kaybedip metne dönüşüyordu.

**Teknik:**
- `MailHtmlFormatter` — düz metin → HTML (encode + link); mail `multipart/alternative`.
- `csproj` `AssemblyVersion` ve pubxml `PublishVersion` 1.0.1.5'e senkronlandı
  (1.0.1.3 / 1.0.1.2'de geride kalmışlardı; yayın sürümü publish script parametresinden gelir).
- Test: 1099 (312 çekirdek + 787 UI). Build: 0 hata / 0 uyarı.

---

## Yayımlanmamış — Koyu Tema Üretime Hazır

> **Sürüm numarası henüz artırılmadı.** `AssemblyVersion` `1.0.1.2` olarak duruyor.
> Yayın kararı verildiğinde `csproj` `AssemblyVersion`, pubxml `PublishVersion` ve
> `version.json` birlikte güncellenmelidir.

> **Migration içermez.** Değişiklikler UI katmanıyla sınırlıdır; şema tarafında iş yoktur.
> `ApplicationSettings.UI:Theme` anahtarı prod'da "Light" duruyor olacak — ilk açılışta
> varsayılanın ne kalacağına karar verilmeli (geçerli değerler: Light / Dark / System).

**Düzeltildi:**
- **Koyu temada menüler görünmüyordu.** `Yönetim / Kargo Takip / Ayarlar / Yardım`
  başlıkları ve açılan alt menüler zeminle birleşiyordu. Yardım menüsü ancak tahmini
  konuma tıklanınca bulunabiliyordu.
- **Alt ekranlarda metin ve kontroller kayboluyordu.** Zemin rengi verilmeyen pencereler
  koyu temada beyaz kalıyor, üzerine açık renkli metin biniyordu. 31 pencere etkileniyordu.
- **Filtre alanları okunmuyordu.** ComboBox'ın kapalı değeri ve açılır listesi, TextBox'a
  yazılan metin ve metni seçtiğinizde görünürlüğü, DatePicker ve takvim penceresi.
- **Kargo ekranlarında** yüzey / metin / aktif-pasif ayrımı kaybolmuştu; navigasyon şeridi
  butonları hover'da şeritten kopuyordu.
- **Rapor Önizleme'de beyaz kâğıt görünümü kaybolmuştu**, yazdırılacak içerik tema ile
  birlikte renk değiştiriyordu. Önizleme artık uygulama temasından bağımsız: kâğıt her
  zaman beyaz, rakamlar her zaman baskıya uygun koyu yeşil/kırmızı — PDF/Excel çıktısıyla
  birebir aynı. Pencere çerçevesi ve araç çubuğu temayı takip etmeye devam eder.
- **Sistem Logları** seviye renkleri tema değiştiğinde açık listede güncellenmiyordu.
  Koyu temadaki `Bilgi` tonu fazla baskındı, sakinleştirildi. `Kritik` artık `Hata`dan
  ayrı görünüyor (tek dolu seviye). Seviye ayrımı yalnızca renge bağlı değil — rozet
  metni her zaman yazılı.
- Devre dışı buton yazısı ve beş durum rengi WCAG AA eşiğinin altındaydı; ölçülüp
  düzeltildi.

**Teknik:**
- `Resources/Controls.xaml` — Menu, ComboBox, TextBox, Button, DatePicker, CheckBox,
  GroupBox, ToolTip, ScrollBar ve diğerleri için tema uyumlu şablonlar. WPF'in yerleşik
  şablonları renkleri sabit hex olarak taşır ve tema sözlüğünü hiç görmez; koyu temanın
  kırılma sebebi buydu.
- `Resources/PrintStyles.xaml` — rapor önizlemesi için temadan bağımsız baskı katmanı.
- Fırça döndüren üç converter kaldırıldı (bağlama başına bir kez çalışıp donuyorlardı);
  yerlerini DataTrigger + DynamicResource aldı. `ThemeBrush.Apply()` code-behind için
  `SetResourceReference` sarmalayıcısı.
- Menu / Popup / Input / ComboBox / Navigation / Critical / PrintPreview semantik rolleri;
  Light–Dark parite tam.
- `BasedOn`'suz 13 stil tema zincirine bağlandı — BasedOn'suz bir stil kontrolü
  uygulamanın temasından tamamen koparır.
- Yeni test projesi `YonetimFinansalIslemTakipSistemi.UiTests` (197 test): Light/Dark
  parite, 68 semantik çift kontrast, 40 pencere × 2 tema XAML parse, 45 satırlık kontrol
  durum matrisi, 213 metin öğesi üzerinde pencere ağacı taraması, stil zinciri ve ham
  renk denetimi.
- Doküman: ADR-005 (durum → Kabul Edildi), ThemeEngine, ColorTokenMap, CodingStandards
  (üç yeni kural), Roadmap (teknik borç kapatıldı).
- Test: 499 (302 + 197). Build: 0 hata / 0 uyarı.

---

## v1.0.1.2 (2026-08-04) — Mail Rehberi, Çoklu Alıcı, İsim Önerileri

> ⚠ **Bu sürüm migration içerir:** `20260804112346_AddMailContacts`.
> Yayından önce production DB yedeği alınmalı ve migration elle uygulanmalıdır.
> Yalnızca yeni `mail_contacts` tablosunu oluşturur, mevcut tablolara dokunmaz.

**Eklendi:**
- **Mail Rehberi** (Kargo Takip → Mail Rehberi): ortak alıcı/CC rehberi. "Varsayılan CC"
  işaretli kişiler kargo mail bildirimi ekranı açılınca CC alanına otomatik eklenir.
  Gönderim sonrası son kullanım tazelenir, sık kullanılanlar listede üste çıkar.
- Mail ekranında **Alıcı ve CC birden fazla adres** kabul eder (`;` / `,` / boşluk).
  "📇 Rehber" butonu ile rehberden çoklu seçim; seçilenler mevcut adreslerin üzerine eklenir.
- Gönderen / Alıcı / Teslim Eden / Teslim Alan alanlarına **geçmiş kayıtlardan otomatik öneri**
  (yön bazlı, son kullanılan üstte). Yeni isim serbestçe yazılabilir.
- Kargo Türü, Kargo Firması ve Firma Rehberi ComboBox'larına **"— Seçim yok —"** satırı —
  yanlış yapılan seçim artık geri temizlenebiliyor.
- Kargo Dashboard'daki 6 özet kartın tamamına ne saydığını anlatan tooltip.

**Düzeltildi:**
- Alıcı alanına ikinci kişi yazılamıyordu; SMTP gönderici tek adres kabul ediyordu.
- Geçersiz e-posta yazıldığında yalnızca "gönderilemedi" deniyordu; artık **hangi adresin**
  hatalı olduğu alanın altında gösteriliyor ve gönder butonu pasifleşiyor.
- "Toplam Bekleyen" kartı, gelen kargoda fiilen kapanmış `Personele Teslim Edildi`
  kayıtlarını da sayıyordu — sayımdan çıkarıldı.
- Dashboard kartı ile kargo raporu "Bekleyen"i ayrı yerlerde hesaplıyordu; tanım
  `CargoShipmentStatusRules` altında tek kaynağa alındı.
- Kayıtta kargo türü boşken form "Evrak" gösteriyordu.

**Teknik:**
- `EmailAddressHelper` — adres ayrıştırma/normalize/doğrulama için tek nokta.
- `TextNormalizer.TurkishIgnoreCase` — `OrdinalIgnoreCase` "YILMAZ" ile "Yılmaz"ı ayrı
  sayıp öneri listesini ikizliyordu.
- Test: 302 (+38). Build: 0 hata / 0 uyarı.

---

## v1.0.0.21 (2026-06-29) — ClickOnce Encoding Fix

**Düzeltildi:**
- `Publish-ClickOnce.ps1`'deki Türkçe karakterler nedeniyle oluşan mojibake (YÃ¶netim...) giderildi.
- Tüm `dotnet-mage` teknik değerleri ASCII-only yapıldı (`$AppName = "Yonetim Finansal Islem Takip Sistemi"`).
- Her publish öncesi publish klasörü temizleniyor — bayat manifest kalma riski ortadan kalktı.

**Eklendi:**
- Publish doğrulama bloğuna ASCII kontrolü ve yasaklı referans (iconFile/AppIcon) kontrolü eklendi.

---

## v1.0.0.20 (2026-06-29) — ClickOnce Icon Hotfix Cleanup

**Düzeltildi:**
- `Publish-ClickOnce.ps1`'den başarısız `-IconFile` XML post-processing kaldırıldı.
- Runtime hatası giderildi: "Dağıtım bildirimi simge dosyasının belirtimini kabul etmez."
- Temiz ve imzalı deployment manifest.

**Not:**
- Masaüstü kısayol ikonu ClickOnce runtime kısıtı nedeniyle özelleştirilemiyor (Won't Fix).

---

## v1.0.0.19 (2026-06-29) — ClickOnce Icon Investigation

**Eklendi:**
- `AppIcon.ico` Application Files klasörüne kopyalanıyor (harmless).

**Sonuç:**
- Desktop shortcut icon üzerinden kaldırıldı; v1.0.0.20'de temizlendi.

---

## v1.0.0.18 (2026-06-29) — Login UX

**Eklendi:**
- Son başarılı giriş kullanıcı adı hatırlanıyor (`user-preferences.json`, `%AppData%`).
- `ILocalUserPreferencesService` — şifre asla kaydedilmez.

**Değişti:**
- Login logo boyutu büyütüldü (180×260).
- Login penceresi yükseltildi (600px).

---

## v1.0.0.17 (2026-06-29) — Login Branding ve Tema

**Eklendi:**
- Login ekranı: logo (LoginIcon.png), "Hoş geldiniz", versiyon metni, telif hakkı.
- ClickOnce ortamında gerçek assembly versiyonu gösterimi.
- `IThemeService`, `ThemeService` — anlık tema değişimi.
- `LightTheme.xaml`, `DarkTheme.xaml`.
- `AppearanceSettingsWindow` (Görünüm Ayarları).

**Not:**
- Koyu tema şimdilik devre dışı (UI hazır, "Yakında" olarak gösterilir).

---

## v1.0.0.16 (2026-06-28) — AES ve SMTP Ayarları

**Eklendi:**
- AES-256 şifreleme ile ayar değerleri güvenli saklanıyor.
- SMTP ayarları DB'ye seed edildi.

---

## v1.0.0.15 (2026-06-27/28) — Sistem Log ve İzleme

**Eklendi:**
- `SystemLog` entity ve DB tablosu.
- `ISystemLogService`: Info / Warning / Error / Critical seviyeleri.
- Kritik hatalarda mail + sistem log; normal hatalarda yalnızca sistem log.
- Sistem Log izleme paneli (yönetici erişimli).

---

## v1.0.0.14 (2026-06-27) — Kargo Stabilizasyon

**Düzeltildi:**
- Mail Preview ekranının UI'yi dondurması (async deadlock) giderildi.
- Kargo edit akışı stabilize edildi.
- DataGrid seçili satır görünürlüğü iyileştirildi.

---

## v1.0.0.13 (2026-06-27) — Sprint 8: Finans UI Polishing

**Değişti:**
- DataGrid stilleri ve renk uyumu.
- Menü yapısı yeniden düzenlendi.
- Form UX iyileştirmeleri.
- Global stiller standardizasyonu.

---

## v1.0.0.12 (2026-06-27) — Sprint 7: Permission-Based Startup

**Eklendi:**
- Kullanıcı yetkisine göre açılış penceresi.
- Uygulama ikonu (`AppIcon.ico`).
- Nakit işlem kopyalama.

---

## v1.0.0.11 (2026-06-26) — Kargo Sprint 5: Dashboard + Rapor + PDF

**Eklendi:**
- Kargo dashboard.
- Kargo rapor ekranı.
- Kargo PDF export.

---

## v1.0.0.10 (2026-06-26) — Kargo Sprint 4: Operasyon Merkezi

**Eklendi:**
- `CargoOperationCenterWindow`: 5 operasyon kartı.
- Kargo listesi arama türü ComboBox.
- Kargo düzenleme ekranı firma kartı ve Ctrl+S.

---

## v1.0.0.9 (2026-06-25/26) — Kargo Sprint 3: Etiket + Bildirim

**Eklendi:**
- Kargo etiketi PDF (kurumsal tasarım, Dikkatine sistemi, QR placeholder).
- Mail bildirim hazırlama (`MailNotificationComposer`).
- WhatsApp bildirim hazırlama.
- `CargoNotificationPreviewWindow`.

---

## v1.0.0.8 (2026-06-25) — Kargo Sprint 2: Operasyonel Akış

**Eklendi:**
- Kargo numarası otomasyonu (G-YYYY-XXXX / C-YYYY-XXXX).
- Takip URL (tıklanabilir hyperlink).
- Bildirim durumu yönetimi.
- Durum geçiş kontrolü (`CargoStatusTransitions`).

---

## v1.0.0.7 (2026-06-24) — Kargo Sprint 1: Temel Modül

**Eklendi:**
- `CompanyDirectory`, `CargoCompany`, `CargoShipment` entity'leri.
- 7 yeni permission (8–14).
- 15 kargo handler'ı.
- Kargo Katip menüsü ve UI ekranları.

---

## v1.0.0.6 (2026-06-23/24) — Finans Revizyonları

**Değişti:**
- TransactionType: 5 tür → 2 tür (Giriş=1, Çıkış=2).
- Borç (yeşil) / Alacak (kırmızı) renk ayrımı.
- Açıklama zorunlu hale getirildi.
- Bakiye barı ana ekrana eklendi.
- Rapor detay satırları + filtreleme.

---

## v1.0.0.5 (2026-06-23) — Production Readiness Tamamlandı

**Eklendi:**
- Config management (appsettings + env var).
- Serilog loglama.
- Backup/restore scriptleri.
- Sistem sağlığı izleme ekranı.
- SMTP hata bildirimleri.

---

## v1.0.0.1 (2026-06-18) — Temel Altyapı

**Eklendi:**
- Domain / Application / Infrastructure / UI katmanları.
- `CreateCashTransaction`, `GetCashTransactions`.
- Login, auth, logout.
- Kullanıcı yönetimi, yetki yönetimi.
- Audit log.
- Dialog sistemi.
- Rapor ekranı (PDF + Excel).
- ClickOnce güncelleme sistemi.
- Exchange rate ekranı.
- Running balance kolonları.
