# Pano

İş sırası: sayfa aç → DIN ray → kablo kanalı → cihazlar → ölçü → kapak → denetim → listeler.

## 1. Sayfa açma ve pano ölçüsü

1. **Pano → Yeni pano yerleşimi sayfası** seçin.
2. Panonun dış ölçülerini mm olarak yazın: genişlik, yükseklik, derinlik.
3. **Oluştur**'a basın. Kağıt ve ölçek panoya göre kendiliğinden seçilir.

Aşağıdaki ray, kanal, yerleştirme ve ölçek komutları pano yerleşimi sayfasında çalışır. Başka sayfadaysanız program
uyarır.

## 2. DIN ray

1. **Pano → DIN ray TS35 x 7,5** ya da **Pano → DIN ray TS35 x 15** seçin.
2. Rayın başını tıklayın.
3. Rayın sonunu tıklayın. Ray yatay ya da düşey çizilir.

## 3. Kablo kanalı

1. **Pano → Kablo kanalı** altından ölçüyü seçin.
2. Başı tıklayın, sonra sonu tıklayın. Kanal yatay ya da düşey çizilir.

| Kanal ölçüleri |
| --- |
| 20x20, 25x25, 25x40, 40x40, 40x60, 60x60 |
| 60x80, 60x100, 80x80, 80x100, 100x100 |

## 4. Cihaz yerleştirme

Motor, sensör, valf, ısıtıcı gibi saha cihazları panoya girmez (kayda pano ölçüsü yazılmadıysa). Plaka sayfasında ray
ve plaka cihazları, kapak sayfasında kapak cihazları yerleşir.

**Sırayla yerleştirme**

1. **Pano → Cihaz yerleştir (sırayla)** seçin.
2. Her cihaz için yerini tıklayın. Raya yakın tıklanan ray cihazı yan yana dizilir.
3. Sıra bitince araç kendiliğinden kapanır.

**Otomatik yerleştirme**

1. **Pano → Otomatik yerleştir** seçin.
2. Sayfada ray varsa cihazlar raylara dizilir. Hiç ray yoksa program kanal ve rayları da kendisi koyar.
3. Sığmayan cihazlar bir pencerede listelenir. Büyük pano seçin ya da elle yerleştirin.

![Pano yerleşimi sayfası: kablo kanalları arasındaki raylara dizilmiş cihazlar ve klemensler](../images/kilavuz/11-pano-yerlesimi.png)

**Kütüphanedeki Pano sekmesinden**

1. Kütüphanede **Pano** sekmesini açın. Pano sayfasında kendiliğinden açılır.
2. Cihazı sürükleyip panoya bırakın. Ya da çift tıklayın (sıraya alır), sonra yerini tıklayın.
3. Sağ tık menüsünde **Şemada göster**, **Panoda göster** ve **Sıraya al (tek cihaz)** vardır.

- **İlerleme sayacı:** listenin üstünde "5 / 12 cihaz yerleşti — 7 kaldı" gibi yazar. Hepsi yerleşince ✓ görünür.
- **Süzgeç:** **Yalnız yerleşmemişleri göster** kutusu yerleşen cihazları gizler.

**Tahmini ölçü**

- Ölçüsü girilmemiş cihaz, türüne göre **tahmini ölçüyle** yerleşir. Üretimden önce gerçek ölçüyle değiştirin.
- Doğru ölçüyü kütüphanede **Cihazı düzenle** penceresindeki **Pano ölçüsü (mm)** satırına yazın: genişlik,
  yükseklik, derinlik ve montaj şekli. Ölçüyü cihazın kendi belgesinden alın.
- Sonra **Pano → Cihaz ölçülerini yenile** seçin. Açık sayfadaki cihazların ölçü ve açıklaması kayıttan güncellenir.

**Bağlantı çizgileri**

- **Pano → Bağlantı çizgilerini göster / yenile**: şemada birbirine bağlı cihazlar arasına çizgi çizer. Çizgideki sayı
  kablo adedidir. İki cihaz da yerleşmiş olmalı. Şema değişince komutu yeniden verin.
- **Pano → Bağlantı çizgilerini kaldır**: çizgileri siler.

**Şema ile pano arasında gezinme**

- Panodaki cihazı seçin, **Pano → Seçili cihazı şemada göster** seçin.
- Şemadaki cihazı seçin, **Pano → Seçili cihazı panoda göster** seçin.

## 5. Ölçü, ölçek ve kağıt

**Ölçü çizgisi**

1. **Pano → Ölçü** seçin.
2. Birinci noktayı, sonra ikinci noktayı tıklayın.

**Ölçek**

