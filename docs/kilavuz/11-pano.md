# Pano

## Kapak dizilimi, kağıt yönü, plaka delik planı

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

## Kapak delik / kesim planı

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
