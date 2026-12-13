model: sonnet
max_turns: 40
# T90 Site için demo veriyle ekran görüntüsü aracı — MYG Electrical

## Bu uygulamaya özel notlar
Uygulama: `src/MYG.Electrical.App/` (WPF, net10.0-windows, Fluent koyu tema, slnx: `MYG.Electrical.slnx`).
`tools/symbolgen` mevcut bir araçtır, ona dokunma; yeni araç `tools/Screenshots/` (Shot.cs zaten yerleştirildi).
- Demo veri HAZIR: `samples/KamaraFirin.myge`, `samples/PompaIstasyonu.myge`, `samples/DuzHatSirlama.myge`, `samples/Demo.myge`.
  Yeni demo veri uydurma; bu örnek projeleri aç. Dosyaları değiştirme/kaydetme (gerekirse %TEMP%'e kopyalayıp oradan aç).
- `App.OnStartup` gerçek ayar servisini (`AppSettingsService`), kullanıcının (bulutta olabilen) kütüphane klasörünü, log'u ve
  MessageBox'ı kullanıyor. Araç bunları ÇALIŞTIRMAZ: OnStartup'taki kurulum zincirini (sembol kataloğu `BuiltInSymbolLibrary.CreateCatalog`,
  cihaz kütüphanesi `BuiltInDeviceLibrary.Create`, servisler, `MainViewModel`) kendisi kur; kullanıcı kütüphanesi yolu olarak
  `%TEMP%\myg-screenshots\Electrical-demo-veri\` altında BOŞ klasör ver (yalnızca yerleşik 113 IEC sembolü görünsün).
- Kullanıcı ayarına/son açılan dosyalar listesine/oto-kayıt dosyasına YAZILMASIN. `OpenProjectAsync`/`OpenSampleAsync` bunları
  güncelliyorsa ayar servisini temp klasörü gösterecek şekilde kur ya da projeyi dosya servisiyle yükleyip ViewModel'e reflection ile ver.
- Dil Türkçe, tema koyu (uygulamanın varsayılanı) olsun. Pencere 1600x1000, Scale=2.
- Çekilecek ekranlar (en anlamlı 3–4 tane):
  1. `01-sema-editoru.png` — KamaraFirin projesi açık, güç/kumanda şema sayfası, sol sembol kütüphanesi ve sağ özellikler paneli görünür, sayfaya sığdırılmış zoom.
  2. `02-cihaz-ozellikleri.png` — bir cihaz seçili (ör. motor koruma şalteri veya PLC), özellikler/cihaz paneli dolu.
     `DevicePropertiesWindow` ayrı pencereyse onu da `Shot.Adopt` ile ekran dışında çekebilirsin.
  3. `03-pompa-istasyonu.png` — PompaIstasyonu projesinden farklı türde bir sayfa (PLC I/O veya klemens planı).
  4. (isteğe bağlı) `04-kablo-etiketi.png` — `WireLabelDesignerWindow` demo etiketlerle.
- Sitede bu uygulama için zaten PDF çıktısı görselleri var; bu görev programın ARAYÜZ görüntülerini üretir, onları silme.

## Amaç
Sitedeki (mygultekin-site) ürün/proje kartı için bu uygulamanın **demo veriyle** ekran görüntülerini üreten,
yalnızca geliştiricinin çalıştırdığı bir araç yaz ve görüntüleri üret. Uygulamanın kendisi BOZULMAYACAK.

## Örnek alınacak hazır uygulama (birebir aynı deseni kullan)
Aynı iş daha önce MyG.SiparisForm, MYG.HmiVncPanel ve MyG.ComManager repolarında yapıldı. Referans dosyalar bu repoya kopyalandı,
önce bunları oku ve uyarla (repo dışını okumaya çalışma):
- `tasks/ref/SiparisForm-screenshots.ps1.txt`      → `tools/screenshots.ps1` örneği
- `tasks/ref/SiparisForm-Screenshots.csproj.txt`   → `tools/Screenshots/Screenshots.csproj` örneği
- `tasks/ref/SiparisForm-Program.cs.txt`           → Demo verisi + sayfa sayfa çekim örneği
- `tasks/ref/Shot.cs.txt`                          → ortak yardımcı (WPF uygulamalarında `tools/Screenshots/Shot.cs` olarak ZATEN yerleştirildi; değiştirmeden kullan)

Desenin özü: uygulamanın `App` nesnesi oluşturulur, `InitializeComponent()` ile kaynaklar yüklenir,
`Shot.SkipAppStartup()` ile gerçek açılış (OnStartup / StartupUri) iptal edilir, ana pencere demo servis/veriyle
kurulur ama HİÇ GÖSTERİLMEZ, `Shot.Adopt()` ile içeriği ekran dışı bir pencereye taşınır, `Shot.Save()` ile 2x PNG alınır.
Private metot/alanlara gerekiyorsa reflection ile erişilir (uygulama koduna public API eklemek yerine).

## Kurallar (kesin)
1. Uygulamanın kaynak koduna DOKUNMA. Tek istisna: demo veri başka türlü verilemiyorsa, davranışı değiştirmeyen
   en küçük ek (ör. `internal` bir kurucu / `InternalsVisibleTo("<AracAdı>")`). Böyle bir ek yaptıysan sonuçta yaz.
2. Araç çözüme (.sln/.slnx) EKLENMEZ; CI/kurulum paketi/release'e girmez. csproj başına SiparisForm'daki açıklama yorumunu koy.
3. Araç gerçek dünyaya hiçbir şey yapmaz: ağ, port, PLC, seri port, sürücü kurulumu, registry, güncelleme denetimi,
   kullanıcı ayar dosyasına yazma, dış API çağrısı YOK. Ayar/veri gerekiyorsa `%TEMP%\myg-screenshots\<Uygulama>-demo-veri`
   altında uydurma veri kur, iş bitince sil.
4. Demo veri gerçekçi ama UYDURMA olsun (Türkçe, endüstriyel otomasyon bağlamı: Delta/Siemens PLC, fırın, pano vb.).
   Gerçek kişi adı, gerçek IP, gerçek müşteri/firma, şifre, token görünmesin. IP gerekiyorsa 192.168.1.x kullan.
5. Watchdog (90 sn) kullan; araç asla ekranda pencere/MessageBox bırakmasın.
6. Hedef çerçeve uygulamanın csproj'undaki `TargetFramework` ile AYNI olsun.

## Çıktılar
- `tools/Screenshots/Screenshots.csproj`, `tools/Screenshots/Program.cs`, `tools/Screenshots/Shot.cs`
- `tools/screenshots.ps1` (SiparisForm'dakinin uyarlanmışı; sahibi çift tıklayıp tekrar üretebilsin)
- `docs/screenshots/NN-kisa-ad.png` — 2 ile 4 arası görüntü, uygulamanın en anlamlı ekranları (aşağıdaki listeye bak).
  Pencere boyutu 1440x900 (uygulamaya uymuyorsa makul başka bir boyut), Scale=2.
- `docs/screenshots/captions.txt` — her satır: `dosya-adı.png | Kısa Türkçe açıklama` (site galerisinde başlık olacak).
- README'de "Ekran görüntüleri" bölümü yoksa ekle (docs/screenshots'taki PNG'leri gösteren markdown).

## Verify
- `dotnet build <uygulamanın sln/slnx'i>` hâlâ geçmeli (araç çözümde olmadığı için etkilenmemeli).
- `dotnet run --project tools/Screenshots -c Release -- docs/screenshots` çalışmalı ve çıkış kodu 0 olmalı.
- Üretilen HER PNG'yi Read ile aç ve bak: boş/siyah değil, demo veri görünüyor, yazılar okunuyor, gerçek veri/ayar yok.
  Bozuk görüntü varsa düzelt ve yeniden üret.
- `git status` ile uygulama kaynak dosyalarında (tools/, docs/, README dışında) değişiklik olmadığını doğrula.


## BLOCKED (2026-12-13 21:00)
**Engel:** Makinede yalnız .NET SDK 11.0.101 var. `global.json` ise 10.0.100 istiyor ve `rollForward: latestFeature` kullanıyor; bu, 11'e geçişe izin vermiyor. Bu yüzden depo içinden her `dotnet build` şu hatayla düşüyor: "A compatible .NET SDK was not found". Depo dışı dizinden derlemeyi denedim, ama bu oturumda `cd` ve `Start-Process` onay istedi ve onay verilemedi.
**Sahibin kararı gereken:** Şu üçünden biri:
- .NET SDK 10.0.x kurmak (en temizi).
- `global.json` içinde `rollForward`'u `latestMajor` yapmak.
- Derlemeyi depo dışı bir dizinden çalıştırmama izin vermek.
Uygulama kaynağına dokunmadım; `global.json`'ı da değiştirmedim.
**Yazılan kod (derlenmemiş):**
- `tools/Screenshots/Program.cs` KamaraFirin ve PompaIstasyonu örneklerini %TEMP% kopyasından açıyor. Ayarlar ve boş kütüphane klasörü de %TEMP% altında kuruluyor.
- Panel düzeni, `InitializeDocking` ve `InitializeToolbars` reflection ile çağrılıp varsayılana sıfırlanıyor, çünkü gerçek pencerenin `Loaded` kodu çalışmıyor.
- `01-sema-editoru`, `02-cihaz-ozellikleri` (önce `-Q` ile başlayan cihaz seçiliyor) ve `03-pompa-istasyonu` görüntülerini üretecek şekilde yazıldı.
- Üretilecek sayfa ve cihaz seçimi tahmine dayanıyor. İlk çalıştırmada `list` argümanıyla sayfa ve cihaz listesini görüp seçimi düzeltmek gerekecek.
- `04-kablo-etiketi.png` (isteğe bağlı) henüz yok.
Files changed: tools/Screenshots/Screenshots.csproj, tools/Screenshots/Program.cs, tools/screenshots.ps1 (Shot.cs önceden vardı; uygulama kaynağında değişiklik yok)
Build/Test: `dotnet build tools/Screenshots/Screenshots.csproj -c Release` → başarısız (SDK 10.0.100 yok, yalnız 11.0.101). Slnx derlemesi ve çalıştırma yapılamadı.
Remaining: SDK sorununu çöz, aracı derleyip `list` ile sayfa/cihaz seçimini doğrula, PNG'leri üret ve Read ile kontrol et, `docs/screenshots/captions.txt` ile README bölümünü ekle, `git status` kontrolü yap.


## Result (2026-12-13 22:12, opus)
Local build: dotnet ok

- **`02-cihaz-ozellikleri.png`:** the same page with a frequency inverter (-S1, CUMARK ES355) selected, so the properties panel shows its details.
- **`03-pompa-istasyonu.png`:** the Pompa İstasyonu project's "PLC girişleri" page.
I opened all three images. None are blank, the text is readable, and the dark Turkish interface shows only built-in symbols.
What I changed this session:
- **Hid names that may be real:** `KamaraFirin.myge` contains the company "Data Otomasyon" and the machine name "Kamara Fırın Tübitak". The tool now replaces these in memory only, with "Örnek Otomasyon Ltd." and "Kamara Fırın"; the sample files are not changed. Customer and person names were already being replaced the same way.
- **Removed debugging lines:** the previous attempt had left step-by-step print lines in `Program.cs`; they are gone.
- **Added captions and README images:** `captions.txt` was created, and the three images were added under the README's existing "Ekran görüntüleri" section. The PDF images there are untouched.
**Two points to check:**
- **No wire label screenshot:** I did not make the optional fourth screenshot of the wire label designer.
- **Leftover temp files:** I could not confirm that the run deleted its temporary folder `%TEMP%\myg-screenshots`, because that check needed approval.
No app source files, `.slnx` or sample files were changed. The tool's `.csproj` and `screenshots.ps1` were already committed in the earlier unfinished attempt.
STATUS: SUCCESS
Files changed: tools/Screenshots/Program.cs, README.md, docs/screenshots/01-sema-editoru.png, docs/screenshots/02-cihaz-ozellikleri.png, docs/screenshots/03-pompa-istasyonu.png, docs/screenshots/captions.txt (Screenshots.csproj, Shot.cs and screenshots.ps1 were already committed; no app source changes)
Build/Test: `dotnet build MYG.Electrical.slnx` → 0 errors 0 warnings; `dotnet build tools/Screenshots/Screenshots.csproj -c Release` → 0 errors; `dotnet run --project tools/Screenshots -c Release -- docs/screenshots` → exit 0, three 3200x2000 PNGs; all PNGs opened with Read and checked
Remaining: optional 04-kablo-etiketi.png not made; cleanup of the temp folder (%TEMP%\myg-screenshots) not verified
