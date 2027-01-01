# Kablolama

## Otomatik kablolama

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

**Kablo eki görünümü:** **Görünüm → Kablo eki görünümü** ile **Dolu nokta** (T ve çapraz eklerde nokta) ya da
**Y bağlantı** (T ekte eğik dal çizgisi) seçin. Seçim bütün projeye uygulanır.

## Potansiyeller, sayfa bağlantıları, kablo numaraları

- **Ekle → Potansiyel** (L1, L2, L3, N, PE, +24V, 0V, diğer): hattın başına koyun. Ad ve tür bağlı kablolara geçer;
  kablolar türün rengiyle çizilir. Sigorta/klemens ve kontaklardan geçer, bobin ve yüklerde durur.
- **Ekle → Sayfa bağlantısı:** hattı başka sayfaya taşır. Diğer sayfaya **aynı adla** ikinci bir bağlantı koyun;
  yanlarında karşı ucun `/sayfa.kolon` referansı yazar. Yazı kendiliğinden kablonun karşısındaki tarafa gelir
  (dikey kabloda okun ucunun sağ yanına); sağ panelde **Yazı yeri** ile Otomatik (kablonun karşısı), Sağ, Sol, Üst
  veya Alt seçilebilir.

  ![Güç sayfasında seçili FAZ-OK sayfa bağlantısı ve yanındaki /6.7 referansı](../images/kilavuz/06-sayfa-baglantisi.png)

- **Kablo bilgisi:** Seç aracıyla kabloya tıklayın; sağ panelde numara, damar rengi, kesit, kablo tipi, açıklama.
  "Numara kilitli" işaretliyse otomatik numaralandırma dokunmaz.
  Damar rengini silmek rengi yazdırmaz; "Renk yazısı: Otomatik" proje kuralına döndürür, "Yazma" otomatik rengi de gizler.
- **PLC kablo rengi kuralı:** Boş yere tıklayın; sağ panelde **PLC giriş kablosu rengi** ve **PLC çıkış kablosu
  rengi** alanlarını doldurun. Rengi elle verilmemiş, PLC girişine veya çıkışına giden kablolar bu rengi alır
  (klemensten geçse de). Renk şemada, raporlarda ve kablo etiketlerinde görünür. Alan boşsa kural çalışmaz.
- **Proje → Kabloları numaralandır:** her iletkene (net) bir numara; potansiyele doğrudan bağlı hatlar
  potansiyelin adını alır. Şablon: proje özelliklerinde **Kablo no şablonu** (`{n}`, `{page}{column}`...).
- **Araçlar → Renk ayarları:** potansiyel, sembol, çerçeve, metin, seçim ve hata renkleri. Renk kutusuna tıklayınca
  palet açılır: kablo renkleri (kahve, siyah, gri, mavi, yeşil-sarı…), hazır palet, özel renk alanı, kod (#RRGGBB) ve son
  kullanılanlar. Varsayılan faz renkleri IEC 60445'e göre L1 kahverengi, L2 siyah, L3 gri. Renk yalnızca görsel
  yardımdır. **Dosya → PDF'i siyah-beyaz aktar** baskı için.

## Klemensler ve köprüler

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

<img src="../images/klemens-koprusu.png" alt="Klemens bloğu ve köprü" width="420">

## Çok damarlı kablolar (motor, sensör, sahaya giden kablolar)

- **Çizim → Kablo** (kısayol **W**): kablonun telleri üzerinden **çapraz** bir çizgi çizin (başlangıç ve bitişe
  tıklayın). Çizginin kestiği her tel kablonun bir damarı olur. Etiket (-W1, -W2…) sıradaki boş numaradır; damar
  sayısı kesilen tel sayısı, kesilenler arasında PE varsa **G** tipi (yeşil-sarı damarlı) seçilir.
- Kablo seçiliyken sağ panelde: tip (ÖLFLEX CLASSIC 110, NYAF, LiYCY…), damar sayısı, yeşil-sarı (G/x), kesit,
  ekranlı (CY), uzunluk (m), nereden / nereye, damar adları (renkli ya da numaralı). Altında her damarın hangi
  uçlar arasında olduğu ve yedek damarlar listelenir.

  ![Sağ panelde -W1 kablosu: damar sayısı, kesit, damar adları ve BN, BK, GY damarlarının bağlandığı uçlar](../images/kilavuz/06-kablo-ozellikleri.png)

- **Damar renkleri** HD 308 S2 (IEC 60445) sırasıyla, çizgi boyunca soldan sağa / yukarıdan aşağıya verilir; PE teli
  her zaman GNYE (yeşil-sarı) damara gider, yeşil-sarı damar hiçbir zaman faz/sinyal teli olmaz:
  3G: GNYE BN BU · 4G: GNYE BN BK GY · 5G: GNYE BN BK GY BU · 2x: BU BN · 3x: BN BK GY · 4x: BU BN BK GY · 5x: BU BN BK GY BK.
  5'ten çok damarda (ya da "Numaralı" seçilince) 1, 2, 3… + GNYE.
- Şemada çizginin ucunda "-W1" ve "tip 4G2,5 12,5 m (+1 yedek)", her kesişmede damar adı yazılır.
- **Raporlar → Kablo planı — çok damarlı kablolar (CSV)** (ve "Tüm raporlar" Excel'inde ayrı sayfa): her damar bir satır — kablo, tip,
  damar x kesit, uzunluk, nereden/nereye, damar, kaynak, hedef, potansiyel, konum; kullanılmayan damar "yedek".
- **Malzeme listesi**: aynı tip ve kesitteki kablolar tek satır, adet toplam metre (uzunluk girilmemişse kablo sayısı).
- **Kablo listesi** (tel listesi): kablodan geçen tellerde "Kablo tipi" sütunu "-W1 4G2,5", renk damar rengi.
- **DRC**: damar sayısından fazla tel (hata), PE teli var ama kablo yeşil-sarısız (uyarı), hiç tel kesmeyen kablo
  (uyarı), aynı etiketli iki kablo (hata).
