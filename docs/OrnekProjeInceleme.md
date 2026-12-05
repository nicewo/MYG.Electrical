# Örnek proje incelemesi — Düz hat sırlama makinesi (EPLAN çıktısı)

Bu belge, firmanın EPLAN ile çizdiği gerçek bir makine projesinin (porselen fabrikası için **düz hat sırlama
makinesi**, 19 sayfa) PDF çıktısının ayrıntılı incelemesidir. Amaç: projelerin genelde nasıl çizildiğini
(kapak, sayfa düzeni, antet, semboller, cihaz tanımları, kablo adları, çapraz referanslar) kayıt altına almak
ve MYG Electrical'ın bu çizim alışkanlığını ne kadar karşıladığını, neyin eksik olduğunu çıkarmak.

> Müşteri adı, kişi adları, adres ve telefon bu belgeye bilerek yazılmadı (repo herkese açık). Teknik
> içerik (cihazlar, sipariş kodları, numaralandırma, ölçüler) olduğu gibi aktarıldı.

---

## 1. Genel bilgiler

| Özellik | Değer |
|---|---|
| Kaynak | EPLAN baskı görevi → "Microsoft Print to PDF" (PDF başlığı: *EPLAN baskı görevi*) |
| Sayfa boyu | A4 yatay (297 × 210 mm), 19 sayfa |
| İçerik | Tamamen vektör; metin seçilebilir; tek gömülü yazı tipi (sans-serif, Tahoma/Verdana benzeri) |
| Renk | Siyah-beyaz; renk yok |
| Proje no | `AP_2026_09-23` (her antette yazar) |
| Belge/form no | `F26_001` (kapakta sağ üstte) |
| Oluşturma / düzenleme | 23.09.2026 / 25.09.2026 (kapak); antetlerde sayfa bazlı tarih (24.09 / 25.09) |
| Düzenleyen | `USER` (EPLAN kullanıcı adı olduğu gibi kalmış) |
| Ana marka | VEICHI (PLC, modüller, inverterler, HMI) |

### Sayfa listesi

| Sayfa | Antet başlığı | İçerik |
|---|---|---|
| 1 | KAPAK | Logo, firma bilgisi, müşteri/proje bilgileri, tarihler, sayfa sayısı |
| 2 | GİRİŞ GÜÇ | Ana şalter -Q1 (3P 250A), R/S/T/N/PE baraları, klima, priz, pano lambası, voltmetreler, 24 VDC güç kaynağı, kumanda fazı KMD |
| 3 | SSR | 2 ısıtıcı grubu: kompakt şalter → ampermetreler → SSR → kontaktör → buat → 10 ısıtıcı grubu (-E1…-E10), 2 multimetre (Modbus) |
| 4–9 | İNVERTER … İNVERTER 6 | 16 adet VEICHI AC10 inverter (sayfada 2–3 adet), her biri sigorta + motor + klemens + haberleşme |
| 10 | CPU PLC | VEICHI VH210 CPU: acil stoplar, start/stop, kule lambası, siren, buzzer rölesi, Ethernet |
| 11–15 | MODUL 1 … MODUL 5 | VH-0808ETN G/Ç modülleri: arıza/çalışıyor sinyalleri, sensörler, röle sürüşleri, yedekler |
| 16 | DTC | 2 Delta DTC sıcaklık kontrol cihazı + J tipi termokupl |
| 17 | RÖLE ÇIKIŞLAR | Rölelerin kontakları ile SSR/kontaktör bobinleri ve selenoid valfler |
| 18 | YEDEK RÖLE ÇIKIŞLAR | 8 yedek rölenin 2'şer kontağı → çıkış klemensleri |
| 19 | HMI | VEICHI VI20-101S-FE: besleme, COM1/COM2 (RS485), Ethernet |

**Akış mantığı:** güç girişi → güç yükleri (ısıtıcılar) → motor sürücüleri → PLC CPU → G/Ç modülleri →
ölçü/kontrol cihazları → röle çıkışları → yedekler → HMI. Yani *önce enerji, sonra kumanda, en sonda
haberleşme*. İçindekiler, klemens planı, kablo listesi, malzeme listesi gibi rapor sayfaları **yok**; proje
yalnızca devre şemasından oluşuyor.

---

## 2. Sayfa çerçevesi ve antet

### 2.1 Kolon şeridi

- Sayfanın en üstünde, **tam sayfa genişliğinde** (kenar boşluğu/cilt payı yok) 10 kolon: `0 … 9`, her biri
  ≈ 29,7 mm. Kolon numaraları küçük (~1,6 mm) ve hücre ortasında.
