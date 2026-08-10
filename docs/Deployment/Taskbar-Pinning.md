# Görev Çubuğu Sabitleme (Taskbar Pin) — ClickOnce

## Belirti

Kullanıcı **Yardım → Güncellemeleri Denetle** ile yeni sürümü indirdiğinde, uygulama
"yeni bir uygulama" gibi davranıyor: görev çubuğuna sabitlenen (pinlenen) eski simge
kırılıyor, kullanıcı eskiyi kaldırıp yeniyi tekrar sabitlemek zorunda kalıyor.

## Kök neden

Üç ayrı mekanizma bu belirtiyi üretir.

### 1) Versiyonlu exe yolu (asıl sebep)

ClickOnce uygulaması **her sürümde farklı bir klasörden** çalışır:

```
%LocalAppData%\Apps\2.0\<rastgele>\<rastgele>\...UI..<sürüm>\...UI.exe
```

Bu yol her güncellemede değişir. Kullanıcı **çalışan uygulamayı** görev çubuğuna
sabitlerse, pin bu değişken yola bağlanır; güncelleme sonrası yol kaybolunca pin ölür ve
yeni sürüm ayrı bir simge olarak açılır.

**AppUserModelID tek başına bunu çözmez.** AUMID yalnızca pencereleri *gruplar*;
Windows'un "bu uygulamayı neyle başlatayım" sorusunu pencerenin property store'undaki
`System.AppUserModel.RelaunchCommand` yanıtlar. O yoksa Windows çalışan exe'nin yolunu
yazar. Sprint 22'de AUMID eklendi ama pin kırılmaya devam etti; eksik parça buydu.

### 1b) Kısayol ikonu da versiyonlu exe'yi gösteriyordu

`Create-PinnableShortcut.ps1` ikonu **kurulu sürümün exe'sinden** alıyordu. Gerçek makinede
ölçüldü:

```
IconLocation        : ...\app_7ec061a7563a0fdd_0001.0000_a5bf1943d50a7e29\...UI.exe,0
Ikon dosyasi var mi : False        # klasör güncellemede silinmiş
```

Yani kısayol, pin hiç kırılmasa bile ikonunu kaybediyordu.

### 2) Kimlik çatallanması (imzasız yayın)

ClickOnce kimliği `PublicKeyToken` içerir:

- **İmzalı** paket → sertifikanın token'ı (ör. `7ec061a7563a0fdd`)
- **İmzasız** paket → `0000000000000000`

