# MYG Electrical Kullanım Kılavuzu

Bu kılavuz programın **şu anki sürümünde çalışan** özelliklerini anlatır. Planlanan özellikler için
[Yol haritası](Roadmap.md).

## 1. Kurulum ve güncelleme

1. [Son sürüm](https://github.com/nicewo/MYG.Electrical/releases/latest) sayfasından
   `MYG.Electrical-win-Setup.exe` dosyasını indirip çalıştırın. Yönetici izni gerekmez; program
   `%LocalAppData%\MYG.Electrical` altına kurulur, Başlat menüsüne ve masaüstüne kısayol eklenir.
2. Program imzasız olduğu için Windows SmartScreen uyarı verebilir: **Ek bilgi → Yine de çalıştır**.
3. Program her açılışta internet varsa yeni sürümü denetler, arka planda indirir ve
   **şimdi yeniden başlatılsın mı?** diye sorar. *Hayır* derseniz program kapanınca kurulur.
   Elle denetleme: **Yardım → Güncellemeleri denetle**. Kullanılan sürüm sağ alttaki durum çubuğunda yazar.

## 2. Ekran düzeni

| Bölüm | İçerik |
|---|---|
| Üst menü | Dosya, Düzen, Görünüm, Ekle, Çizim, Sayfa, Araçlar, Yardım |
| Araç çubukları | Gruplu küçük simgeler: **Dosya**, **Düzen**, **Çizim** (seç, çizgi, dikdörtgen, metin, resim, bilgi alanı ▾), **Bağlantı** (sembol, dirsek, T, çapraz, potansiyel ▾, sayfa bağlantısı), **Cihaz tasarımı** (kutu, güç/motor/DI/DO/AI/AO/PLC pinleri, cihaz oluştur), **Sayfa**, **Proje** (DRC, numaralandırma, raporlar), **Görünüm**. Varsayılan: iki satır, hepsi açık (yeni proje / yeni sayfa menüde). Grubu sol kenarındaki noktalı tutamaktan sürükleyerek sırasını ya da satırını değiştirin; alanın dışına çekerseniz ayrı küçük pencere olur, köşesindeki çarpıyla kapanır. Kapanan grubu **Görünüm → Araç çubukları**'ndan (veya araç alanında sağ tık) yeniden açınca varsayılan yerine döner. Düzen kapanışta kaydedilir. |
| Sol panel | Proje ağacı, sayfalar, IEC sembol kütüphanesi (aranabilir) |
| Orta | Çizim alanı: beyaz sayfa, grid, antet |
| Sağ panel | Seçili nesnenin özellikleri; seçim yoksa sayfa ve proje (kapak/antet) bilgileri |
| Durum çubuğu | İmleç koordinatı (mm), zoom, grid/snap, kablo sayısı, aktif sayfa, sürüm |

## 3. Proje ve sayfalar

- **Yeni proje** (Ctrl+N) bir kapak ve bir şema sayfasıyla başlar.
- **Sayfa ekleme:** Sayfa menüsü veya sol paneldeki `+`. Kapak sayfası başa eklenir.
- **Sıra, silme:** Sol paneldeki ▲ ▼ ✕ düğmeleri. Sayfa silme dahil bütün sayfa işlemleri Ctrl+Z ile geri alınır.
- **Sayfa ayarları:** Çizim alanında boş bir yere tıklayın (seçim olmasın); sağ panelde sayfa adı, türü
  (kapak/şema), formatı (A4–A1) ve yönelimi (yatay/dikey) değiştirilir.
- **Proje bilgileri ve antet:** Aynı panelde proje adı, firma, makine adı, proje no, müşteri, hazırlayan,
  kontrol eden, tarih, revizyon ve logo. Bu bilgiler her sayfanın antedine ve kapaktaki bilgi alanlarına yazılır.

### 3a. Kapak tasarımı ve şablonlar

Kapak sayfası serbestçe tasarlanır; içindeki her şey seçilebilir, taşınabilir ve silinebilir.

- **Bilgi alanı:** değeri proje bilgisinden gelen metin (firma, başlık, proje adı, makine, proje no, müşteri,
  hazırlayan, kontrol eden, tarih, revizyon, sayfa sayısı) ya da logo. Proje bilgisi değişince kapak kendiliğinden
  güncellenir. Eklemek: **Ekle → Bilgi alanı** (şema sayfalarına da konabilir).
- **Göster / gizle:** kapak sayfasında boş bir yere tıklayın; sağ paneldeki **Kapak tasarımı** listesinde her
  alanın kutusu var. Gizlenen alan yerini korur, çıktıda görünmez, editörde soluk görünür. Kapakta olmayan bir
  alanı işaretlerseniz sol üste eklenir.
- **Taşı / boyutlandır:** sürükleyin; seçili metin, bilgi alanı, resim veya dikdörtgenin sağ alt köşesindeki
  turuncu tutamaçla boyutlandırın (resimde en/boy oranı korunur). Sağ panelde yazı boyu, hizalama (sol/orta/sağ),
  kalın, etiket ("Müşteri: …") ayarları.
- **Sabit metin, çizgi, çerçeve, resim:** normal çizim araçlarıyla (Metin, Çizgi, Dikdörtgen, Resim).
- **Şablon:** **Sayfa → Kapak şablonları…** penceresinde etkin kapağı ad vererek kaydedin. "Yeni projelerde
  varsayılan olsun" işaretliyse yeni projeler ve yeni kapak sayfaları bu tasarımla başlar; alanlar yeni projenin
  bilgileriyle dolar. Aynı pencereden bir şablonu açık projenin kapağına uygulayabilir (Ctrl+Z ile geri alınır),
  varsayılanı değiştirebilir (★), silebilirsiniz. **Standart** yerleşik şablondur, silinmez.
- Şablonlar kütüphane klasöründe `Templates\Cover\*.mygk` dosyalarıdır (içindeki resimlerle birlikte; varsayılan
  `%AppData%\MYG.Electrical`, bkz. **5e. Kütüphane klasörü**). Pencerede **Klasörü aç**.

- **Örnek projeler:** Yardım → Örnek projeler → *Pompa istasyonu* veya *Kamara fırını* (17 sayfa, EPLAN'dan
  yeniden çizim). Örnek, kaydedilmemiş yeni proje olarak açılır.

### 3b. Yapay zekâ ile proje (makine tarifi)

**Dosya → Yapay zekâ ile proje oluştur** (veya Yardım → Yapay zekâya makineyi tarif et):

1. **Komutu kopyala**: hazır komut, sistemin nasıl çalıştığını ve JSON biçimini anlatır. ChatGPT, Claude, Gemini
   gibi herhangi bir yapay zekâya yapıştırın.
2. Yapay zekâ makineyi sorar (motorlar, inverter/direkt, ısıtıcı grupları, butonlar, sensörler, lambalar, valfler,
   PLC modeli, HMI, markalar). Cevaplayın; sonunda `myg-makine/1` biçiminde JSON verir.
3. Cevabı olduğu gibi ikinci sekmeye yapıştırın (**Panodan yapıştır**), **Projeyi oluştur**. Açıklama metni ve
   ```json işaretleri atlanır. JSON dosyası da açılabilir; **Örneği yükle** biçimi gösterir.

Program şunları kendisi çizer: kapak, giriş güç (ana şalter, faz kontrol, kumanda sigortası, 24 VDC güç kaynağı),
ısıtıcı grupları (motor koruma, SSR/kontaktör, dağıtım, ısıtıcılar), inverterli motorlar (sayfada 3; arıza ve çalış
uçları sayfa bağlantısıyla PLC'ye), direkt motorlar (sayfada 5), PLC CPU ve G/Ç modülleri (kara kutu; sayfada 8 giriş
üstte, 8 çıkış altta, kanal işlevleri kutunun içinde, boş kanallar YEDEK), HMI. PLC adresleri sırayla atanır
(Delta AS word: X0.0…, modüller yeni word'le X1.0…; sekizli X0…X7, X10; Siemens I0.0…). Kablolar sinyal adıyla
numaralanır, PLC giriş kabloları BEYAZ, çıkış YEŞİL, motor damarları KAHVE / SİYAH / GRİ / S-Y.

Değişiklik için yapay zekâya söyleyin ("3. motoru 1,5 kW yap"), yeni JSON'u yapıştırıp tekrar oluşturun; ya da
oluşan projeyi elle düzenleyin. JSON alanlarının tamamı komutun içinde yazılıdır; örnek: `samples/MakineTarifiOrnek.json`.

**DC motor, çoklu güç kaynağı, kontrol kartı** (örnek: `samples/GarajKapisiOrnek.json`, garaj kapısı):

- `besleme.gerilim: "1x230VAC"` → ana sigorta 1P+N, L / N / PE baraları (3 faz çizilmez).
- `besleme.gucKaynaklari`: birden fazla güç kaynağı (24VDC, 12VDC...). `seriBaglanti: "PSU1"` verilen kaynağın − ucu
  PSU1'in + ucuna bağlanır; üst uç toplam gerilimde tek potansiyel olur (24V + 12V → `+36VDC`). Eski tek
  `gucKaynagiAkim` alanı aynen çalışır.
- `motorlar[].yolVerme: "dcRole"` (+ `gerilim`, `besleme`, `limitler`, `limitGuvenlikRolesi`, `kilitleme`, `pinler`):
  röleyle çift yönlü DC motor. Program çizer: **DC MOTORLAR** (motor sigortası, AÇ/KAPAT rölelerinin C/O kontakları
  H-köprü, iki röle bırakıkken motorun iki ucu 0V'ta; klemens -X2, saha motoru), **RÖLE BOBİNLERİ** (çıkış → limit
  güvenlik rölesi NC → karşı rölenin 21-22 NC kilitleme kontağı → bobin → 0V), **SAHA SİNYALLERİ** (+24V → -X3 →
  limit switch → -X3 → giriş ve güvenlik rölesi bobini).
- `plc.tip: "kart"`: PLC yerine özel kontrol kartı (ESP32): modül eklenmez, **KONTROL KARTI** sayfasında kara kutu.
  Sinyallerde `pin: "GPIO13"` verilirse adres yerine pin adı kutuda ve kablo numarasında görünür. `tip: "yedek"`
  kanalı ayırır, cihaz çizmez.
- `cikislar[].tip: "lambaRolesi"`: bobin kart çıkışında, **AYDINLATMA** sayfasında 230VAC sigorta + röle NO kontağı +
  klemens -X4 + armatür.

## 4. Çizim

- **Grid ve snap:** 5 mm grid; Görünüm menüsünden veya araç çubuğundan açılıp kapatılır.
- **Çizgi / dikdörtgen:** Aracı seçin, başlangıç ve bitiş noktasına tıklayın.
- **Metin:** T ile tıklayın; içeriği ve yüksekliği sağ panelden düzenleyin.
- **Seçme ve taşıma:** Tıklayın veya alan seçin; sürükleyin ya da ok tuşlarını kullanın.
- **Alan seçimi (AutoCAD/EPLAN gibi):** soldan sağa sürüklerseniz yalnızca tamamen alanın içinde kalanlar seçilir
  (turuncu çerçeve); sağdan sola sürüklerseniz alana değen her şey seçilir (yeşil kesikli çerçeve). Ctrl ile
  seçime eklenir.
- **Yazıyı yerinde düzenleme:** bir yazıya çift tıklayın; tam yerinde, aynı boyda bir kutu açılır. **Enter** kaydeder,
  **Esc** vazgeçer, dışarı tıklamak kaydeder; Ctrl+Z ile geri alınır. Pin açıklaması ve metinlerde **Shift+Enter**
  yeni satır açar (ANA PANO / ACİL STOP). Çalıştığı yazılar: tasarım pininin adı ve açıklaması (açıklaması boş pine
  çift tıklamak açıklamayı açar), cihaz etiketi ve işlev metni, klemens numarası, kablo numarası (elle yazılan numara
  kilitlenir), potansiyel ve sayfa bağlantısı adı, metin nesneleri, kapaktaki bilgi alanları (değer proje bilgisine
  yazılır). Cihaz etiketi kontak/PLC kanalı gibi başka parçalarda da kullanılıyorsa bütün cihaz mı yoksa yalnız bu
  parça mı yeniden adlandırılsın diye sorulur. Sembol gövdesine çift tık eskisi gibi cihaz özelliklerini açar.
- **Çoklu seçimi taşıma:** birden fazla nesne seçiliyken seçimin herhangi bir yerinden (sembol, etiket, pin numarası,
  pin yazısı) tutup sürükleyince hepsi birlikte taşınır. Bu sırada etiket ve yazılar tek başına taşınmaz; tek başına
  taşımak için önce yalnız o nesneyi seçin.
- **Hizala araç çubuğu** (ve Düzen → Hizala / Sıra): seçimi sola, yatay ortaya, sağa, üste, dikey ortaya, alta
  hizalar; 3+ nesnede yatay/dikey aralıkları eşitler (en dıştakiler yerinde kalır); dikdörtgen ve resimlerde aynı
  genişlik/yükseklik/boyut (seçimdeki en büyüğü); en öne/en arkaya, bir öne/bir arkaya. **Izgaraya yakala açıksa**
  her nesne tam ızgara adımı kadar kayar, ortalamada cihazların bağlantı noktaları aynı hizaya gelir (kablolar düz
  çıkar); **kapalıysa** kenarlar tam değerle hizalanır. Her işlem tek Geri Al adımıdır.
- **Çoklu seçimde ortak özellikler:** birden fazla nesne seçiliyken sağ panel, hepsinde bulunan düzenlenebilir
  özellikleri gösterir (yazı boyu, kalın, yön, hizalama, etiket konumu, pin numaraları, üretici/model…). Değerler
  aynıysa değer, farklıysa `*` yazar (onay kutusunda belirsiz ■). Yeni değer yazınca seçili nesnelerin hepsine
  uygulanır ve tek Geri Al adımıdır. Tanım (-K1), klemens no, pin/potansiyel adı gibi her nesneye özel alanlar
  listelenmez.
- **Döndürme:** R (90° adımlar). Sağ tık menüsünde de vardır.
- **Kopyala / yapıştır:** Yapıştırılan cihazlar yeni tanım numarası alır (-K1 → -K2).

## 4a. Paneller

Proje gezgini (sayfalar), Kütüphane, Özellikler, DRC, Mesajlar, Çapraz referanslar ve Proje bilgisi
Visual Studio'daki gibi **yerleştirilebilir panellerdir**:

- Başlıktaki **×** paneli gizler; **Görünüm → Paneller** menüsünden tekrar açılır.
- Başlıktan **sürükleyin**: ekranda çıkan hedeflere bırakarak sola/sağa/alta yerleştirin, başka panelle aynı
  sekme grubuna koyun veya boşa bırakıp **ayrı pencere** yapın (ikinci monitöre taşınabilir).
- Başlıktaki **raptiye** paneli kenara gizler (üstüne gelince açılır).
- Panel başlığına sağ tıklayınca çıkan menü: **Kayan** (serbest pencere), **Ayrı pencere**, **Yerleştir**,
  **Sekmeli belge olarak yerleştir**, **Otomatik gizle**, **Gizle**.
- Düzen kapanışta kaydedilir ve sonraki açılışta aynen gelir. **Görünüm → Paneller → Varsayılan düzene dön**
  ilk haline getirir.

Proje gezgini, projeyi ve sayfaları tek ağaçta gösterir; üstteki + ▲ ▼ ✕ düğmeleri sayfa ekler, taşır, siler.
Sayfaya tıklayınca açılır.

## 5. Semboller ve cihazlar

Sol alttaki **Kütüphane** iki sekmelidir:

- **Semboller:** 113 IEC 60617 sembolü (genel grafik). Kategori ağacından veya aramadan bulun.
- **Cihazlar:** ürün bilgili şablonlar (ör. "Kontaktör 9 A, 24 VDC bobin, 1NO+1NC", "Frekans inverteri 22 kW").
  Yerleştirince proje cihazı bu bilgilerle (elektriksel veri, kontak kapasitesi) oluşur. Üretici süzgeci vardır.

Yerleştirme: öğeye **çift tıklayın** ve çizimde tıklayın (R ile döndürün, sağ tık/Esc ile bitirin) ya da öğeyi
çizim alanına **sürükleyip bırakın**. Alttaki önizlemede **★ Favori** ile favorilere ekleyin; son kullanılanlar
otomatik listelenir. Arama birden çok kelimeyi birlikte arar ("kontaktör 24").

Her cihaz IEC 81346 etiketi alır (`-K1`, `-F1`, `-M1`…). Şablon proje özelliklerinde **Etiket şablonu**
alanındadır (`-{prefix}{n}`, sayfa numaralı: `={page}-{prefix}{n}`). **Proje → Cihazları yeniden
numaralandır** bütün etiketleri sayfa ve kolon sırasıyla yeniden verir.

**Çok parçalı cihaz:** bir kontağın etiketini bobininkiyle aynı yapın (sağ panel → Tanım). Kontak o cihazın
parçası olur, sıradaki numarayı alır (13-14, 23-24...). Bobinin etiketinin altında kontak aynası (her kontak
`13 ─╱─ 14 /2.4` gibi, hangi sayfa ve kolonda olduğuyla), kontağın etiketinin altında bobinin `/sayfa.kolon`
konumu yazılır; etiket taşınınca ayna da gelir. Röleler EPLAN'daki gibi **bobin ve kontak ayrı** yerleştirilir:
kütüphanede *Bobin* ve *Açık / Kapalı / Değişken kontak*. Eski birleşik "Röle (bobin + NO/CO)" sembolleri
kütüphanede artık görünmez; eski projelerde çalışmaya devam eder ve ana fonksiyon sayılır.

**Cihaz özellikleri:** cihaza çift tıklayın. Sekmeler: Genel (etiket, açıklama, yer, işlev metni), Elektriksel
veri, Bağlantılar/Pinler (görünen pin adı düzenlenebilir), Üretici, Kontaklar (kullanılan/boş), Çapraz
referanslar, Dokümantasyon (datasheet, notlar). Tamam tek adımda geri alınabilir.

**Kendi sembol ve cihazlarınız:** kütüphane klasöründeki `Symbols\` ve `Devices\` klasörlerine JSON
dosyası koyun (biçim: `docs/SymbolLibrary.md`); program klasörü izler, birkaç saniye içinde listeye gelir.

**Cihazı düzenlemek:** Cihazlar sekmesinde cihaza sağ tık → **Cihazı düzenle…** (veya alttaki önizlemede
**Düzenle**). Ad, kategori, üretici, model, sipariş no, açıklama, katalog bağlantısı, anahtar kelimeler,
kontaklar (`NO 13-14; NC 21-22; CO 11-12-14`) ve özellikler (her satırda `Güç = 1,5 kW`) değiştirilir.
- Kendi cihazınız yerinde güncellenir. Programla gelen (yerleşik) cihaz düzenlenince **kullanıcı kopyası**
  olarak kaydedilir, yerleşik olan kalır.
- Açık projede o cihazdan konmuş cihazlar varsa "projedekileri de güncelle" seçeneği çıkar: üretici, model,
  sipariş no, kategori, katalog ve (projede değiştirilmediyse) açıklama ile kontaklar güncellenir; Ctrl+Z ile tek
  adımda geri alınır.
- Sağ tık → **Kütüphaneden sil**: yalnız kendi cihazlarınız silinir. Projelerdeki cihazlar silinmez (sembol
  projeye gömülüdür).

## 5-PLC. PLC ve G/Ç modülleri (EPLAN düzeni)

Cihazlar → **PLC ve Otomasyon** altında marka (Delta, Siemens, VEICHI, Genel), içinde model: firma EPLAN projelerindeki gibi A4 yatay sayfaya tek kutu
(sayfanın soluna, x ≈ 25 mm'ye koyun): üst kenarda 8 giriş, alt kenarda 8 çıkış (25 mm aralık), solda besleme ve
haberleşme uçları, sağda ortak uçlar (S/S, C0, COM, UP/ZP, 3L+/3M), içinde dik model yazısı.

- **Hazır modeller:** Delta AS228T/P/R-A, DVP12SE11R/T, DVP12SA211R/T, DVP12SA11R; Siemens CPU 1211C, 1212C,
  1214C DC/DC/DC ve DC/DC/RLY; VEICHI VC5-1616MAT, VC-0808ENT/ENR, VC-0016ENT, VC-1600ENN, VH210-0808TN,
  VH-0808ETN; ayrıca markasız 8/16 kanallı CPU, giriş, çıkış, analog modüller.
- **Tek kutu:** bütün kanallar tek sayfada. 8 kanala kadar 25 mm aralık (işlev yazısı yatay, satırlara bölünür);
  12 kanala kadar 15 mm, 16 kanala kadar 10 mm aralık ve yüksek kutu (işlev yazısı dik, aşağıdan yukarı okunur).
- **Pin işlevi:** pin kodunun (X0.0) altındaki büyük yazı ("PANO ACİL STOP") yerleşime aittir: kutunun içinde kanalın
  yerine çift tıklayıp yazın (Shift+Enter yeni satır) veya sağ paneldeki **Pin işlevleri** bölümünden girin. Uzun
  yazı kanal genişliğine göre satırlara bölünür; "|" ile elle de bölünür. Boyu: Yazılar → Pin işlev yazısı.
- **Kanal tablosu (Ctrl+Shift+K, Proje menüsü ya da sağ panel → Kanal tablosu…):** bütün PLC, modül ve sürücü
  kanalları Excel gibi tek tabloda: Cihaz · Adres · Tür · **İşlev** · Bağlı saha cihazı · Konum. İşlev sütununa yazıp
  Enter ile aşağı inin. **Excel'den yapıştırma:** sinyal listesini kopyalayın, tabloda başlanacak satırı seçip Ctrl+V:
  - Tek sütun (yalnız işlevler) → seçili kanaldan aşağı doğru sırayla dağılır; boş hücre kanalı atlar (yedek).
  - İki sütun (adres + işlev) → satırlar sıradan bağımsız doğrudan adresine gider (X0.0, I0.1, %Q0.3; Siemens
    Almanca E0.0/A0.0 da olur). Fazla sütunlar (cihaz, not) yok sayılır. "-" yazılan kanal boşaltılır.
  - **Uygula** → bütün değişiklik tek Ctrl+Z ile geri alınır. Değişen satırlar kalın görünür.
  - Süzgeç: cihaz, arama (işlev/adres/bağlı cihaz), "Yalnız boş kanallar" (yedekleri bulmak için).
  - **Excel'e kopyala:** görünen satırlar başlıklı olarak panoya (PLC programcısına liste).
  - **TIA Portal etiketleri (.xlsx):** S7-1200/1500 projesinde PLC etiketleri → etiket tablosu → İçe aktar ile
    alınır ("PLC Tags" sayfası: Name, Path, Data Type, Logical Address, Comment…). Etiket adı işlev yazısından
    üretilir (Türkçe harfler sadeleşir: "Kapı kapalı" → Kapi_kapali; aynı ad ikinci kez _2). Yalnız yazısı olan ve
    I/Q adresli kanallar girer.
  - **Sembol listesi (CSV):** Ad; Adres; Tip; Açıklama; Cihaz; Tür — Delta ISPSoft, VEICHI ve HMI programlarına
    kopyala-yapıştır için (Excel'de açılır).
- **Devreye alma G/Ç test listesi** (Kanal tablosu → Test listesi, ya da Raporlar menüsü): sahada basılıp elle
  doldurulan A4 yatay PDF (ya da tablette işaretlemek için Excel). Her kanal bir satır: ☐ işaret kutusu · Cihaz ·
  Adres · Tür · İşlev · Bağlı saha cihazı · Konum · **Test yöntemi** (giriş: "Sinyali ver → X0.0 LED / izleme = 1";
  çıkış: "Y0.0 zorla → -K1 çalıştı") · Not. Şemada kablosu bağlı ama işlevi yazılmamış kanal "(işlev yazılmamış)"
  diye listelenir, atlanmaz. Sonda yedek kanallar (kablo bağlı olmamalı), "Tümü tamam / Eksik var" ve imza alanı.
- **PLC G/Ç listesi** raporunda (Raporlar menüsü) İşlev sütunu bu yazılardır; EPLAN tipi PLC ve sürücü kutuları da listelenir.
- Genişleme modüllerinde pin adı modül üzerindeki addır (X0…X7); gerçek PLC adresi modülün sırasına göre değişir,
  pin işlevine yazabilirsiniz.
- VC5'in çıkış ortak uçları (COM0–COM2) VC ailesi düzenine göre çizildi; kendi kılavuzunuzdan doğrulayın.
- Eski küçük PLC kutuları (iec.plc.cpu, di8, do8…) listeden kaldırıldı; eski projelerde çalışmaya devam eder.

## 5-SÜRÜCÜ. İnverterler (EPLAN düzeni)

Cihazlar → **Motor ve Sürücü** altında marka (VEICHI: AC10, AC70, AC300, AC310; Delta: VFD-EL, ME300, MS300, C2000, CP2000). Dik kara kutu: üstte şebeke
(L1 L2 L3 PE), altta motor (U V W PE), sağ kenarda kumanda uçları 5 mm aralıkla (röle TA/TB/TC veya RA/RB/RC,
çıkışlar, +24V/COM, girişler X/MI), üst ve alt kenarın sağında haberleşme, güvenlik (STO) ve analog uçları. Sol
kenarda uç yoktur: yan yana konan sürücüler birbirine kendiliğinden bağlanmaz. Kumanda ucunun işlevi ("İLERİ ÇALIŞ",
"ARIZA") pin işlevi olarak ucun solunda yazılır (çift tık veya sağ panel). AC310 klemens adları VEICHI AC300/AC70
düzenine göre çizildi, kendi kılavuzunuzdan doğrulayın.

## 5a. Kendi PLC'nizi / cihazınızı çizmek (EPLAN tarzı)

Kütüphanede olmayan bir PLC'yi (ör. **Delta AS228T**) sayfada çizip kütüphaneye ekleyebilirsiniz:

1. **Ekle → Cihaz tasarımı → Cihaz kutusu** (veya araç çubuğundaki kesikli kutu): iki köşeye tıklayın.
2. **Giriş pini** aracını seçin, kutunun üst kenarının 5 mm üstüne tıklayın. Bağlantı adı penceresi açılır:
   `X0.0` yazın, Enter. Sonraki tıklamalarda pin adları **kendiliğinden artar**: X0.1, X0.2 … X0.15, X1.0
   (Delta AS: 16 bit). `I0.0` yazarsanız I0.7'den sonra I1.0 (Siemens), `X0` yazarsanız X1, X2, X3 gelir.
   Sıralama biçimi pencerede seçilebilir (ondalık, sekizli X0…X7, X10, bayt.bit, word.bit).
3. **Çıkış pini** (kutunun altına, kablo aşağı çıkar), **Güç + / Güç −** (L+, M), PE ve haberleşme pinleri aynı
   şekilde. R ile yön değişir. Pin aracını yeniden seçince ad penceresi tekrar açılır.
4. İsterseniz kutunun içine metin yazın (ör. "AS228T").
5. Kutuyu ve pinleri **alan seçimiyle** seçin → **Seçimden cihaz oluştur**: ad (Delta AS228T), kategori
   (PLC ve Otomasyon/Delta), üretici, model, tanım harfi (A).
6. Cihaz sol listedeki **Cihazlar** sekmesinde seçtiğiniz kategoride görünür; çift tık veya sürükle-bırakla
   istediğiniz sayfaya konur. Çizim de (işaretliyse) yeni cihazla değiştirilir, bağlı kablolar yerinde kalır.

Kayıt yeri: kütüphane klasöründe her cihaz kendi dosyasında, `Devices\userdev.delta-as228t.json` ve
`Symbols\user.delta-as228t.json` (bkz. 5e). Proje kaydedilirken kullanılan kullanıcı cihazları **projeye de gömülür**; proje başka bilgisayarda açılınca çizilir.

**Birden fazla sayfaya yayılan PLC:** girişleri ve çıkışları ayrı kutular olarak çizin. Birini "ana parça",
diğerini "ek parça" olarak oluşturun; yerleştirdikten sonra ek parçaya ana parçanın etiketini verin (-A1).
Ana parçanın etiketinin altında diğer parçaların, ek parçanın altında ana parçanın `/sayfa.kolon` konumu yazılır.

### Sürücü ve diğer cihazlar (genel cihaz tasarımı)

Siemens V20 gibi bir sürücüyü, güç kaynağını veya ölçü cihazını da aynı yolla çizip kütüphaneye kaydedebilirsiniz:

1. **Ekle → Cihaz tasarımı → Cihaz kutusu (düz çizgi)** (veya kesikli) ile kutuyu çizin.
2. Pin hazırları: **Güç girişi** (L1 → L2 → L3 → N → PE), **Motor çıkışı** (U → V → W → PE), **Dijital giriş/çıkış**
   (DI1, DO1…), **Analog** (AI1, AO1…), **Röle kontağı** (NO → COM → NC), **Haberleşme** (A+ → B−), 24V / 0V.
   Ad sırayla kendiliğinden ilerler.
3. Kutunun içine **resim** (ürün fotoğrafı, Ekle → Resim) ve **metin** (parametre notları) koyabilirsiniz; ikisi de
   cihaza girer.
4. Hepsini seçip **Seçimden cihaz oluştur**: **Cihaz türü** (PLC, Sürücü, Güç kaynağı, Ölçü/kontrol, Röle, Genel)
   kategoriyi ve tanım harfini önerir (sürücü -T, PLC -A, güç kaynağı -G).

**Pin yazıları:** her pinin bağlantı adı (X0) ve açıklaması (ANA PANO ACİL STOP) görünür. İkisini de fareyle tutup
taşıyabilir, boylarını ve **yönlerini** (yatay, dikey ↓, ters, dikey ↑) sağ panelden (*Pin yazıları*) değiştirebilirsiniz;
fare yazının üstündeyken **Ctrl+R** 90° döndürür. Son yaptığınız ayar aynı yöndeki sonraki
pinlere de uygulanır. Cihaz oluşturulunca yazılar aynı yerde ve boyda kalır.

## 5e. Kütüphane klasörü (bulut, birden fazla bilgisayar)

Sembol, cihaz ve kapak şablonları tek bir **kütüphane klasöründe** tutulur. Varsayılan
`%AppData%\MYG.Electrical`; **Araçlar → Kütüphane klasörü…** ile değiştirilir. Klasör hiç seçilmediyse program
açılışta bir kez sorar: **Evet** klasör seç, **Hayır** varsayılanı kullan, **İptal** sonra sor. Seçim yapılınca bir
daha sorulmaz. OneDrive, Google Drive veya
Dropbox klasörü seçerseniz tüm bilgisayarlar aynı kütüphaneyi kullanır:

1. Birinci bilgisayarda Araçlar → Kütüphane klasörü… → bulut klasöründe ör. `MYG Kütüphane` klasörünü seçin.
   Klasör boşsa "bu bilgisayardaki kütüphane kopyalansın mı?" sorusuna **Evet** deyin.
2. Diğer bilgisayarlarda aynı klasörü seçin. Klasör doluysa "bu bilgisayarda olup orada olmayanlar da
   eklensin mi?" sorusuna **Evet** derseniz o bilgisayardaki cihazlar da ortak kütüphaneye katılır (aynı adlı
   dosyalara dokunulmaz).
3. Artık bir bilgisayarda eklenen, düzenlenen veya silinen cihaz, eşitleme gelince diğerlerinde birkaç saniye
   içinde (program açıkken) listede görünür; durum çubuğunda "Kütüphane güncellendi" yazar.

Klasör yapısı: `Symbols\`, `Devices\` (her cihaz/sembol ayrı `.json` dosyası, böylece iki bilgisayar farklı
cihazları aynı anda değiştirse de birbirini ezmez), `Templates\Cover\` (kapak şablonları). Ayarlar (dil, renkler,
favoriler, araç çubukları) bilgisayara özeldir, paylaşılmaz. Bulut sürücüsü bağlı değilken program açılırsa uyarı
verir, kullanıcı cihazları o açılışta gelmez; projeler yine açılır (kullanılan cihazlar projeye gömülü).
**Araçlar → Kütüphane klasörünü aç** klasörü Explorer'da açar. Eski sürümlerin `kullanici.json` dosyaları
okunmaya devam eder; içlerindeki bir cihaz düzenlenince kendi dosyasına taşınır.

## 5f. Çok damarlı kablolar (motor, sensör, sahaya giden kablolar)

- **Çizim → Kablo** (kısayol **W**): kablonun telleri üzerinden **çapraz** bir çizgi çizin (başlangıç ve bitişe
  tıklayın). Çizginin kestiği her tel kablonun bir damarı olur. Etiket (-W1, -W2…) sıradaki boş numaradır; damar
  sayısı kesilen tel sayısı, kesilenler arasında PE varsa **G** tipi (yeşil-sarı damarlı) seçilir.
- Kablo seçiliyken sağ panelde: tip (ÖLFLEX CLASSIC 110, NYAF, LiYCY…), damar sayısı, yeşil-sarı (G/x), kesit,
  ekranlı (CY), uzunluk (m), nereden / nereye, damar adları (renkli ya da numaralı). Altında her damarın hangi
  uçlar arasında olduğu ve yedek damarlar listelenir.
- **Damar renkleri** HD 308 S2 (IEC 60445) sırasıyla, çizgi boyunca soldan sağa / yukarıdan aşağıya verilir; PE teli
  her zaman GNYE (yeşil-sarı) damara gider, yeşil-sarı damar hiçbir zaman faz/sinyal teli olmaz:
  3G: GNYE BN BU · 4G: GNYE BN BK GY · 5G: GNYE BN BK GY BU · 2x: BU BN · 3x: BN BK GY · 4x: BU BN BK GY · 5x: BU BN BK GY BK.
  5'ten çok damarda (ya da "Numaralı" seçilince) 1, 2, 3… + GNYE.
- Şemada çizginin ucunda "-W1" ve "tip 4G2,5 12,5 m (+1 yedek)", her kesişmede damar adı yazılır.
- **Raporlar → Kablo planı (CSV)** (ve "Tüm raporlar" Excel'inde ayrı sayfa): her damar bir satır — kablo, tip,
  damar x kesit, uzunluk, nereden/nereye, damar, kaynak, hedef, potansiyel, konum; kullanılmayan damar "yedek".
- **Malzeme listesi**: aynı tip ve kesitteki kablolar tek satır, adet toplam metre (uzunluk girilmemişse kablo sayısı).
- **Kablo listesi** (tel listesi): kablodan geçen tellerde "Kablo tipi" sütunu "-W1 4G2,5", renk damar rengi.
- **DRC**: damar sayısından fazla tel (hata), PE teli var ama kablo yeşil-sarısız (uyarı), hiç tel kesmeyen kablo
  (uyarı), aynı etiketli iki kablo (hata).

## 5j. Kapak delik / kesim planı

- Kapak (ön yüz) sayfasındaki her cihazın deliği/kesimi **gerçek ölçüsünde kesikli çizgiyle**, merkez artısı ve altında
  ölçüsüyle ("Ø22,3", "196,9 x 142,9") çizilir. Katalogdan girilen kesim siyah, standart tahmin gri görünür.
- Kesim ölçüsü cihazın **Pano ölçüsü** satırının altındaki **Kapak kesimi** alanından girilir (kütüphanede
  "Cihazı düzenle"): Yuvarlak (çap) ya da Dikdörtgen (genişlik × yükseklik), katalogdaki "panel cut-out" değeri.
- Girilmemişse yalnız standart ölçüler kullanılır: **22 mm buton / lamba / seçici / acil stop ailesi Ø22,3 mm**;
  **DIN kare ölçü aletleri ve kontrol cihazları 48 → 45, 72 → 68, 96 → 92, 144 → 138 mm**. HMI gibi ürüne özel
  kesimler tahmin edilmez; kütüphanedeki Delta 7" HMI için katalog kesimi 196,9 × 142,9 mm girilidir.
- **Pano denetimi** kapak sayfasında ayrıca: üst üste binen kesimler (hata), iki kesim arasında 5 mm'den az sac
  (uyarı), kapak kenarına 15 mm'den yakın kesim (uyarı — büküm/conta payı), kesim ölçüsü bilinmeyen cihaz (uyarı).
- **Pano → Kapak delik planı — tablo (CSV)**: her kesim için sayfa, etiket, cihaz, şekil, ölçü ve merkez koordinatı
  (kapağın **sol** kenarından X, **üst** kenarından Y, mm) — atölyede markalama için.
- **Pano → Kapak delik planı — lazer/CNC (DXF)**: gerçek mm ölçüde DXF (R12): KAPAK (dış çerçeve), DELIK (yuvarlak),
  KESIM (dikdörtgen), YAZI (etiket, kesimde kullanılmaz) katmanları; DXF'te köken kapağın sol-alt köşesi. Birden fazla
  kapak yan yana çıkar.

## 5k. Kapak dizilimi, kağıt yönü, plaka delik planı

- **Kağıt türü (tüm proje):** **Proje → Kağıt türü** (A4, A3, A2, A1) ya da Özellikler panelindeki **Kağıt** bölümü
  bütün sayfaları seçilen kağıda yeniden yerleştirir (tek Ctrl+Z ile geri alınır). Sığmayan sayfalar olduğu gibi kalır
  ve adlarıyla bildirilir. Yalnız tek sayfa için sayfanın **Format (yalnız bu sayfa)** satırını kullanın.
- **Sayfaları ızgaraya oturt:** **Proje → Sayfaları ızgaraya oturt**, pinleri ızgara dışında kalmış şema sayfalarını (ör. eski
  sürümde A4'e geçirilenler) yeniden yerleştirir (tek Ctrl+Z). Bağlantısı değişecek ya da sığmayan sayfalar olduğu gibi
  bırakılır ve durum çubuğunda adlarıyla bildirilir.
- **Kağıt yönü:** yeni pano sayfası panonun şekline göre açılır: yüksekliği genişliğinden büyük pano **dikey**, geniş
  pano **yatay** kağıda. Kağıt **A4**'tür (yazıcıdan doğrudan çıksın) ve ölçek panoyu kağıda sığdıran en büyük
  çizimdir: 1:1, 1:1,5, 1:2, 1:2,5, 1:3, 1:4, 1:5, 1:6, 1:7,5, 1:8, 1:10, 1:12,5, 1:15, 1:20, 1:25, 1:30. Pano A4'e
  ancak 1:25'ten küçük sığıyorsa A3'e geçilir. Eski projelerdeki A3 pano sayfaları için **Pano → Kağıda sığdır**
  kağıdı A4'e ve panonun yönüne çevirir, ölçeği yeniden seçer (cihazların gerçek ölçüleri değişmez, tek Ctrl+Z).
- **Kapak dizilimi:** boş kapak sayfasında Otomatik yerleşim ve **Pano → Kapağı diz** cihazları satırlara dizer:
  HMI / büyük ekran en üstte, sonra DIN ölçü aletleri, sonra sinyal lambaları, en altta butonlar ve seçiciler (acil stop
  satır sonunda). Her satır yatayda ortalı. Atölye pratiği ölçüler: kenarlardan 50 mm, 22 mm cihazlarda en az 40 mm
  merkez aralığı, satırlar arası 25 mm (etiket plakası). Elle düzenlenmiş kapağa sonradan eklenen cihaz boş yere
  konur; yeniden dizmek için "Kapağı diz" (tek Ctrl+Z ile geri alınır).
- **Plaka delik planı** (montaj plakası sayfası): ray ve kanal vida delikleri ile plakaya vidalı cihazların bağlantı
  delikleri sayfada küçük daire + artıyla çizilir.
  - Ray / kanal: uçlardan içeride başlayıp en çok belirli aralıkla, eşit bölünmüş. Varsayılanlar (proje
    özelliklerinde "Plaka delik planı" bölümünden değiştirilir): ray 20 mm uç, en çok 150 mm; kanal 30 mm uç, en çok
    300 mm; delik Ø4,2 (M5 diş açma matkabı).
  - Cihaz: kütüphanede "Cihazı düzenle" → **Plaka delikleri**: katalogdaki yatay/dikey delik aralığı (merkezden
    merkeze) ve çap. Girilmemişse pano denetimi uyarır.
  - **Pano → Plaka delik planı — tablo (CSV)**: her delik için tür, ait olduğu, çap, merkez (plakanın sol-üst
    köşesinden mm). **— CNC (DXF)**: gerçek ölçüde PLAKA / DELIK / YAZI katmanları, köken plakanın sol-alt köşesi.

## 5i. İngilizce çıktı (ihracat projeleri)

- Proje özelliklerinde (sağ panel, boş alana tıklayınca) **Çıktı dili: Türkçe / English**. English seçilince:
  antet etiketleri (Date, Drawn, Checked, Modification, Page…), PDF rapor sayfaları (Table of contents, Bill of
  materials, Terminal diagram, Cable diagram, PLC I/O list), Excel/CSV raporları, kablo etiketindeki "spare" ve
  devreye alma test listesi (Apply signal → …, force → … runs) İngilizce basılır.
- **Sizin yazdıklarınız çevrilmez:** cihaz açıklaması, kanal işlevi, sayfa adı, firma/proje adı. İhracat projesinde
  bunları İngilizce yazın (ör. kanal tablosunda Excel'den İngilizce sinyal listesini yapıştırın).
- Programın menüleri Türkçe kalır; ayar projeye kaydedilir (aynı projeyi açan herkes aynı dilde basar).

## 5h. Revizyon izleme

- **Proje → Revizyon yayınla…**: projeyi müşteriye / atölyeye verdiğiniz an. İlk yayında projenin şu anki hâli
  revizyon olarak kaydedilir (proje revizyonu, ör. A). Bundan sonra değişen ya da eklenen sayfalar proje gezgininde
  **●** ile ve "yayından sonra değişti" yazısıyla işaretlenir (taşıma, kablo bilgisi, köprü, ad, antet dahil her şey).
- Sonraki yayında pencere değişiklikleri listeler (değişen/eklenen/kaldırılan sayfalar, eklenen/kaldırılan cihazlar)
  ve açıklamayı bu özetle doldurur ("Sayfa 4, 7 değişti · -K5 eklendi"); düzeltip **Yayınla** deyin:
  - revizyon harfi ilerler (A → B … Z → AA; R09 → R10),
  - değişen sayfalar yeni harfle damgalanır: EPLAN antetinde "Değiştirildi: Rev. B", klasik antette Rev. alanında B,
  - revizyon tablosuna "B: açıklama · tarih · yapan" satırı eklenir (antetin sol alt tablosunda son 3 revizyon),
  - işaretler sıfırlanır. Bütün yayın tek **Ctrl+Z** ile geri alınır.
- Atölyede eski çıktıyla çalışan teknisyen yalnız damgası yeni olan sayfaları değiştirir; hangi sayfaların yeniden
  basılacağı bellidir.

## 5g. Sipariş listesi → MyG Sipariş Form

- **Raporlar → Sipariş listesi → MyG Sipariş Form (.mygsip)**: malzeme listesi (cihazlar + kablolar) sipariş formunun
  okuyacağı dosyaya yazılır. Kablolar uzunlukları girilmişse **metre** olarak toplanır.
- Üretici / model / sipariş numarası girilmemiş cihazlar varsa önce sorar; devam edilirse "Bilgisi eksik" kategorisinde
  cihaz türüne göre (klemens, lamba, motor…) etiketleriyle listelenir — siparişte unutulmaz.
- **MyG Sipariş Form → "Projeden malzeme listesi"** (ana sayfa hızlı işlemler ya da liste ekranı): dosyayı seçin.
  Ürün kodu katalogdaysa katalog kaydı kullanılır; olmayanlar listeye eklenir ve "kataloğa eklensin mi?" diye sorulur
  (sonraki projede kendiliğinden eşleşir). Liste açık değilse proje adıyla yeni liste açılır; açık listeye eklerken aynı
  ürünlerin miktarı toplanır.
- Dosya düz JSON'dur (`myg-siparis/1`): format, project, machine, projectNumber, customer, createdAt ve items
  (category, brand, model, orderNumber, description, quantity, unit, references).

## 5b. Potansiyeller, sayfa bağlantıları, kablo numaraları

- **Ekle → Potansiyel** (L1, L2, L3, N, PE, +24V, 0V, diğer): hattın başına koyun. Ad ve tür bağlı kablolara geçer;
  kablolar türün rengiyle çizilir. Sigorta/klemens ve kontaklardan geçer, bobin ve yüklerde durur.
- **Ekle → Sayfa bağlantısı:** hattı başka sayfaya taşır. Diğer sayfaya **aynı adla** ikinci bir bağlantı koyun;
  yanlarında karşı ucun `/sayfa.kolon` referansı yazar. Yazı kendiliğinden kablonun karşısındaki tarafa gelir
  (dikey kabloda okun ucunun sağ yanına); sağ panelde **Yazı yeri** ile Otomatik (kablonun karşısı), Sağ, Sol, Üst
  veya Alt seçilebilir.
- **Kablo bilgisi:** Seç aracıyla kabloya tıklayın; sağ panelde numara, damar rengi, kesit, kablo tipi, açıklama.
  "Numara kilitli" işaretliyse otomatik numaralandırma dokunmaz.
  Damar rengini silmek rengi yazdırmaz; "Renk yazısı: Otomatik" proje kuralına döndürür, "Yazma" otomatik rengi de gizler.
- **Proje → Kabloları numaralandır:** her iletkene (net) bir numara; potansiyele doğrudan bağlı hatlar
  potansiyelin adını alır. Şablon: proje özelliklerinde **Kablo no şablonu** (`{n}`, `{page}{column}`...).
- **Araçlar → Renk ayarları:** potansiyel, sembol, çerçeve, metin, seçim ve hata renkleri. Renk kutusuna tıklayınca
  palet açılır: kablo renkleri (kahve, siyah, gri, mavi, yeşil-sarı…), hazır palet, özel renk alanı, kod (#RRGGBB) ve son
  kullanılanlar. Varsayılan faz renkleri IEC 60445'e göre L1 kahverengi, L2 siyah, L3 gri. Renk yalnızca görsel
  yardımdır. **Dosya → PDF'i siyah-beyaz aktar** baskı için.

## 5a-2. Kablo etiketi formatı ve etiket yazıcısı listesi

**Proje → Kablo etiketi formatı…** (Proje araç çubuğunda da var):

1. **Hazır format** kartından başlayın: sadece numara, cihazdan cihaza, terminal detaylı (`-Q1:2 → -T1:L1`),
   numara ve potansiyel, kaynak/hedef potansiyel, tam detaylı. Kartlarda projenizdeki gerçek kablodan örnek görünür.
2. **Parçalar:** etiket, kutucuklardan oluşur. Alttaki düğmelerden değişken (Kablo no, Kaynak cihaz, Kaynak uç,
   Hedef cihaz, Potansiyel, Gerilim, Sayfa, Kolon…), ayraç (`|`, `→`, `:`, `-`, `/`…) ya da sabit metin ekleyin;
   kutucukları sürükleyerek veya ◀ ▶ ile sıralayın, ✕ ile silin. Her değişkende **boşsa** ne olacağı seçilir:
   *ayraçla gizle* (eksik uçta `-Q1: →` yerine `-Q1 →`), *gizle* ya da *? yaz*.
3. **Önizleme:** projedeki kablolardan birkaç satır; o kabloda bulunmayan bilgi sarı yazıyla belirtilir. Projede
   kablo yoksa önizleme örnek veriyle yapılır ve öyle yazar.
4. **Şemada:** *sadece kablo numarası* (önerilen) ya da *tam etiket*.
5. Formatı ad vererek **şablon** olarak kaydedebilirsiniz; proje dosyasıyla saklanır. **Gelişmiş** kutusu formatı
   metin olarak (`{WireNumber} | {Potential}`) gösterir; tanınmayan değişken kırmızı uyarılır.

Etiket her kablo parçası için ayrı hesaplanır: aynı potansiyeldeki parçaların kaynağı/hedefi farklıdır; T düğümüne
bağlı uçta öbür daldaki en yakın cihaz alınır, potansiyel ve sayfa bağlantısı uçlarında adları kullanılır. Kablo
numaraları (net) değişmez, kilitli numaralar korunur.

**Raporlar → Kablo etiketleri (CSV)** ve Excel raporlarındaki *Kablo etiketleri* sayfası: her kablonun iki ucu için
bir satır (etiket, kablo no, uç, bağlı uç, potansiyel, kesit, renk, konum). Etiket yazıcısının (Partex, Brady, Phoenix
vb.) programına doğrudan aktarılır.

## 5b-1. Klemensler ve köprüler

- **Klemens aracı** (Bağlantı araç çubuğu veya kütüphaneden klemens): ilk klemens yeni bir blok açar (-X1:1).
  Aynı hizada (aynı satırda) eklenen her klemens o bloğa katılır ve sıradaki numarayı alır: 2, 3, 4…
  Başka bir satıra konan klemens yeni blok açar (-X2). Blok adı sırada yalnızca ilk klemensin yanında yazar,
  diğerlerinde yalnız numara görünür.
- Numara sağ panelde **Klemens no** alanından değiştirilir; blok **Tanım** alanından (-X1). Aynı numara iki
  klemenste olursa DRC hata verir (DRC-TERM-02).
- **Köprü:** yan yana eklenen klemens komşusuyla aynı potansiyeldeyse (ör. ikisi de +24V) kendiliğinden
  köprülenir. Farklı ya da belli olmayan potansiyelde köprü atılmaz (L1, L2, L3 yan yana durur). Elle köprü:
  klemensleri seçin → sağ tık → **Klemensleri köprüle**; kaldırmak için **Köprüyü kaldır**.
- Köprü klemenslere bağlıdır: klemensleri ayırsanız, kaydırsanız da köprülü kalır ve aradaki mesafe ne olursa
  olsun çizilir. Köprü elektriksel bağlantıdır: potansiyel geçer, DRC kısa devreyi denetler, klemens planında
  **Köprü** sütununda görünür. Malzeme listesinde blok adedi klemens sayısıdır.

<img src="images/klemens-koprusu.png" alt="Klemens bloğu ve köprü" width="420">

## 5b-2. EPLAN görünümü

<img src="images/eplan-gorunum.png" alt="EPLAN görünümü" width="520">

Proje özellikleri (boş alana tıklayınca sağ panel) → **Görünüm (EPLAN)**: kablo numarası eğik çentikle, T bağlantı
eğik çizgiyle, sayfa bağlantısı dolu ok ve "3.9 / L1" düzeni, bobinlerin kontak aynası bobin etiketinin altında küçük
kontak resimleriyle (13 ─╱─ 14 /10.1). Hepsi ayrı ayrı açılıp kapanır; yeni projeler EPLAN görünümüyle başlar, eski
projeler açıldığında eski görünümünü korur. Renkler için **Araçlar → Renk ayarları → EPLAN renkleri** (mavi
semboller ve etiketler, kırmızı kablolar, yeşil çapraz referanslar).

**EPLAN çıktısı gibi baskı.** Yeni projeler EPLAN çıktısı görünümüyle başlar ve PDF varsayılan olarak
**siyah-beyaz** çıkar (Dosya → PDF'i siyah-beyaz aktar, ayar hatırlanır):

- **Çerçeve ve antet** (Görünüm (EPLAN) → Çerçeve ve antet: EPLAN / Klasik): kenardan 5 mm çerçeve, tam genişlik
  0–9 kolon şeridi (kapakta da), 14 mm antet — revizyon tablosu (Değişiklik / Tarih / İsim, son 3 revizyon),
  Tarih / Düzenleyen / Kontrol eden / Orijin, proje açıklaması, firma unvanı (iki satır), sayfa açıklaması, proje
  no, `=` tesis ve `+` yer, "Sayfa n" ve "n / toplam". Antetin üstünde sol köşede önceki, sağ köşede sonraki sayfa
  numarası. Sayfa bağlantısı her iki kenarda "AD / 3.0"; yazı kablonun karşı tarafında (gelen bağlantıda okun
  sağında, giden bağlantıda solunda).
- **Etiket EPLAN gibi:** cihaz etiketi sembolün solunda sağa hizalı, tanım kalın değil; altında ana fonksiyonun
  yeri (/17.2), işlev metni (1PC16), üretici (SIEMENS), model ve sipariş no ayrı satırlarda. Her satıra çift tıklayıp
  yerinde düzenleyebilirsiniz (cihaz kaydına yazılır).
- **Yazı ölçüleri:** Yazılar → *EPLAN ölçüleri* (Tahoma; tanım 2,5 mm, alt satırlar 1,8, pin 1,8, kablo 1,4).
- **Kapak:** yerleşik **EPLAN** kapak şablonu (Sayfa → Kapak şablonları): sağ üstte belge no, kalın bantlar arasında
  logo, firma unvanı, adres ve telefon; gölgeli kutuda Şirket/Müşteri, Proje açıklaması, Proje numarası, Proje adı,
  Marka, Kurulum yeri, Proje sorumlusu, Oluşturuldu, Düzenlenme tarihi, kısaltma, sayfa sayısı.
- **Proje bilgileri** (boş alana tıklayınca sağ panel): proje açıklaması, marka, kurulum yeri, proje sorumlusu,
  düzenleyen, kontrol eden, orijin, oluşturma / düzenlenme tarihi (kaydederken güncellenir), kısaltma, belge no,
  `=` / `+`; **Revizyon tablosu** satırları "değişiklik; tarih; isim"; **Firma** bölümünde adres (satırlar "|" ile)
  ve telefon.

**Kablo adı ve rengi (firma alışkanlığı).** Proje özellikleri → *Numaralandırma* → **Kablo adı: Sinyal adı**
seçiliyken *Proje → Kabloları numaralandır* kablolara numara yerine sinyal adı verir: potansiyel adı (R, N, KMD,
+24VDC), PLC adresi (X10, Y40 — PLC pininin açıklaması, yoksa pin adı), sayfa bağlantısı adı (RESET, COM2+),
motor kablosunda motorun ucu (M1-U1), diğerlerinde kablonun çıktığı cihaz ucu (F4-2). Görünüm (EPLAN) bölümünde
**PLC giriş kablosu rengi** (yeni projelerde BEYAZ) ve **PLC çıkış kablosu rengi** (YEŞİL): sembol kategorisi
"PLC" ile başlayan cihazların giriş/çıkış uçlarına bağlı iletkenler — klemenslerden geçse de — bu rengi alır;
elle renk verilmiş kablo kendi rengini korur. **Kablo rengini yaz** açıkken renk şemada kablonun yanında (numaranın
karşı tarafında) küçük yazıyla görünür (BEYAZ, YEŞİL, KAHVE, S-Y); kablo listesi, kablo etiketleri ve etiket
şablonundaki *Damar rengi* parçası da bu rengi kullanır.

Eski projeler açıldığında klasik çerçevesini korur; Görünüm (EPLAN) bölümünden EPLAN'a geçirilebilir (kolon
numaraları ve çapraz referanslar yeni çerçeveye göre yeniden hesaplanır).

## 5c. Etiketlerin yeri ve yazılar

- **Cihaz etiketi** (etiket, işlev metni, çapraz referans): cihaz seçiliyken etiketin çevresinde noktalı çerçeve
  görünür. Etiketi fareyle tutup sürükleyin; cihaz yerinde kalır, cihazı taşıyınca etiket de onunla gider.
- **Hazır konumlar:** sağ panel → *Etiket ve pin numaraları* → **Etiket konumu** (Otomatik, Sağ, Sol, Üst, Alt,
  Köşe, Gizli) ya da **Shift+R** (sağ → alt → sol → üst → köşe). Elle verilen konum "Elle konumlu" olarak işaretlenir.
- **Köşe etiketi (EPLAN kara kutu):** çizimden oluşturulan kutulu cihazlarda (PLC, sürücü, güç kaynağı…) etiket
  varsayılan olarak kutunun içinde sol üst köşededir: tanım (-A1, kalın), işlev metni, marka + model ve sipariş no.
  Marka/model satırları cihaz kaydından gelir (sağ panel → Üretici, Model, Sipariş no); *Marka / model / sipariş no
  yaz* kutusuyla açılıp kapatılır (başka konumlarda da açılabilir). Blok fareyle tutulup taşınabilir, otomatik
  etiket düzeni köşe etiketine dokunmaz. Eski kutulu cihazlarda Etiket konumu → Köşe seçin.
  Kütüphanedeki kutulu semboller (PLC CPU ve G/Ç modülleri, HMI, switch, sürücüler, güç kaynağı, enerji analizörü…)
  de etiketi köşede gösterir. Araç çubuğundaki **Cihaz / PLC kutusu** ile çizilen kesikli kutu henüz yalnızca bir
  çizimdir; köşesinde soluk **-A?** yer tutucusu görünür (çıktıya basılmaz). **-A?**'ya çift tıklayıp cihaz
  tanımını (ör. A5 → -A5), altına çift tıklayıp açıklamayı yazın; aynı alanlar kutu seçiliyken sağ panelde
  *Cihaz kutusu* bölümündedir. Pinleri ekleyip hepsini seçin ve *Seçimden cihaz oluştur* deyin: cihaz bu tanımı ve
  açıklamayı alır, köşeye marka/model de gelir.
- **Yerinde düzenlenen yazılar (çift tık):** cihaz tanımı, işlev metni, marka/model satırı (ilk kelime marka, kalanı
  model), sipariş no, tasarım kutusunun tanım/açıklaması, pin adı/açıklaması, klemens no, kablo no, potansiyel ve
  sayfa bağlantısı adı, serbest metinler ve antet alanları.
- **Proje → Etiketleri düzenle** (aktif sayfa / tüm proje, araç çubuğunda da var): etiketler semboller, kablolar,
  diğer etiketler ve metinlerle en az çakışacak yere alınır; gerekirse kablo demetinin dışına kaydırılır. Pin
  numaraları bağlantı ucunun boş yanına, kablo numaraları kablonun boş bir noktasına geçer. Elle konumlananlara
  dokunulmaz; tek adımda geri alınır. Yeni yerleştirilen cihazın etiketi de kendiliğinden boş yere konur.
- **Pin numaraları:** cihaz başına gizlenebilir veya bağlantı ucunun öbür yanına alınabilir (sağ panel).
- **Kablo numarası:** numarayı tutup kablo boyunca sürükleyin; kablonun karşı yanına geçirince öbür yana yazılır.
  Sağ panelde konum (%) ve yan da girilebilir.
- **Yazılar (tüm proje):** boş alana tıklayınca sağ panelin altında *Yazılar*: yazı tipi (Arial, Calibri,
  Segoe UI, Tahoma, Verdana, Consolas, Times New Roman) ve cihaz etiketi, işlev metni, çapraz referans, pin
  numarası, kablo numarası, potansiyel adı, sayfa bağlantısı yazı boyları (mm). Ekran ve PDF aynı fontu kullanır.
  Boylar değişince *Etiketleri düzenle* ile çakışmaları giderin.

## 5d. DRC ve raporlar

- **Proje → DRC (F7):** sonuçlar alt paneldeki DRC sekmesinde; hatalar kırmızı, uyarılar turuncu. Satıra çift
  tıklayınca ilgili sayfa açılır ve nesneler seçilir; hatalı/uyarılı nesneler çizimde kırmızı çerçevelenir.
  **DRC elektriksel güvenlik veya mevzuat uygunluğu sertifikası değildir**; kesit, koruma seçimi ve
  standartlara uygunluk ayrıca doğrulanmalıdır.
- **Kesit denetimi** (DRC içinde): koruma anma akımı telin akım taşıma kapasitesini (Iz) aşmamalı. Iz değerleri
  EN 60204-1 Tablo 6, **B2** döşeme (kanal içi kablo / pano kablo kanalı), 40 °C, PVC yalıtımlı bakır: 0,75 mm² 8,5 A ·
  1 mm² 10,1 A · 1,5 mm² 13,1 A · 2,5 mm² 17,4 A · 4 mm² 23 A · 6 mm² 30 A · 10 mm² 40 A · 16 mm² 54 A · 25 mm² 70 A.
  35 mm² ve üstü denetlenmez. Tel kesiti tel özelliğinden ya da geçtiği çok damarlı kablodan alınır; kesiti girilmemiş
  teller denetlenmez. Kurallar:
  - **DRC-CS-01** otomatik sigortanın "Anma akımı" bağlı en ince telin Iz'sinden büyük (uyarı).
  - **DRC-CS-02** motor koruma şalterinin "Ayar" değeri (girilmemişse "Ayar aralığı" üstü, bilgi düzeyinde) Iz'den büyük.
    Gerçek ayarı cihaz özelliklerinde **Ayar** adlı özelliğe yazın (ör. "11A").
  - **DRC-CS-03** motorun "Akım" değeri motora bağlı telin Iz'sinden büyük (uyarı).
  - **DRC-CS-04** tel kesiti klemensin "Kesit" değerinden büyük (uyarı).
  B1/C/E döşemede, farklı sıcaklıkta ya da gruplamada (ör. aynı kanalda çok kablo) Iz değişir; denetim en sık durumu
  esas alır, son karar tasarımcınındır.
- **Raporlar → Tüm raporlar (Excel):** cihaz listesi, malzeme listesi, klemens planı, kablo listesi ve PLC G/Ç
  listesi tek .xlsx dosyasında (her biri ayrı sayfa). Tek tek CSV de alınabilir.
- Alt paneldeki **Mesajlar**, **Çapraz referanslar** ve **Proje bilgisi** sekmeleri; panel **Görünüm → Alt
  panel** ile gizlenir.

## 5l. Kablolama listesi (teknisyen için)

**Pano → Kablolama listesi — teknisyen için (CSV)** ve PDF'te rapor sayfası olarak (pano yerleşimi olan projelerde,
"Raporları ekle" açıkken). Şemadaki her cihazdan cihaza kablo bir satırdır; cihaz etiketine göre sıralıdır, böylece
bir cihazın bütün kabloları art arda gelir.

| Sütun | Anlamı |
|---|---|
| Nereden / Nereye | `-Q1:2` gibi cihaz:klemens. **(2×)** aynı klemense iki kablo girer → ikiz yüksük. **(3×)** ve üstü: klemens kataloğundan izin verilip verilmediğine bakın. |
| Kesit | Şemadaki kesit; girilmemişse `1,5*` (varsayılan). |
| Renk | Şemadaki renk ya da proje ayarındaki PLC giriş/çıkış rengi. Yoksa **`*` ile öneri** (IEC 60204-1 13.2.4): PE GNYE, N BU, AC güç (≥1,5 mm²) BK, AC kumanda RD, DC kumanda BU. Potansiyeli bilinmeyen kabloya renk önerilmez. |
| Boy (mm) | Kesim boyu: cihaz → en yakın kanal → **kanal ağında en kısa yol** → cihaz, uçlara 100'er mm pay, 10 mm'ye yuvarlı. Birbirine değen (20 mm'ye kadar yakın) kanallar birleşik sayılır. **`~`**: giriş ve çıkış kanalları birbirine bağlı değil, aradaki boşluk tahmin. |
| Yüksük | Kesit ve DIN 46228-4 renk kodu (ör. `1,5 BK`). Yüksük üreticisinin renk tablosuyla doğrulayın. |
| Demet | Plaka, Kapak, **Kapak–plaka** (menteşe demeti), Yerleşmemiş (uçlardan biri pano yerleşiminde yok, boy boş), Ayrı panolar. |

Kapak–plaka kablolarında boy: plakada kanal ağıyla menteşe tarafına (sol kenar, orta yükseklik), **300 mm menteşe
döngüsü**, kapakta cihaza kadar. Menteşe solda kabul edilir; döngü payı atölye pratiğidir, kendi ölçünüzle kontrol edin.
**WAGO Smart Script:** **Pano → Kablo etiketleri — WAGO Smart Script (Excel)** her kablo ucunu bir satır olarak,
etiketin takılacağı cihaz ve klemense göre sıralı yazar. Smart Script'te veri içe aktarmayı başlatın, kablo etiketi
şablonunu seçin, bu Excel dosyasını gösterip **Etiket** sütununu seçin (tek satırlık etiket: kablo numarası, numara
yoksa karşı uç adresi). İki satırlı etiket için **Satir 1** (kablo no) ve **Satir 2** (karşı uç) sütunlarını seçin.
Sütun başlıkları Türkçe karakter içermez. Sütun eşleme Smart Script sürümüne göre değişebilir; ilk seferde önizlemeyi
kontrol edin.
Kanal doluluğu ve "Pano kablo listesi (tahmini)" de artık aynı kanal ağı yolunu kullanır.

**Telefon için (HTML):** **Pano → Kablolama listesi — telefon için (HTML)…** tek dosyalık, internetsiz çalışan bir sayfa
yazar. Dosyayı telefona aktarıp tarayıcıda açın. Üstte proje adı, revizyon ve ilerleme çubuğu (ör. "34 / 120 kablo")
görünür; satıra dokunmak kabloyu **yapıldı** işaretler, tekrar dokunmak geri alır. **⚠ Sorun var** kısa not ile
işaretler. Arama kutusu, **Yalnız kalanlar** ve **Cihaza göre grupla** vardır; **Özeti kopyala** kalan ve sorunlu
kabloları metin olarak verir. İşaretler tarayıcıda proje no (yoksa proje adı) + revizyonla saklanır: revizyon
değişince liste temiz başlar. Tarayıcı depolamayı kapatmışsa (özel gezinti) sayfa uyarır ve işaretler sayfa
kapanınca kaybolur. İşaretler yalnız o telefonda kalır, projeye geri aktarılmaz.

## 6. Otomatik kablolama

Kablolar elle çizilmez. İki pin **aynı yatay veya dikey hatta** ve **birbirine bakıyorsa** otomatik bağlanır;
arada daha yakın uygun bir pin varsa uzaktakine bağlanmaz. Cihaz taşındıkça kablolar anında güncellenir.

Kablonun dönmesi veya dallanması için **bağlantı noktaları** kullanılır:

| Araç | Kısayol | Ne işe yarar |
|---|---|---|
| Dirsek | D | Kablonun 90° dönmesi (┌ ┐ └ ┘). Noktası çizilmez. |
| T bağlantı | J | Bir hattan dal almak (┬ ┤ ┴ ├). Kapalı tarafından gelen hat bağlanmaz. |
| Çapraz | araç çubuğu | Kesişen yatay ve dikey hattı gerçekten birleştirmek için (┼). |

Dirsek veya T yerleştirirken program, çevredeki pinlere bakarak uygun yönü **otomatik önerir**; R ile
değiştirebilirsiniz. Bağlantı noktası olmayan kesişmelerde hatlar birbirine bağlanmaz.

## 7. Resim ekleme

**Ekle → Resim…** veya araç çubuğundaki resim düğmesi:

1. Dosyayı seçin (PNG, JPG, BMP, GIF, TIFF). Resim **projenin içine kopyalanır**; orijinal dosya
   silinse de proje bozulmaz.
2. Boyutu mm olarak girin (en-boy oranı korunabilir).
3. **Saydamlık** kutusunu işaretleyip önizlemede saydam olacak renge tıklayın. **Hassasiyet** (0–100)
   arttıkça o renge yakın tonlar da silinir. Kenarlarda açık renk hale kalırsa 15–25 deneyin.
4. Tamam'dan sonra sayfada resmin sol üst köşesine tıklayın.

Sonradan değiştirmek için resmi seçip sağ paneldeki **Resim ayarları…** düğmesine basın.

## 8. Kaydetme ve açma

- Proje tek bir `.myge` dosyasıdır (resimler dahil).
- Kurulum `.myge` dosyalarını Windows'a tanıtır: Gezgin'de "MYG Electrical projesi" türü ve program simgesiyle
  görünür, çift tıklayınca programda açılır. Kayıt kullanıcıya özeldir (yönetici izni gerekmez), program her
  açılışta denetler, kaldırınca silinir. Daha önce "Birlikte aç" ile başka bir program "her zaman" seçildiyse
  Windows o seçimi korur: dosyaya sağ tıklayın → Birlikte aç → MYG Electrical → "Her zaman".
- Her kayıtta önceki sürüm `<dosya>.myge.bak` olarak saklanır. Kayıt herhangi bir nedenle yarım kalırsa
  mevcut dosya değişmez.
- Açılışta onarılan sorunlar (ör. eksik resim) bir liste halinde gösterilir.
- **Son açılanlar:** Dosya → Son açılanlar (son 10 proje; dosya taşındıysa listeden kaldırmayı sorar).
- **Otomatik kurtarma:** kaydedilmemiş değişiklik varsa program 3 dakikada bir ayrı bir kurtarma kopyası yazar
  (`%AppData%\MYG.Electrical\Kurtarma`; asıl dosyanıza dokunmaz). Elektrik kesilir ya da program çökerse sonraki
  açılışta sorar: **Evet** kurtarılan çalışmayı açar (asıl dosya yoluyla, kaydedilmemiş olarak; kontrol edip Ctrl+S),
  **Hayır** kopyayı siler, **İptal** bir sonraki açılışa bırakır. Normal kapanışta ve kayıtta kopya silinir.
  Aralık `settings.json` içinde `AutosaveMinutes` (0 = kapalı).

## 9. PDF çıktısı

- **Dosya → Tüm projeyi PDF'e aktar** (Ctrl+Shift+P) veya **Aktif sayfayı PDF'e aktar**.
- Çıktı vektöreldir, sayfalar gerçek ölçüsünde (A4–A1) ve kapak/antetle birlikte basılır.
- Varsayılan olarak siyah-beyazdır (EPLAN çıktısı gibi); renkli için Dosya → PDF'i siyah-beyaz aktar işaretini kaldırın.
- Sayfa sınırının dışına taşan nesneler için uyarı verilir.
- **Rapor sayfaları** (Dosya → "PDF'in sonuna rapor sayfaları ekle", varsayılan açık): tüm proje aktarılırken sona
  EPLAN'daki değerlendirme sayfaları gibi **A4 dikey** eklenir: **İçindekiler** (bütün sayfalar, raporlar dahil), **Malzeme listesi**,
  **Klemens planı**, **Kablo planı** (kablo varsa), **PLC G/Ç listesi**. Proje çerçevesi ve anteniyle basılır (dar
  sayfada antet yazıları hücrelerine sığdırılır); uzun tablolar sayfalara bölünür ("Klemens planı (1/2)"), sütun başlıkları her sayfada
  tekrarlanır, boş rapor sayfa üretmez. Tablolardaki /9.1 gibi konumlara dokununca o şema sayfası açılır. Projeye sayfa
  eklenmez; yalnız PDF'te vardır. Aktif sayfa aktarımında eklenmez.
- **Yer imleri:** PDF okuyucunun kenar çubuğunda sayfa listesi ("3 — Motorlar") açılır; tablette sayfalar arasında hızlı gezinme.
- **Tıklanabilir çapraz referanslar:** kontak aynası, bobin konumu ve sayfa bağlantılarındaki /5.3 gibi yazılara
  dokununca o sayfa açılır (arıza ararken kontaktörden bobinine, sayfa bağlantısından karşı sayfaya). Yalnız aktif
  sayfa aktarıldığında başka sayfaya giden bağlantılar konmaz.

## 10. Sorun giderme

- **Loglar:** Araçlar → Log klasörünü aç (`%LocalAppData%\MYG.Electrical\logs`).
- **Hata bildirimi ve öneriler:** Yardım → Hata bildir / öneri (GitHub Issues). Mümkünse son log dosyasını ekleyin.