- Kolon numarası çapraz referansların ikinci kısmıdır: `/3.1` = sayfa 3, kolon 1.
- Satır (A–F) şeridi **yok**; sol/sağ dikey şerit yok.
- Ayrı bir çizim çerçevesi yok; çizim alanı kolon şeridinden antete kadar.

### 2.2 Sayfa köşeleri

- Sol altta (antetin hemen üstü) **önceki sayfa numarası**, sağ altta **sonraki sayfa numarası** küçük yazıyla
  (ör. sayfa 2'de solda `1`, sağda `3`). Kapakta sadece sağda `2` var.

### 2.3 Antet (tüm sayfalarda aynı, ≈ 14 mm yüksek, tam genişlik)

Soldan sağa hücreler:

1. **Revizyon tablosu** (3 sütun × 3 boş satır): başlıkları en altta — `Değişiklik | Tarih | İsim`. Satırlar boş.
2. **Tarih / Düzenleyen / Kontrol eden / Orijin** (4 satır, etiket + değer): `Tarih 25.09.2026`,
   `Düzenleyen USER`, `Kontrol eden` (boş), `Orijin` (boş).
3. **Proje açıklaması** (büyük hücre, ortada): `DÜZ HAT SIRLAMA`; altında küçük `Değiştirildi | Şununla değiştirildi`.
4. **Firma adı** (2 satır): firmanın tam ticari unvanı.
5. **Sayfa açıklaması** (sayfa başlığı): `KAPAK`, `GİRİŞ GÜÇ`, `SSR`, `İNVERTER 2`, `MODUL 1`, `HMI` …
6. Boş bir hücre + **proje numarası** `AP_2026_09-23`.
7. **Yapı tanımları**: `=` (tesis/fonksiyon) ve `+` (yer/konum) satırları — bu projede ikisi de boş.
8. **Sayfa**: üst satırda `Sayfa 2`, alt satırda `Sayfa 2 / 19`.

Antette etiketler küçük (~1,6 mm), değerler biraz büyük (~1,9–2,6 mm); sayfa açıklaması ve proje açıklaması en
büyük değerler.

### 2.4 MYG Electrical ile karşılaştırma

| Konu | Örnek proje | MYG Electrical (bugün) |
|---|---|---|
| Kolon sayısı | 10 (0–9), tam genişlik | 10 (0–9), çerçeve içinde, 20 mm cilt payı |
| Antet yüksekliği | ≈ 14 mm, tek blok | 24 mm |
| Revizyon tablosu | Var (Değişiklik/Tarih/İsim, 3 satır) | Yok (tek "Rev." alanı) |
| Düzenleyen / Kontrol eden / Orijin | Var | Hazırlayan / Kontrol var; Orijin yok |
| `=` / `+` yapı tanımları | Var (boş) | Yok |
| Sayfa "n / toplam" | Var | Var |
| Önceki/sonraki sayfa numarası | Var | Yok |
| Firma çok satırlı unvan | Var | Tek satır |

---

## 3. Kapak sayfası

Yukarıdan aşağı:

1. Kolon şeridi (0–9) kapakta da var; sağ üstte belge no **`F26_001`**.
2. **Kalın yatay şerit** (≈ 3 mm siyah bant).
3. Solda **firma logosu** (renkli, yuvarlak devre izli logo), sağında firma unvanı (büyük), altında adres
   satırları: mahalle/cadde, posta kodu + ilçe/il, `Tel.`
4. İkinci kalın yatay şerit.
5. **Gölgeli bilgi kutusu** (sağ ve alt kenarında kalın gölge çizgisi), üç bölüm:
   - Üst: `Şirket / Müşteri`, `Proje açıklaması`, `Proje numarası` — büyük yazı (≈ 4 mm).
   - Orta: `Proje adı`, `Marka`, (boşluk) `Kurulum yeri`, `Proje sorumlusu` — orta yazı.
   - Alt: `Oluşturuldu`, `Düzenlenme tarihi`, ortada `(kısaltma)`, sağda `Sayfa sayısı 19`.
6. Altta üçüncü kalın şerit ve normal antet (sayfa açıklaması `KAPAK`).

Kapak alanları (EPLAN proje özelliklerinden): Şirket/Müşteri, Proje açıklaması, Proje numarası, Proje adı,
Marka, Kurulum yeri, Proje sorumlusu, Oluşturma tarihi, Düzenlenme tarihi, Kısaltma, Sayfa sayısı, firma
adresi ve telefonu, belge no.

**MYG Electrical:** kapak şablonu + bilgi alanları var (logo, firma, başlık, proje, makine, proje no, müşteri,
hazırlayan, kontrol, tarih, revizyon, sayfa sayısı). **Eksik alanlar:** marka, kurulum yeri, proje sorumlusu
(hazırlayandan ayrı), oluşturma ve düzenlenme tarihi (ayrı ayrı), kısaltma, firma adresi/telefonu, belge/form
no. Gölgeli kutu ve kalın bantlar mevcut çizim araçlarıyla (dolu dikdörtgen) yapılabilir.

---

## 4. Çizim düzeni

- **Baralar sayfanın üstünde yatay:** R, S, T, N (güç sayfaları); +24VDC ve 0VDC (kumanda sayfaları).
  Sayfanın solundan **gelen** ve sağından **giden** sayfa bağlantı okları ile sayfadan sayfaya aktarılır.
  Ek baralar: `KMD` (kumanda fazı, -F3 sonrası), `RESET` (inverter reset hattı), `COM1± / COM2±` (RS485),
  `ETHERNET`.
- Alt kenarda da bara: sayfa 2'de N ve PE, kumanda sayfalarında +24VDC/0VDC'nin dönüşü.
- **Akım yolları dikey**, cihazlar yukarıdan aşağı: koruma → ölçü → anahtarlama → yük. Bir cihaz bir kolona
  oturur; inverter sayfalarında 3 cihaz için ≈ 3 kolon aralık.
- **T bağlantıları EPLAN tarzı** çapraz kısa çizgiyle (köşe pahı): baradan inen hat köşede 45° kısa çizgiyle
  birleşir; nokta yok.
- **Çizgi kalınlığı:** iletkenlerin çoğu ince; bazı iletkenler kalın çizilmiş (kesit/önem farkı, ör. ana
  besleme kolları, bazı motor ve sinyal hatları) — kalınlık tutarlı bir kurala bağlı görünmüyor.

---

## 5. Cihaz tanımları (BMK) ve etiketleri

### 5.1 Etiket yapısı

Cihaz etiketi sembolün **solunda, sağa hizalı**, 3–4 satır:

```
      -F1          ← tanım (≈ 2,5 mm, normal kalınlık)
    1PC16          ← teknik değer / işlev (≈ 1,8 mm)
  SIEMENS          ← üretici
5SL6116-7YA        ← sipariş/model numarası
```

Örnekler: `-Q1 / 3P250A / SIEMENS / 3VM1225-3ED32-`, `-K1 / /17.2 / SIEMENS / 3RT2047-1AP00` (bobin konumu
tanımın hemen altında), `-M1 / GRUP 1 FAN 1` (motorlarda işlev metni), `-H1 / 220 VAC / LAMBA`,
`-V2 / GWEST / VOLTMETER`.

Kara kutularda (inverter, PLC, multimetre, DTC, HMI) etiket **kutunun sol üst köşesinin dışında**:
`DRV1 / VEICHI / AC10-T/S2-R75G-B-E`, `CPU / VH210-0808TN`, `MDL1 / VH-0808ETN`, `MMT1 / EMM-04CS`,
`DTC1 / DTC1000V`, `-HMI / VEICHI / VI20-101S-FE`. Kutunun içinde dikey (90° döndürülmüş) büyük ürün adı:
`VEICHI AC10`, `VEICHI VH210`, `VEICHI 0808ETN`, `DELTA DTC`, kutu ortasında `ENTES MULTIMETER`.

### 5.2 Kullanılan tanım önekleri

| Önek | Anlam | Örnekler | Not |
|---|---|---|---|
| -Q | Ana şalter / kompakt şalter (MCCB) | -Q1 3P250A, -Q2, -Q3 (3VM1080) | |
| -F | Otomatik sigorta (1P C16) | -F1 … -F20 | **-F9 yok** (numara atlanmış) |
| -X | Priz / klemens | -X1 (priz), -XG1M, -XG1M1, -XG2M, -XG2M1, -XG3, -XIN, -XIN1, -XOUT, -XSNYL, -XTRM | Klemens adları işlevden: G1M = Grup 1 Motor, SNYL = sinyal (kule), TRM = termokupl |
| -V | Güç kaynağı ve voltmetre | -V1 (Allen-Bradley 1606-XLB), -V2…-V4 (voltmetre) | EPLAN/IEC 81346'da güç kaynağı genelde -T/-G, ölçü aleti -P |
| -H | Lamba, kule lambası | -H1 (pano lambası), -H2 (kule: kırmızı, sarı, yeşil, siren) | Kule tek cihaz, 4 parça; hepsi -H2 |
| -K | Kontaktör | -K1, -K2 (3RT2047) | |
| -SSR | Katı hal rölesi | -SSR1, -SSR2 (Gefran GRS-H90A) | Özel önek (IEC: -K / -T) |
| -AM | Ampermetre | -AM1 … -AM6 (Entes A30.MN) | IEC: -P |
| -E | Isıtıcı | -E1 … -E10 (her biri 3 eleman) | |
| -B | Buat (bağlantı kutusu) **ve** sensör | -B1/-B2 GRUP 1/2 BUAT, -B3…-B5 Sick GRTE18S | Aynı önek iki farklı cihaz türü için |
| -M | Motor | -M1 … -M16 | İşlev metniyle (GRUP 1 FAN 1, ZİNCİR MOTORU, TURNET 1…) |
| DRV | İnverter | DRV1 … DRV16 | **Tire yok** |
| CPU / MDL | PLC CPU / G/Ç modülü | CPU, MDL1 … MDL5 | Tire yok |
| MMT | Multimetre | MMT1, MMT2 | Tire yok |
| DTC | Sıcaklık kontrol cihazı | DTC1, DTC2 | Tire yok |
| -HMI | Operatör paneli | -HMI | Tire var |
| -TRM | Termokupl | -TRM1, -TRM2 (J tipi) | |
| -S | Buton / acil stop | -S1…-S4 acil stop (XB4BS8442), -S5 start, -S6 stop | |
| -R | Ara röle | -R1 … -R13 (WAGO 788-312) | IEC: -K |
| -G | Kuplaj (SSR) rölesi | -G1, -G2 (MURR 52520) | |
| -Y | Selenoid valf | -Y16, -Y17 | Tanım PLC adresine benziyor (Y16/Y17 PLC çıkışlarıyla karışabilir) |
| -KLIMA | Pano kliması | -KLIMA1 (Plastim PAD1100.01) | Serbest önek |

**Kural:** tanım biçimi `-{önek}{sıra}`; numaralar proje genelinde, sayfa numarası içermiyor (EPLAN'daki
"tanım/sayfa" biçimi kullanılmamış). Kara kutularda tire düşmüş — muhtemelen kutu tanımı serbest metin olarak
yazılmış.

### 5.3 MYG Electrical ile karşılaştırma

- Etiket 4 satır (tanım + işlev/değer + üretici + model): **kısmen var.** Tanım ve işlev metni yazılıyor;
  marka/model/sipariş no satırları köşe etiketinde otomatik, diğer cihazlarda *Marka / model / sipariş no yaz*
  ile açılıyor. Örnekteki gibi **tüm cihazlarda varsayılan açık** olması için proje ayarı gerekir.
- "Teknik değer" satırı (1PC16, 3P250A, 220 VAC): cihaz kaydında ayrı alan **yok** — işlev metni (Açıklama)
  olarak yazılabilir; ayrı "teknik veri" alanı eklemek uygun.
- Etiketin konumu (sembolün solunda, sağa hizalı): **var** (Etiket konumu: Sol). Örnekte varsayılan sol.
- Kara kutu etiketi köşede: **var** (kutu içinde; örnekte kutunun dışında, üstünde-solunda). Seçenek olarak
  "kutunun dışında sol üst" eklenebilir.
- Kutu içinde 90° döndürülmüş ürün adı: **var** (metin döndürme 0/90/180/270).
- Tire olmadan tanım (DRV1): tanım biçimi `{prefix}{n}` yapılarak **mümkün**.
- Parça referansları aynı tanımda (-H2 kule ×4, -R6 ×2 kontak): **var** (çok parçalı cihaz).

---

## 6. Semboller

Tüm semboller IEC 60617 / EPLAN IEC kütüphanesi görünümünde; çizgiler ince, uç noktaları küçük daire.

### 6.1 Güç ve koruma

| Sembol | Görünüm | MYG Electrical karşılığı |
|---|---|---|
| Kompakt şalter 3P (-Q1, -Q2) | 3 kontak, her kutupta termik (zikzak) + manyetik işaret, üstte ×, kesikli mekanik bağlantı | `iec.mcb` / `iec.mpcb.3p` yakın; **ayrı MCCB sembolü yok** |
| Otomatik sigorta 1P (-F) | Eğik dikdörtgen (sigorta gövdesi) + üstte kısa eğik anahtar çizgisi, 1–2 uçları | `iec.mcb.1p` (görünüm farklı) |
| Güç kaynağı (-V1) | Kare içinde köşegen, solda ~, sağda = ; L, N, +, − uçları | `iec.psu.24vdc` |
| Voltmetre / ampermetre | Daire içinde V / A, x1–x2 | `iec.voltmeter`, `iec.ammeter` |
| Lamba (-H1) | Uzun oval içinde × | `iec.lamp` (daire) |
| Priz (-X1) | Kesikli kutu içinde L, N, PE yuvaları | `iec.socket` |
| Klima (-KLIMA1) | Motor dairesi "M 1~" + altında fan dairesi | `iec.motor.1ph` + `iec.fan.1ph` |

### 6.2 Anahtarlama

| Sembol | Görünüm | Karşılık |
|---|---|---|
| SSR güç kontakları (-SSR1) | 3 kutup, her kontakta yarım daire (yarı iletken) işareti, 1–2 | `iec.relay.ssr` (tek sembol); **ayrı SSR güç kontağı yok** |
| Kontaktör ana kontakları (-K1) | 3 kutup, uçlarda yarım daire (ark söndürme), kesikli mekanik bağlantı, 1–6 | `iec.contactor.3p` |
| SSR bobini (-SSR1, sayfa 17) | **Kalın dolu çift çubuk** (yatay kalın dikdörtgen), A1–A2 | **Yok** |
| Kontaktör bobini (-K1) | Dikdörtgen, solunda küçük **×'li kare** | `iec.coil` (× işaretsiz) |
| Kuplaj rölesi bobini (-G1 MURR) | Dikdörtgen, solunda küçük bölmeli kare | **Yok** (varyant) |
| Ara röle bobini (-R1 WAGO) | Düz dikdörtgen A1–A2 (A2 üstte!) | `iec.coil` |
| Kontaklar (sayfa 17–18) | NO kontak, tanım solda, kontak numaraları 11/14, 13/14, 21/24 | `iec.contact.no` |

Not: rölelerde **A2 üstte, A1 altta** çizilmiş (+24V altta, PLC çıkışı üstte). Kontak numaraları rölenin
modeline göre: WAGO 788-312 → 11-14 / 21-24, MURR → 13-14.

### 6.3 Kumanda ve saha

| Sembol | Görünüm | Karşılık |
|---|---|---|
| Acil stop (-S1…-S4) | NC/NO kontak + mantar başlık (yarım daire) + dairede ok (kilitli/çevirmeli açma) | `iec.estop` |
| Buton (-S5/-S6) | Kontak + düz itme başlığı, 3-4 (NO), 11-12 (NC) | `iec.pushbutton.no/nc` |
| Kule lambası (-H2) | Daire içinde × + sağda küçük ok (yanıp sönen) | `iec.lamp` |
| Siren (-H2) | Korna (üçgen) | `iec.horn` |
| Optik sensör (-B3) | Kutu içinde PNP sembolü, solunda dalga işaretleri, 1(+) 3(−) 4(çıkış) | `iec.sensor.photo` |
| Termokupl (-TRM1) | İki tel birleşik ucu (nokta), +/− işaretli, "J TYPE" | `iec.thermocouple` |
| Selenoid valf (-Y16) | Bobin dikdörtgeni + sağında kesikli bağlantıyla **valf (iki üçgen)** | `iec.valve.solenoid` (valf simgesi kontrol edilmeli) |
| Isıtıcı (-E1) | 3 küçük dikey dikdörtgen (yan yana), x1–x2 | `iec.heater` / `iec.heater.3ph` |
| Motor (-M) | Daire "M 3~", U1 V1 W1 + PE (gövde) | `iec.motor.3ph.pe` |

### 6.4 Kara kutular (cihaz tasarımı)

| Cihaz | Görünüm |
|---|---|
| VEICHI AC10 inverter | Uzun dikey kutu; üstte R/L S T/N, altta U V W; sağ kenarda kumanda uçları TC TB TA, Y 24V GND 10V AI AO A+ B- X1–X4; kutu içinde dikey "VEICHI AC10" |
| VEICHI VH210 CPU | Geniş yatay kutu (≈ sayfa genişliği); üst kenarda A B +24V 0V X0–X7 SS, alt kenarda ETHERNET GND RX TX PE Y0–Y7 COM; her giriş/çıkışın **işlevi kutu içinde, pinin altında, büyük harf, çok satır** (PANO ACİL STOP, KULE KIRMIZI…) |
| VH-0808ETN modül | Aynı yapı, üstte A1–A9 (+24V), altta B1–B9 (COM) |
| ENTES multimetre | Yatay kutu, üstte N V3 V2 V1 R1 R1 R2 R2 A1 A2, altta K1 L1 K2 L2 K3 L3 B(-) A(+) |
| Delta DTC | Dikey kutu, sağda 1–9, altta 0V 24V − + |
| HMI | Büyük boş kutu, alt kenarda − + 1–9 A+ B- ETHERNET |

**MYG Electrical:** hepsi "Seçimden cihaz oluştur" ile çizilebilir (kutu, pin önayarları, pin adı +
açıklama, döndürülmüş metin, köşe etiketi). Eksik: PLC pin açıklamasının **kutu içinde pin altında çok
satırlı** yazılması varsayılan değil (pin metni konumu elle ayarlanıyor; son ayar varsayılan oluyor).

---

## 7. Kablolar ve kablo adları

### 7.1 Kablo işareti

- Her iletkenin üzerinde **eğik kısa çizgi (tick)** ve yanında küçük (≈ 1,3 mm) kablo adı.
- Ad **numara değil, sinyal/potansiyel adı**:
  - Baralar ve beslemeler: `R`, `S`, `T`, `N`, `PE`, `KMD`, `+24VDC`, `-0VDC`, `F2`, `F4` (sigorta çıkışı).
  - PLC sinyalleri: giriş/çıkış adresi — `X0`, `X10`, `Y5`, `Y40`.
  - Güç bölümü: `{cihaz}{faz}` — `Q2L1`, `SSR1-L1`, `K1-L1`, `G1L1`, `G1K1` (grup 1 ölçü), `M1-U`, `M1-V`, `M1-W`.
  - Röle çıkışları: `{röle}-NO`, `R6-NO-1`, `R6-NO-2`.
  - Çıkış klemensleri: `Y50+`, `Y50F`.
- **Damar rengi** ayrı satır/işaretle: motor kablolarında `KAHVE`, `SİYAH`, `GRİ`, toprakta `S-Y` (sarı-yeşil);
  kule lambası kablolarında `KIRMIZI`, `SARI`, `YESİL`, `GRİ`; termokuplda `MAVİ`, `KAHVE`.

### 7.2 Çok damarlı kablolar

- `16x1.5mm KUMANDA`, `4x1.5mm`: kabloyu kesen **yatay çizgi + solunda kablo adı**, kesişimlerde damar
  numaraları (1, 2, 3 …). Kablonun hangi iletkenleri taşıdığı bu çizgiyle gösteriliyor.

### 7.3 MYG Electrical ile karşılaştırma

| Konu | Durum |
|---|---|
| Tick + küçük kablo adı | **Var** (EPLAN görünümü) |
| Kablo adına elle sinyal adı yazmak (M1-U, Q2L1) | **Var** (çift tıkla yerinde düzenleme) |
| Potansiyel adından otomatik ad (R, +24VDC) | **Kısmen** — kablo etiketi şablonunda `Potansiyel` parçası var; numaralandırma biçiminde (`{n}`, `{page}`) potansiyel adı yok |
| PLC adresinden otomatik ad (X10, Y40) | **Yok** — kablonun bağlı olduğu PLC pin adından ad üretme eklenebilir |
| `{cihaz}-{uç}` biçiminde otomatik ad (M1-U, K1-L1) | **Kısmen** — etiket şablonunda Kaynak cihaz + Kaynak uç ile yazılabilir; numaralandırmaya bağlanmalı |
| Damar rengi | **Var** (kablo bilgisi: renk) |
| Çok damarlı kablo nesnesi (16x1.5mm) | **Yok** (yol haritasında) |

---

## 8. Sayfa bağlantıları ve kesme noktaları

- **Yatay (bara) bağlantı:** dolu üçgen ok + ad (≈ 2,5 mm) + küçük `/ sayfa.kolon` (≈ 1,8 mm):
  `R / 3.0`, `KMD / 3.0`, `+24VDC / 4.0`. Gelen bağlantı sol kenarda, giden sağ kenarda; ok hep sağa bakıyor.
  Hedef yoksa `PE /` gibi boş kalmış.
- **Dikey sinyal kesme noktası** (modül sayfaları): pinden yukarı/aşağı ok, okun ucunda ad, adın üstünde/altında
  küçük hedef konumu: inverter sayfasında `X10 / 11.1` (yatay ok), modül sayfasında `4.2` üstte, `X10` altta.
  Sinyal adı = PLC adresi.
- **Sonlu ok:** `ETHERNET` (19.0), `RESET` — tek yönlü ok + ad + konum.

**MYG Electrical:** dolu ok + "AD / sayfa.kolon" **var** (EPLAN sayfa bağlantısı). Dikey yerleşim (döndürme)
**var**; adın üstünde konum yazan dikey kesme noktası biçimi **farklı** (bizde ad ile konum aynı satırda).

---

## 9. Çapraz referanslar ve kontak aynası

- **Kontakta:** tanımın hemen altında bobinin yeri: `-G1 /14.1`, `-R1 /10.8`. SSR ve kontaktör ana kontaklarında
  da `-SSR1 /17.1`, `-K1 /17.2`.
- **Bobinde (yolun altında, metin + mini kontak):** bobinin bulunduğu akım yolunun altında, her kontak için
  `13 ⌐╱ 14 /17.1` biçiminde küçük kontak simgesi + uç numaraları + kontağın konumu. Çok kutuplu cihazda her kutup
  bir satır: SSR → `1 ▷ 2 /3.1` ×3; kontaktör → `1–2`, `3–4`, `5–6 /3.1`. İki kontaklı rölede iki satır
  (`11–14 /18.1`, `21–24 /18.1`).
- **Kule lambası** gibi çok parçalı cihazda parçaların konumları alt alta: `-H2 /10.3 /10.4 /10.5`.

**MYG Electrical:** kontakta `/sayfa.kolon` **var**; bobinde mini kontak resimli ayna **var** (artık bobin
etiketinin altında). Örnekteki gibi **akım yolunun altında** (sayfa altında) gösterme seçeneği önceki sürümde
vardı; ikisi arasında seçim ayarı eklenebilir.

---

## 10. Yapı kutuları ve klemensler

- **Kesikli dikdörtgen (yapı kutusu):** sahadaki cihazları gruplar — saha acil stopları (-S2…-S4), sensörler
  (-B3…-B5), termokupllar, selenoid valfler, 10 ısıtıcı grubu (noktalı). Kutunun içinde/yanında yer adı
  yazılmamış (yer tanımı `+` kullanılmamış).
- **Buat (bağlantı kutusu):** noktalı-çizgili (o—o—o) çerçeve, içinde klemens daireleri; `-B1 GRUP 1 BUAT`.
  İnverter sayfalarında `GRUP 1 BUAT` boydan boya noktalı bant olarak çizilmiş, içinde `-XG1M1` klemensleri.
- **Klemensler:** küçük daire + numara; klemens bloğu tanımı yalnız soldaki ilk klemensin solunda (`-XIN X1`,
  sonra `X2`, `X3`). Klemens numaraları **sinyal adı** olabiliyor (`X43`, `Y45`, `Y50+`, `K`, `S`, `Y`, `B`)
  ya da sıra (`1 … 15`, `U V W PE`).

**MYG Electrical:** klemens bloğu, sıradaki numara, köprü, ilk klemenste blok adı **var**; klemens
numarasına metin yazmak **var**. Noktalı çizgi tipi ve "buat" (kutu + içinde klemens) nesnesi **yok**;
kesikli kutu var.

---

## 11. Ölçülen yazı boyları (PDF'ten)

| Metin | Yükseklik (yaklaşık) | MYG Electrical varsayılanı |
|---|---|---|
| Cihaz tanımı (-F1) | 2,5 mm | 3 mm |
| Etiket alt satırları (1PC16, SIEMENS, model) | 1,8 mm | 2,5 mm (açıklama) |
| Pin numaraları (1, 2, x1, A1) | 1,8 mm | 2 mm |
| Kablo adı (tick yanında) | 1,3 mm | 2,2 mm |
| Sayfa bağlantısı adı (R, KMD) | 2,5 mm | 2,5 mm |
| Sayfa bağlantısı konumu (/ 3.0) | 1,8 mm | 2,5 mm |
| Kolon numaraları | 1,6 mm | 2,4 mm |
| PLC G/Ç açıklamaları (kutu içi) | 2,5 mm | pin açıklaması ayarlanabilir |

Bu değerler *Proje özellikleri → Yazı* bölümünden ayarlanabiliyor; bu projeye göre bir "Firma standardı"
yazı boyu ön ayarı eklenebilir.

---

## 12. Projede gözlenen tutarsızlıklar (DRC için örnek)

Bu liste projeyi kötülemek için değil, MYG Electrical'ın denetim kurallarının neleri yakalaması gerektiğini
göstermek için:

1. **Aynı tanım farklı cihazlarda:** -H2 dört ayrı ürün (3 lamba + siren) — kule tek cihazsa doğru, değilse
   çakışma. -B öneki hem buat hem sensör için.
2. **Numara atlama:** -F9 yok (F8'den F10'a).
3. **Hedefsiz sayfa bağlantısı:** `PE /`, sayfa 9'da `R /`, `S /`, `T /`, sayfa 18'de `KMD /`, sayfa 19'da
   `+24VDC /`, `ETHERNET /`, `COM2± /`.
4. **Ad yazım hataları:** `SSR-L3` (SSR1-L3 olmalı), `G2L3` iki farklı iletkende, `-24VDC` (sayfa 4),
   `+0VDC` (sayfa 14), `-0VDC` ile `0VDC` karışık kullanım.
5. **Kesik sipariş numarası:** `3VM1225-3ED32-`, `3VM1080-3ED32-` (sonu eksik).
6. **Tanım biçimi karışık:** `DRV1`, `CPU`, `MDL1`, `MMT1`, `DTC1` tiresiz; diğerleri tireli.
7. **Valf tanımı PLC adresiyle aynı:** -Y16 / -Y17 ↔ PLC çıkışı Y16 / Y17.
8. **Antet:** Kontrol eden, Orijin, revizyon tablosu, `=` ve `+` boş; düzenleyen `USER`.

MYG Electrical DRC'de karşılığı: TAG-01 (aynı tanım), hedefsiz sayfa bağlantısı ve potansiyel adı
tutarsızlığı kuralları var/kısmen var. **Eklenebilecekler:** numara atlama uyarısı, sipariş numarası eksik/kesik
uyarısı, benzer potansiyel adları (`-0VDC` / `0VDC` / `+0VDC`) uyarısı, tanım biçimi tutarlılığı.

---

## 13. Sonuç: MYG Electrical için öncelikli işler

> Durum (05.12.2026): 1, 2, 4 ve 8. maddeler yapıldı — EPLAN çerçeve/antet, EPLAN kapak şablonu ve yeni proje
> bilgileri, EPLAN etiketi (solda, üretici/model/sipariş ayrı satır), EPLAN yazı ölçüleri, varsayılan siyah-beyaz PDF.

Örnek projeyi MYG Electrical'da aynı görünümle çizebilmek için, öncelik sırasıyla:

1. **EPLAN tarzı antet şablonu** — ≈ 14 mm yükseklik, revizyon tablosu (Değişiklik/Tarih/İsim, 3 satır),
   Tarih/Düzenleyen/Kontrol eden/Orijin, proje açıklaması, çok satırlı firma unvanı, sayfa açıklaması, proje no,
   `=` / `+`, "Sayfa n" ve "n / toplam"; köşelerde önceki/sonraki sayfa numarası; cilt payısız tam genişlik
   kolon şeridi seçeneği.
2. **Kapak alanları** — marka, kurulum yeri, proje sorumlusu, oluşturma ve düzenlenme tarihi, kısaltma, firma
   adresi/telefonu, belge no; örnekteki kapak düzenini hazır kapak şablonu olarak eklemek.
3. **Kablo adlandırma kuralları** — numara yerine: potansiyel adı (R, +24VDC), PLC adresi (X10, Y40),
   `{cihaz}-{uç}` (M1-U, K1-L1). Bağlanan pin/potansiyelden otomatik.
4. **Etiket satırları** — teknik değer alanı (1PC16, 3P250A) ve proje genelinde "marka/model/sipariş no her
   cihazda yaz" ayarı; etiketin varsayılan konumu sol.
5. **Çok damarlı kablo nesnesi** — `16x1.5mm KUMANDA` çizgisi, damar numaraları, kablo listesi raporuna bağlı.
6. **Sembol eklemeleri** — kompakt şalter (MCCB, termik-manyetik), SSR bobini (kalın çubuk), SSR güç kontağı
   (yarı iletken işaretli), kontaktör bobini (×'li kare işaretli), kuplaj rölesi bobini, valf simgeli selenoid,
   EPLAN tarzı 1P otomatik sigorta görünümü, oval lamba.
7. **Buat / noktalı çizgi** — noktalı ve nokta-çizgi çizgi tipleri, içinde klemens olan bağlantı kutusu nesnesi.
8. **Firma yazı boyu ön ayarı** — bölüm 11'deki ölçüler (tanım 2,5; alt satır 1,8; kablo adı 1,3; pin 1,8).
9. **Kontak aynası konumu seçeneği** — bobin etiketinin altında (şimdiki) / akım yolunun altında (örnekteki).
10. **DRC eklemeleri** — bölüm 12'deki tutarsızlık türleri.
