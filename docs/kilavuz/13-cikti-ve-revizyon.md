# Çıktı ve revizyon

## PDF çıktısı

- **Dosya → Tüm projeyi PDF'e aktar** (Ctrl+Shift+P) veya **Aktif sayfayı PDF'e aktar**.
- Çıktı vektöreldir, sayfalar gerçek ölçüsünde (A4–A1) ve kapak/antetle birlikte basılır.
- Varsayılan olarak siyah-beyazdır (EPLAN çıktısı gibi); renkli için Dosya → PDF'i siyah-beyaz aktar işaretini kaldırın.
- Sayfa sınırının dışına taşan nesneler için uyarı verilir.
- **Rapor sayfaları** (Dosya → "PDF'in sonuna rapor sayfaları ekle", varsayılan açık): tüm proje aktarılırken sona
  EPLAN'daki değerlendirme sayfaları gibi **A4 dikey** eklenir: **İçindekiler** (bütün sayfalar, raporlar dahil), **Malzeme listesi**,
  **Klemens planı**, **Kablo planı** (kablo varsa), **PLC G/Ç listesi**, **Kablolama listesi** (pano yerleşimi olan
  projede). Proje çerçevesi ve anteniyle basılır (dar
  sayfada antet yazıları hücrelerine sığdırılır); uzun tablolar sayfalara bölünür ("Klemens planı (1/2)"), sütun başlıkları her sayfada
  tekrarlanır, boş rapor sayfa üretmez. Tablolardaki /9.1 gibi konumlara dokununca o şema sayfası açılır. Projeye sayfa
  eklenmez; yalnız PDF'te vardır. Aktif sayfa aktarımında eklenmez.
- **Yer imleri:** PDF okuyucunun kenar çubuğunda sayfa listesi ("3 — Motorlar") açılır; tablette sayfalar arasında hızlı gezinme.
- **Tıklanabilir çapraz referanslar:** kontak aynası, bobin konumu ve sayfa bağlantılarındaki /5.3 gibi yazılara
  dokununca o sayfa açılır (arıza ararken kontaktörden bobinine, sayfa bağlantısından karşı sayfaya). Yalnız aktif
  sayfa aktarıldığında başka sayfaya giden bağlantılar konmaz.

## Doğrudan yazdırma

- **Dosya → Yazdır…** (Ctrl+P): PDF yapmadan yazıcıya gönderir.
- Yazdırma penceresinde sayfa seçin: **tümü**, **geçerli sayfa** ya da **sayfa aralığı**.
- **Siyah-beyaz:** Dosya → **PDF'i siyah-beyaz aktar** işareti yazdırmada da geçerlidir.
- Rapor sayfaları yazdırılmaz. Onları basmak için PDF'e aktarıp PDF'i yazdırın.

## Revizyon izleme

- **Proje → Revizyon yayınla…**: projeyi müşteriye / atölyeye verdiğiniz an. İlk yayında projenin şu anki hâli
  revizyon olarak kaydedilir (proje revizyonu, ör. A). Bundan sonra değişen ya da eklenen sayfalar proje gezgininde
  **●** ile ve "yayından sonra değişti" yazısıyla işaretlenir (taşıma, kablo bilgisi, köprü, ad, antet dahil her şey).
- Sonraki yayında pencere değişiklikleri listeler (değişen/eklenen/kaldırılan sayfalar, eklenen/kaldırılan cihazlar)
  ve açıklamayı bu özetle doldurur ("Sayfa 4, 7 değişti · -K5 eklendi"); düzeltip **Yayınla** deyin:
  - revizyon harfi ilerler (A → B … Z → AA; R09 → R10),
  - değişen sayfalar yeni harfle damgalanır: EPLAN antetinde "Değiştirildi: Rev. B", klasik antette Rev. alanında B,
  - revizyon tablosuna "B: açıklama · tarih · yapan" satırı eklenir (antetin sol alt tablosunda son 3 revizyon),
  - işaretler sıfırlanır. Bütün yayın tek **Ctrl+Z** ile geri alınır.

  ![Revizyon B yayınla penceresi: değişen sayfaların listesi, açıklama, yapan ve tarih](../images/kilavuz/13-revizyon.png)

- Atölyede eski çıktıyla çalışan teknisyen yalnız damgası yeni olan sayfaları değiştirir; hangi sayfaların yeniden
  basılacağı bellidir.

## İngilizce çıktı (ihracat projeleri)

- Proje özelliklerinde (sağ panel, boş alana tıklayınca) **Çıktı dili: Türkçe / English**. English seçilince:
  antet etiketleri (Date, Drawn, Checked, Modification, Page…), PDF rapor sayfaları (Table of contents, Bill of
  materials, Terminal diagram, Cable diagram, PLC I/O list), Excel/CSV raporları, kablo etiketindeki "spare" ve
  devreye alma test listesi (Apply signal → …, force → … runs) İngilizce basılır.
- **Sizin yazdıklarınız çevrilmez:** cihaz açıklaması, kanal işlevi, sayfa adı, firma/proje adı. İhracat projesinde
  bunları İngilizce yazın (ör. kanal tablosunda Excel'den İngilizce sinyal listesini yapıştırın).
- Programın menüleri Türkçe kalır; ayar projeye kaydedilir (aynı projeyi açan herkes aynı dilde basar).
