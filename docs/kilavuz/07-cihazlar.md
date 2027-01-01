# Cihazlar

## Semboller ve cihazlar

Sol alttaki **Kütüphane** dört sekmelidir:

- **Semboller:** 113 IEC 60617 sembolü (genel grafik). Devre sayfası için. Kategori ağacından veya aramadan bulun.
- **Cihazlar:** ürün bilgili şablonlar (ör. "Kontaktör 9 A, 24 VDC bobin, 1NO+1NC", "Frekans inverteri 22 kW").
  Yerleştirince proje cihazı bu bilgilerle (elektriksel veri, kontak kapasitesi) oluşur. Üretici süzgeci vardır.
- **Pano:** pano öğeleri ve projedeki cihazlar. Pano yerleşimi sayfası için.
- **Kapak:** kapak öğeleri ve bilgi alanları. Kapak sayfası için.

![Kütüphanede Cihazlar sekmesi: arama kutusu, üretici süzgeci ve kategoriler](../images/kilavuz/07-kutuphane.png)

Yerleştirme: öğeye **çift tıklayın** ve çizimde tıklayın (R ile döndürün, sağ tık/Esc ile bitirin) ya da öğeyi
çizim alanına **sürükleyip bırakın**.

**Favoriler:** öğeye sağ tık → **Favorilere ekle / çıkar**, ya da alttaki önizlemede **★ Favori**. Son
kullanılanlar kendiliğinden listelenir. Arama birden çok kelimeyi birlikte arar ("kontaktör 24").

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
- **Cihaz ölçüsü** aynı pencerededir (mm):
  - **Pano ölçüsü:** G (genişlik), Y (yükseklik), D (derinlik) ve montaj şekli. G ve Y boşsa cihaz panoya
    yerleştirilemez. Katalogdan kontrol etmediyseniz **doğrulanmadı** işaretli kalsın.
  - **Kapak kesimi:** kapağa takılan cihazın katalogdaki kesim şekli ve ölçüsü.
  - **Plaka delikleri:** plakaya vidalanan cihazın delik aralığı (merkezden merkeze) ve çapı.
- Kendi cihazınız yerinde güncellenir. Programla gelen (yerleşik) cihaz düzenlenince **kullanıcı kopyası**
  olarak kaydedilir, yerleşik olan kalır.
- Açık projede o cihazdan konmuş cihazlar varsa "projedekileri de güncelle" seçeneği çıkar: üretici, model,
  sipariş no, kategori, katalog ve (projede değiştirilmediyse) açıklama ile kontaklar güncellenir; Ctrl+Z ile tek
  adımda geri alınır.
- Sağ tık → **Kütüphaneden sil**: yalnız kendi cihazlarınız silinir. Projelerdeki cihazlar silinmez (sembol
  projeye gömülüdür).

## Kütüphane klasörü (bulut, birden fazla bilgisayar)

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
