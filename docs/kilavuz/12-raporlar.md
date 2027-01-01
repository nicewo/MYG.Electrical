# Raporlar

## DRC ve raporlar

- **Proje → Tasarım kuralları denetimi (DRC)** (F7): sonuçlar alt paneldeki DRC sekmesinde; hatalar kırmızı, uyarılar turuncu. Satıra çift
  tıklayınca ilgili sayfa açılır ve nesneler seçilir; hatalı/uyarılı nesneler çizimde kırmızı çerçevelenir.
  **DRC elektriksel güvenlik veya mevzuat uygunluğu sertifikası değildir**; kesit, koruma seçimi ve
  standartlara uygunluk ayrıca doğrulanmalıdır.

  ![DRC sekmesi: kırmızı hata satırı ve bilgi satırı, kod, konum ve açıklama sütunları](../images/kilavuz/12-drc.png)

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
- Alt paneldeki **Mesajlar**, **Çapraz referanslar** ve **Proje bilgisi** sekmeleri; paneller **Görünüm → Paneller**
  menüsünden gizlenip açılır.

## DRC kural kodları

| Kod | Düzey | Anlamı |
|---|---|---|
| DRC-WIRE-01 | hata / uyarı | Bağlantı noktasının kolu boşta. |
| DRC-PIN-01 | uyarı | Cihazda bağlanmamış pin. |
| DRC-PIN-02 | uyarı | Potansiyel ya da sayfa bağlantısı kabloya bağlı değil. |
| DRC-PIN-03 | bilgi | Kullanılmayan G/Ç, haberleşme ya da PE ucu. |
| DRC-DEV-01 | bilgi | Tasarım pini henüz cihaza dönüştürülmemiş. |
| DRC-SYM-01 | hata | Sembol kütüphanede yok. |
| DRC-SYM-02 | uyarı | Sembolde tanımsız pin var. |
| DRC-TAG-01 | hata | Aynı etiket birden fazla cihazda. |
| DRC-TAG-02 | hata | Cihazın etiketi yok. |
| DRC-TAG-03 | uyarı | Kontak var, bobini ya da ana cihazı şemada yok. |
| DRC-TAG-04 | bilgi | Cihaz kaydı var, şemada yok. |
| DRC-TERM-01 | hata / uyarı | Aynı kontak ya da klemens numarası cihazın iki parçasında. |
| DRC-TERM-02 | hata | Aynı klemens numarası iki klemenste. |
| DRC-INFO-01 | bilgi | Üretici, model, sipariş no ve açıklama boş. |
| DRC-CONT-01 | bilgi | Kullanılmayan kontak. |
| DRC-CONT-02 | hata | Cihazda olmayan kontak kullanılmış. |
| DRC-POT-01 | hata | Kısa devre: iki potansiyel aynı iletkende. |
| DRC-POT-02 | uyarı | Olası kısa devre: kontak ya da kesici kapanınca birleşir. |
| DRC-LINK-01 | uyarı | Sayfa bağlantısının karşı ucu yok. |
| DRC-LINK-02 | hata | Sayfa bağlantısının adı yok. |
| DRC-CBL-01 | hata | Kablodaki tel sayısı damar sayısından fazla. |
| DRC-CBL-02 | uyarı | PE teli ile kablonun yeşil-sarı damarı uyuşmuyor. |
| DRC-CBL-03 | uyarı | Kablo çizgisi hiçbir teli kesmiyor. |
| DRC-CBL-04 | hata | Aynı etiketli iki kablo. |
| DRC-CS-01 … 04 | uyarı / bilgi | Kesit denetimi (yukarıda). |

## Raporlar menüsü

| Komut | Ne içerir | Dosya türü |
|---|---|---|
| Tüm raporlar | Bütün rapor tabloları, her biri ayrı sayfada (pano tabloları yalnız pano yerleşimi olan projede) | .xlsx |
| Sipariş listesi → MyG Sipariş Form | Cihaz ve kablo malzemeleri, sipariş programı için | .mygsip |
| Cihaz listesi | Etiket, açıklama, üretici, model, sipariş no, yer, teknik veri, konum | .csv |
| Malzeme listesi / BOM | Adet, açıklama, üretici, model, sipariş no, etiketler | .csv |
| Klemens planı | Klemensler, iki taraftaki hedefler, potansiyel, kablo no, köprü | .csv |
| Kablo listesi | Kablo no, kaynak, hedef, potansiyel, renk, kesit, kablo tipi | .csv |
| PLC G/Ç listesi | PLC, adres, tür, işlev, saha cihazı, konum | .csv |
| Devreye alma G/Ç test listesi | Sahada işaretlenecek kanal kontrol listesi | .pdf / .xlsx |
| Kablo etiketleri — etiket yazıcısı için | Her kablo ucu için etiket, bağlı uç, kesit, renk | .csv |
| Kablo planı — çok damarlı kablolar | Kablo, tip, damar × kesit, uzunluk, damarların nereden nereye gittiği | .csv |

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
