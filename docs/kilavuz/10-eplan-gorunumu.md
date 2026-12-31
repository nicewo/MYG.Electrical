# EPLAN görünümü ayarları

## EPLAN görünümü

<img src="../images/eplan-gorunum.png" alt="EPLAN görünümü" width="520">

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