Bu ikisi **farklı uygulamadır**. Bir sürüm imzalı, diğeri imzasız yayınlanırsa (ya da
farklı `ProviderURL` ile), kullanıcıda mevcut kurulum güncellenmez; **ayrı bir uygulama**
kurulur (Başlat Menüsü'nde `... - 1.appref-ms` kopyası belirir, pin kırılır).

## Çözüm

### A) Uygulama tarafı — kimlik + yeniden başlatma komutu + sabit ikon

Tek kaynak: `src/…UI/Common/TaskbarIdentity.cs`.

**A1. Süreç kimliği** — `App.OnStartup` içinde, ilk pencereden önce:

```csharp
TaskbarIdentity.SetProcessIdentity();   // AUMID: ErdemSoftTekstil.YonetimFinansalIslemTakip
```

**A2. Pencere damgası** — görev çubuğunda görünen her pencerede (`LoginWindow`, `ShellWindow`):

```csharp
TaskbarIdentity.Apply(this, updateService.IsClickOnceDeployment);
```

Bu, pencerenin property store'una şunları yazar:

| Özellik | Değer | Neden |
|---|---|---|
| `AppUserModel.ID` | sabit AUMID | pencereleri kimlikle gruplar |
| `AppUserModel.RelaunchCommand` | `.appref-ms` başlatıcısı | **pin'i sürümsüz yola bağlar** |
| `AppUserModel.RelaunchDisplayNameResource` | uygulama adı | pin'in adı |
| `AppUserModel.RelaunchIconResource` | `%LocalAppData%\YonetimApp\AppIcon.ico,0` | **sürümsüz ikon** |

RelaunchCommand, Windows'un `.appref-ms` için kayıtlı komutunun birebir aynısıdır
(`HKLM\SOFTWARE\Classes\Application.Reference\shell\open\command`):

```
"…\rundll32.exe" "…\dfshim.dll",ShOpenVerbShortcut <appref yolu>|
```

> **Biçim hassastır.** `.appref-ms` yolu **tırnaksız** olmalı ve komut **boru işaretiyle**
> bitmelidir. rundll32 giriş noktasından sonrasını ham dize olarak geçirir; yolu tırnağa
> almak dfshim'e tırnak karakterlerini de taşır ve başlatma **sessizce** başarısız olur
> (ölçümde süreç hiç doğmadı). Üç varyant denendi, çalışan yalnızca bu biçimdi.

**A3. Sabit ikon** — uygulama açılışta gömülü `AppIcon.ico`'yu
`%LocalAppData%\YonetimApp\AppIcon.ico` yoluna yazar (içerik aynıysa dokunmaz).
Kısayol ve pin bu kopyayı gösterir; sürümlü exe'yi **asla**.

> AUMID değeri değişirse pin bağı kopar. Bu değeri **asla değiştirmeyin**; değiştirmek
> zorunda kalırsanız `Create-PinnableShortcut.ps1` içindeki `$AppUserModelId` ile birlikte
> değiştirin. `TaskbarIdentityTests` ikisinin ayrışmasını engeller.

**ClickOnce dışında yazılmaz:** Visual Studio'dan çalıştırıldığında `.appref-ms` yoktur;
RelaunchCommand yazmak açılmayan bir pin üretirdi. Bu yüzden damga kurulum durumunu
koşul olarak alır.

### B) Yayın tarafı — Production her zaman imzalı

`Publish-ClickOnce.ps1`, `-Environment Production` ile `-Sign $false` kombinasyonunu artık
**reddeder**. `Publish-Production.ps1` zaten `-Sign $true` verir. Böylece üretim kimliği
(sertifika + ProviderURL) her sürümde aynı kalır → çatallanma olmaz.

**Kural:** Production paketleri daima aynı sertifika ile ve aynı `ProviderURL`
(`\\10.0.0.169\YonetimPublish\...`) ile yayınlanır. Localhost/imzasız test paketleri
kullanıcı makinelerine **asla** kurulmaz.

### C) Kullanıcı tarafı — çalışan uygulamayı sabitlemek yeterli

A maddesi sayesinde kullanıcının özel bir şey öğrenmesi gerekmez: **çalışan uygulamayı**
görev çubuğuna sabitlemek yeterlidir. Windows pin'i, pencerenin bildirdiği
RelaunchCommand üzerinden `.appref-ms` başlatıcısına bağlar; sürümlü exe yoluna değil.

`tools/Installer/Create-PinnableShortcut.ps1` yedek yoldur — masaüstünde `.appref-ms`
hedefli, sabit ikonlu bir kısayol üretir:

```powershell
# Kurulumdan ve uygulama en az bir kez açıldıktan SONRA, kullanıcı oturumunda:
powershell -ExecutionPolicy Bypass -File .\Create-PinnableShortcut.ps1
```

> Script, ikonu artık **sabit yoldan** (`%LocalAppData%\YonetimApp\AppIcon.ico`) alır.
> Uygulama hiç açılmadıysa bu dosya henüz yoktur; script uyarır ve kısayolu ikonsuz
> oluşturur. Uygulamayı bir kez açıp script'i tekrar çalıştırmak yeterlidir.

## MEVCUT KIRIK PIN'LER — tek seferlik adım

Windows, daha önce oluşmuş kırık pin'leri geriye dönük onarmaz. Bu düzeltmeyi içeren sürüm
kurulduktan sonra her kullanıcı **bir kez** eski pin'i kaldırıp yeniden sabitler. Sonraki
güncellemelerde bu adım tekrarlanmaz.

## Doğrulama

### Otomatik (`TaskbarIdentityTests`)

- Damga pencereye yazılıp **geri okunur** — property store COM çağrısının ve PROPVARIANT
  yerleşiminin gerçekten çalıştığı ölçülür (yanlış marshalling hata fırlatmaz, sessizce
  yazmaz).
- ClickOnce kurulu makinede: RelaunchCommand `.appref-ms` gösteriyor, ikon sabit yolda,
  ikisinde de `\Apps\2.0` geçmiyor.
- ClickOnce dışında RelaunchCommand **yazılmıyor**.
- Kısayol script'i sürümlü exe'den ikon türetmiyor (eski hatanın regresyonu).
- AUMID ile script'teki `$AppUserModelId` ayrışamıyor; `.appref-ms` yolu yayın script'inin
  `$AppName` + `-Publisher` değerleriyle eşleşiyor.

### Manuel (gerçek istemcide — bu adım hâlâ zorunlu)

1. İstemciye üretim (imzalı) sürümü kur, uygulamayı bir kez aç.
2. Varsa **eski pin'i kaldır**. Çalışan uygulamayı görev çubuğuna sabitle.
3. Uygulamayı kapat, pin'den aç → açılmalı.
4. Sürümü artırıp yeniden yayınla; istemcide güncelle.
5. **Beklenen:** pin aynı yerde, ikon doğru; güncel sürüm bu pin üzerinden açılıyor,
   ikinci bir simge oluşmuyor.

> Damga mekanizması otomatik testle ölçüldü. Görev çubuğunun bu damgayı pin'e nasıl
> yansıttığı yalnızca gerçek kurulum + gerçek güncelleme ile teyit edilir.