- **Pano → Ölçek** altından seçin: 1:1, 1:1,5, 1:2, 1:2,5, 1:3, 1:4, 1:5, 1:6, 1:7,5, 1:8, 1:10, 1:12,5, 1:15,
  1:20, 1:25, 1:30. Pano seçilen ölçekte sayfaya sığmıyorsa ölçek değişmez.
- Ölçek yalnız çizimi büyütür ya da küçültür. Cihazların gerçek ölçüleri değişmez.
- **Pano → Kağıda sığdır (A4, en büyük çizim)**: kağıdı A4'e ve panonun yönüne çevirir, en büyük çizimi seçer (tek
  Ctrl+Z). Eski projelerdeki A3 pano sayfaları için kullanın.

**Kağıt yönü ve boyu**

- Yeni pano sayfası panonun şekline göre açılır: yüksek pano **dikey**, geniş pano **yatay** kağıda.
- Kağıt **A4**'tür (yazıcıdan doğrudan çıksın). Ölçek, panoyu kağıda sığdıran en büyük çizimdir. Pano A4'e ancak
  1:25'ten küçük sığıyorsa A3'e geçilir.
- **Kağıt türü (tüm proje):** **Proje → Kağıt türü** (A4, A3, A2, A1) ya da Özellikler panelindeki **Kağıt** bölümü
  bütün sayfaları seçilen kağıda yeniden yerleştirir (tek Ctrl+Z ile geri alınır). Sığmayan sayfalar olduğu gibi kalır
  ve adlarıyla bildirilir. Yalnız tek sayfa için sayfanın **Format (yalnız bu sayfa)** satırını kullanın.
