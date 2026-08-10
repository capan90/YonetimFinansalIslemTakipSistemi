# Teknik / UX Backlog

Bilinçli olarak ertelenmiş işler. Her madde **neden ertelendiğini** taşır — "unutuldu"
ile "karar verildi" ayrımı burada yapılır.

Kaynak: UX/UI analiz raporu (4 Ağustos 2026) + Faz D–G sprint bulguları.

---

## Kararı verilmiş, uygulaması bekleyen

### Sağ panel — hibrit model
420 px sabit panel, yalnızca ≤6 alanlı formlar. Firma Rehberi (11 alan) ve Kargo Kayıt
(17 alan) modal kalır.
**Durum:** karar kabul edildi, uygulama sonraki faza bırakıldı.
**Bkz.** `docs/05-ADR/ADR-007-SagPanel.md`

### Geri alma / Restore mimarisi
Silme sonrası "Geri Al" göründüğünden karmaşık. `CargoShipment` için mevcut kural:
son numara silinirse sayaç geri alınır, `ShipmentNumber` NULL yapılır ve **sonraki yeni
kayıt aynı numarayı alabilir**. Bu durumda eski kaydı aynı numarayla geri yüklemek
artık mümkün değildir. Undo, `IsDeleted = false` yapmak değildir.

Ayrı ayrı değerlendirilecek varlıklar (restore kuralları aynı olmak zorunda değil):
`CashTransaction`, `CargoShipment`, `CompanyDirectory`, `CargoCompany`,
`WhatsAppContact`, `MailContact`, `User`.

**Durum:** Faz G kapsamı dışında bırakıldı (kullanıcı kararı, 2026-08-08).
**İlgili bulgu:** B-15, Ö-33

---

## UX raporu — açık bulgular

### B-09 — Listelerde sayfalama yok
Ölçüldü: liste sorgularında **hiç limit yok**; yalnızca kargo dashboard'ında
`Take(5)` / `Take(10)` var. WPF DataGrid satır sanallaştırmayı varsayılan olarak
yapıyor, yani asıl eksik **sunucu tarafı sayfalama**.

Erteleme nedeni: Application sorgularına ve repository'lere dokunuyor; üstelik nakit
işlemlerde kümülatif bakiye hesabı tüm satır kümesine bağlı — sayfalama o hesabı da
etkiler. Kendi sprintini hak ediyor.

### B-08 — Borç yeşil / Alacak kırmızı
Rapor bunu "muhasebe ve renk körlüğü açısından riskli" sayıyor. Ancak bu renkler
Aşama 9'da **bilinçli olarak** seçildi ve tüm yüzeylere tutarlı biçimde uygulandı
(UI, Analiz, Rapor, önizleme, PDF).

**Durum:** değiştirilmeyecek (kullanıcı kararı, 2026-08-08). Mevcut mapping Faz G
raporunda belgelendi.

### Excel çıktısında Borç/Alacak rengi yok
PDF'te Borç yeşil / Alacak kırmızı; Excel'de renk yok (`ClosedXML` yalnızca başlık
gri/açık gri kullanıyor). Aynı raporun iki çıktısı farklı okunuyor.

**Durum:** Faz G kapsamı dışı (kullanıcı kararı, 2026-08-08). Davranış değiştirilmedi.

### B-10 — Filtre deneyimi
Hazır tarih aralığı yok, kaydedilmiş görünüm yok.
**İlgili öneri:** Ö-23

### B-14, B-16, B-17, B-18
Bilgi mimarisi/menü etiketi çelişkisi, sabit pencere ölçüleri, hareket/geçiş yokluğu,
marka kimliğinin yalnızca giriş ekranında olması. Düşük öncelik.

---

## Faz G taramasından çıkanlar (G10)

Liste ekranları dokuz boyutta tarandı (çift tık, satır seçimi, ipucu, boş durum,
yükleniyor, yenileme, filtre temizleme, klavye erişimi, kolon hizası). Düzeltilenler
Faz G'de yapıldı; aşağıdakiler **yeni davranış** gerektirdiği için kapsam dışı bırakıldı.

### Tekdüze "yükleniyor" göstergesi
`IsLoading` 10 ViewModel'in yalnızca 3'ünde var (Kur, Sistem Logları, Analiz/Rapor).
Tekdüze bir gösterge için kalan 7 ViewModel'e durum özelliği eklenmeli — bu, "düşük
riskli tutarsızlık düzeltme" ölçüsünü aşıyor.
**Not:** işlem sırasında ekran donmuyor; yalnızca görsel geri bildirim eksik.

### "Filtreyi temizle" düğmesi
Denetim Günlüğü, Sistem Logları ve Döviz Kurları'nda var; Nakit İşlemler, Kargo
listeleri ve rehber ekranlarında yok. Eklemek her ekrana yeni bir komut demek —
yeni özellik sayıldığı için yapılmadı.

### Çift tıkla açma
Çoğu listede çift tık düzenleme formunu açıyor. Denetim Günlüğü ve Döviz Kurları'nda
yok. Denetim kayıtları zaten satır içinde tam görünüyor; Döviz Kurları için bir detay/
düzenleme hedefi belirlenmeli — davranış kararı gerektiriyor.

## Faz artıkları

### Dark mode
Kod kalıntısı duruyor (`IThemeService`, `ThemeService`, `AppearanceSettingsWindow`,
tema sözlükleri). Tema token altyapısı çalışıyor ve testlerle korunuyor.
**Durum:** kullanıcı kararıyla rafta.

### CI yok
873 test yalnızca elle koşuyor. Her commit'te otomatik koşum yok.

### ClickOnce pin doğrulaması
Sprint 22'de eklenen sabit AUMID + pin çözümü gerçek istemcide (güncelleme sonrası
pin korunuyor mu) henüz manuel doğrulanmadı.

### Dahili_No sayfası
REHBER 1.ods'teki dahili santral listesi (dahili no + ad soyad + departman + gömülü
telsiz numarası tablosu) sisteme eklenecek. Sistemde karşılığı yok; yeni ekran/entity
ya da bilgi bankası sayfası gerektirir — tasarım kararı bekliyor.
**İstek tarihi:** 2026-07-24
