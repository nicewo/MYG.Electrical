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
