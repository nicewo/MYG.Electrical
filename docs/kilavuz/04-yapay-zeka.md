# Yapay zekâ

## Yapay zekâ ile proje (makine tarifi)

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
