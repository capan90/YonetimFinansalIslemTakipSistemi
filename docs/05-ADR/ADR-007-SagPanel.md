# ADR-007 — Düzenleme Formları İçin Hibrit Sağ Panel

**Tarih:** 2026-08-08
**Durum:** Kabul edildi — uygulama Faz G'de DEĞİL, sonraki fazda

## Bağlam

Faz D–F'de uygulama 24 ayrı pencereden tek kabuğa taşındı: ekranlar artık sekme,
navigasyon tek rayda, eski pencere yolu tamamen kaldırıldı.

Geriye **düzenleme formları** kaldı. Hepsi hâlâ modal pencere olarak açılıyor. UX
analizi (4 Ağustos 2026 raporu, Dalga 1) bunların "detay paneline dönüştürülmesini"
öneriyor. Kazanç net: kullanıcı kaydederken arkadaki listeyi görmeye devam eder,
"kaydet → kapat → tekrar aç" döngüsü kırılır.

Karar, formların **ölçüleriyle** sınırlı. Kaynak koddan ölçülen gerçek:

| Form | Genişlik | Girdi alanı |
|---|---|---|
| `UserFormWindow` | 380 px | 4 |
| `CargoCompanyEditWindow` | 400 px | 6 |
| `CashTransactionFormWindow` | 420 px | 5 |
| `CompanyDirectoryEditWindow` | 420 px | 11 |
| `WhatsAppContactEditWindow` | 440 px | 5 |
| `MailContactEditWindow` | 440 px | 6 |
| **`CargoShipmentEditWindow`** | **540 px** | **17** (2 GroupBox) |

Altısı `SizeToContent="Height"` + `ResizeMode="NoResize"`.

## Değerlendirilen alternatifler

### A) 420 px sabit panel — tüm formlar
Tek ölçü, öngörülebilir düzen. Ama Kargo Kayıt formu (540 px / 17 alan) sığmaz;
panele sokmak yeniden tasarım demektir. 1366×768'de ray (232) + panel (420) = 652 px
gider, içeriğe 714 px kalır.

### B) 480–560 px responsive panel — tüm formlar
Bütün formlar sığar. Bedeli: 1366×768'de ray + panel = **792 px**; içeriğe 574 px
kalır. Panelin varlık sebebi "arkadaki listeyi görmek"ti — bu genişlikte liste
okunamaz hâle gelir, amaç kendini yer.

### C) Ekran türüne göre değişken genişlik
Her form kendi ölçüsünde açılır. Panel genişliği forma göre zıplar; kullanıcı düzeni
öngöremez. İki mimari yerine üç mimari doğar (modal + dar panel + geniş panel).

### D) Modalı koru
Sıfır risk. Kaydedilmemiş değişiklik uyarısı, `Owner` zinciri, odak tuzağı, Esc/Enter
davranışı zaten çalışıyor ve erişilebilirlik bedavaya geliyor. Ama analiz raporundaki
kazanç hiç alınmaz.

## Karar

**Hibrit: 420 px sabit sağ panel, YALNIZCA ≤6 alanlı basit formlar için.**

Panele taşınacaklar:
- Nakit İşlem Formu
- Kargo Firması Düzenleme
- Kullanıcı Formu
- WhatsApp Kişi Düzenleme
- Mail Kişi Düzenleme

**Modal kalacaklar:**
- Firma Rehberi Düzenleme (11 alan)
- Kargo Kayıt Düzenleme (17 alan, 540 px, 2 GroupBox)

Gerekçe: kazancın tamamı "kaydederken listeyi görebilmek". Bu da en sık kullanılan
basit formlarda geçerli. 17 alanlı kargo formunu 420 px'e sıkıştırmak yeniden tasarım
gerektirir ve bu kararın kapsamı dışındadır.

## Sonuçlar

**Olumlu**
- Sık kullanılan beş formda liste görünür kalır.
- Tek panel genişliği → öngörülebilir düzen, tek yerleşim kodu.
- 1366×768'de içerik alanı kabul edilebilir kalır.

**Olumsuz / kabul edilen bedel**
- **Hibrit model tutarsızlık gibi görünebilir:** bazı formlar panelde, bazıları modal.
  Ayrım kuralı "alan sayısı" — kullanıcıya görünür bir kural değil. Kabul edildi;
  alternatifin bedeli (B'de listenin okunamaz hâle gelmesi) daha ağır.
- Kaydedilmemiş değişiklik yönetimi paneli de kapsamalı: sekme değiştirme ve sekme
  kapatma panelle çakışır. `IShellScreen.RequestClose` sözleşmesi panel için de
  kurulmalı — modalın bedavaya verdiği güvence elle kurulacak.
- Odak tuzağı ve Esc davranışı panelde elle kurulmalı (erişilebilirlik).
- Panelin açtığı alt diyaloglar (kişi seçici, önizleme) modal kalır; panel + modal
  iç içe geçtiğinde `Owner` zinciri ve odak sırası gözden geçirilmeli.

## Uygulama notu

Bu karar **Faz G'de uygulanmadı** — kullanıcı kararı: Faz G yalnızca liste ergonomisi
sprintidir. Sağ panel ayrı bir fazda ele alınacak.

## Karar sahibi

Kullanıcı, 2026-08-08: *"F6'daki hibrit model prensip olarak kabul… Ancak bunu Faz G'ye
dahil ETME. Kararı dokümante edebilirsin fakat kodlama yapma."*