- **Sayfaları ızgaraya oturt:** **Proje → Sayfaları ızgaraya oturt**, pinleri ızgara dışında kalmış şema sayfalarını (ör.
  eski sürümde A4'e geçirilenler) yeniden yerleştirir (tek Ctrl+Z). Bağlantısı değişecek ya da sığmayan sayfalar olduğu
  gibi bırakılır ve durum çubuğunda adlarıyla bildirilir.

## 6. Kapak (ön yüz)

1. Sayfa listesindeki **+** düğmesinden **Kapak (ön yüz) yerleşimi sayfası** seçin. Ölçüler ilk pano sayfasından
   alınır.
2. **Pano → Otomatik yerleştir** ya da **Pano → Kapağı diz (HMI üstte, lambalar, butonlar)** seçin.

![Kapak yerleşimi sayfası: 800x1000 mm kapağın üst kısmında yan yana üç cihaz](../images/kilavuz/11-kapak-yerlesimi.png)

- **Kapak dizilimi:** HMI / büyük ekran en üstte, sonra DIN ölçü aletleri, sonra sinyal lambaları, en altta butonlar ve
  seçiciler (acil stop satır sonunda). Her satır yatayda ortalı.
- Atölye pratiği ölçüler: kenarlardan 50 mm, 22 mm cihazlarda en az 40 mm merkez aralığı, satırlar arası 25 mm
  (etiket plakası).
- Elle düzenlenmiş kapağa sonradan eklenen cihaz boş yere konur. Yeniden dizmek için "Kapağı diz" (tek Ctrl+Z ile geri
  alınır).

## Kapak delik / kesim planı

**Kesim ve delik ölçülerini üretimden önce cihazın kendi belgesinden doğrulayın.**

- Kapak sayfasındaki her cihazın deliği/kesimi **gerçek ölçüsünde kesikli çizgiyle**, merkez artısı ve altında
  ölçüsüyle ("Ø22,3", "196,9 x 142,9") çizilir. Katalogdan girilen kesim siyah, standart tahmin gri görünür.
- Kesim ölçüsü kütüphanede **Cihazı düzenle** penceresinde, **Pano ölçüsü** satırının altındaki **Kapak kesimi**
  alanından girilir: Yuvarlak (çap) ya da Dikdörtgen (genişlik × yükseklik), katalogdaki "panel cut-out" değeri.
- Girilmemişse yalnız standart ölçüler kullanılır: **22 mm buton / lamba / seçici / acil stop ailesi Ø22,3 mm**;
  **DIN kare ölçü aletleri ve kontrol cihazları 48 → 45, 72 → 68, 96 → 92, 144 → 138 mm**. HMI gibi ürüne özel
  kesimler tahmin edilmez; kütüphanedeki Delta 7" HMI için katalog kesimi 196,9 × 142,9 mm girilidir.
- **Pano denetimi** kapak sayfasında ayrıca şunlara bakar:
  - üst üste binen kesimler (hata),
  - iki kesim arasında 5 mm'den az sac (uyarı),
  - kapak kenarına 15 mm'den yakın kesim (uyarı — büküm/conta payı),
  - kesim ölçüsü bilinmeyen cihaz (uyarı).
- **Pano → Kapak delik planı — tablo (CSV)**: her kesim için sayfa, etiket, cihaz, şekil, ölçü ve merkez koordinatı
  (kapağın **sol** kenarından X, **üst** kenarından Y, mm) — atölyede markalama için.
- **Pano → Kapak delik planı — lazer/CNC (DXF)**: gerçek mm ölçüde DXF (R12): KAPAK (dış çerçeve), DELIK (yuvarlak),
  KESIM (dikdörtgen), YAZI (etiket, kesimde kullanılmaz) katmanları; DXF'te köken kapağın sol-alt köşesi. Birden fazla
  kapak yan yana çıkar.

## Plaka delik planı

Montaj plakası sayfasında ray ve kanal vida delikleri ile plakaya vidalı cihazların bağlantı delikleri küçük daire +
artıyla çizilir.

- Ray / kanal: uçlardan içeride başlayıp en çok belirli aralıkla, eşit bölünmüş. Varsayılanlar (proje özelliklerinde
  "Plaka delik planı" bölümünden değiştirilir): ray 20 mm uç, en çok 150 mm; kanal 30 mm uç, en çok 300 mm; delik Ø4,2
  (M5 diş açma matkabı).
- Cihaz: kütüphanede **Cihazı düzenle** penceresinde **Plaka delikleri**: katalogdaki yatay/dikey delik aralığı
  (merkezden merkeze) ve çap. Girilmemişse pano denetimi uyarır.
- **Pano → Plaka delik planı — tablo (CSV)**: her delik için tür, ait olduğu, çap, merkez (plakanın sol-üst köşesinden
  mm).
- **Pano → Plaka delik planı — CNC (DXF)**: gerçek ölçüde PLAKA / DELIK / YAZI katmanları, köken plakanın sol-alt
  köşesi.

## 7. Denetim

1. **Pano → Pano denetimi (kanal doluluğu dahil)** seçin. Bütün pano sayfaları denetlenir.
2. Listede [Error] hata, [Warning] uyarıdır.
3. Sayfadaki işaretlere bakın: **kırmızı çerçeve hata**, **turuncu çerçeve uyarı**.
4. Düzeltin ve denetimi yeniden çalıştırın.
5. İşaretleri silmek için **Pano → Denetim işaretlerini kaldır** seçin.

Denetimde bakılanlardan bazıları: çakışan cihazlar, plaka dışına taşma, ray dışında kalan ray cihazı, ray boyunun
yetmemesi, yerleşmemiş cihaz, şemayla uyuşmayan ölçü ya da model.

**Kanal doluluğu** tahminidir. %50'nin üstü "Yüksek", %100'ün üstü "Dolu — büyük kanal gerekli" sayılır.

## 8. Listeler

Hepsi **Pano** menüsündedir.

| Liste | Ne içerir | Kim kullanır | Dosya türü |
| --- | --- | --- | --- |
| Pano malzeme listesi | Cihazlar (adet, model, sipariş no), ray ve kanal boy adedi | Satın alma | CSV |
| Ray ve kanal kesim listesi | Kesilecek parçalar, 2000 mm boy adedi, fire | Atölye, kesim | CSV |
| Kablolama listesi — teknisyen için | Kablo no, nereden, nereye, kesit, renk, boy, yüksük, demet | Kablolama teknisyeni | CSV |
| Kablolama listesi — telefon için | Telefonda açılan kablolama listesi | Kablolama teknisyeni | HTML |
| Kablo etiketleri — WAGO Smart Script | Kablo etiketi yazıları | Etiket basan | Excel |
| Pano kablo listesi, tahmini boylar | Kaynak, hedef, kesit, tahmini boy, geçtiği kanallar | Kablo hazırlayan | CSV |
| Kanal doluluk raporu | Kanal başına kablo sayısı, alan, doluluk | Tasarımcı | CSV |
| Cihaz etiketleri | Etiket, açıklama, model, montaj, yeri | Etiket basan | CSV |
| Klemens etiketleri | Klemens şeridi ve numaraları | Etiket basan | CSV |
| Kapak delik planı — tablo | Kesim ölçüleri ve merkezleri | Atölye, markalama | CSV |
| Kapak delik planı — lazer/CNC | Kapak kesim çizimi | Lazer / CNC operatörü | DXF |
| Plaka delik planı — tablo | Plaka delikleri ve merkezleri | Atölye, markalama | CSV |
| Plaka delik planı — CNC | Plaka delik çizimi | CNC operatörü | DXF |

Tahmini boyla kablo kesmeden önce panoda ölçerek doğrulayın.
