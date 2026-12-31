# Raporlar

## DRC ve raporlar

- **Proje → Tasarım kuralları denetimi (DRC)** (F7): sonuçlar alt paneldeki DRC sekmesinde; hatalar kırmızı, uyarılar turuncu. Satıra çift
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
- Alt paneldeki **Mesajlar**, **Çapraz referanslar** ve **Proje bilgisi** sekmeleri; paneller **Görünüm → Paneller**
  menüsünden gizlenip açılır.

## Kablolama listesi (teknisyen için)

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

## Sipariş listesi → MyG Sipariş Form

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
