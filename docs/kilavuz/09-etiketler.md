# Etiketler

## Etiketlerin yeri ve yazılar

- **Cihaz etiketi** (etiket, işlev metni, çapraz referans): cihaz seçiliyken etiketin çevresinde noktalı çerçeve
  görünür. Etiketi fareyle tutup sürükleyin; cihaz yerinde kalır, cihazı taşıyınca etiket de onunla gider.
- **Hazır konumlar:** sağ panel → *Etiket ve pin numaraları* → **Etiket konumu** (Otomatik, Sağ, Sol, Üst, Alt,
  Köşe, Gizli). Hızlı yol: cihazı seçip **Shift+R** tuşuna basın; etiket sıradaki konuma geçer (sağ → alt → sol → üst → köşe). Sağ tık → **Etiketi sıradaki konuma al** aynı işi yapar. Elle verilen konum "Elle konumlu" olarak işaretlenir.
- **Köşe etiketi (EPLAN kara kutu):** çizimden oluşturulan kutulu cihazlarda (PLC, sürücü, güç kaynağı…) etiket
  varsayılan olarak kutunun içinde sol üst köşededir: tanım (-A1, kalın), işlev metni, marka + model ve sipariş no.
  Marka/model satırları cihaz kaydından gelir (sağ panel → Üretici, Model, Sipariş no); *Marka / model / sipariş no
  yaz* kutusuyla açılıp kapatılır (başka konumlarda da açılabilir). Blok fareyle tutulup taşınabilir, otomatik
  etiket düzeni köşe etiketine dokunmaz. Eski kutulu cihazlarda Etiket konumu → Köşe seçin.
  Kütüphanedeki kutulu semboller (PLC CPU ve G/Ç modülleri, HMI, switch, sürücüler, güç kaynağı, enerji analizörü…)
  de etiketi köşede gösterir. Araç çubuğundaki **Cihaz / PLC kutusu** ile çizilen kesikli kutu henüz yalnızca bir
  çizimdir; köşesinde soluk **-A?** yer tutucusu görünür (çıktıya basılmaz). **-A?**'ya çift tıklayıp cihaz
  tanımını (ör. A5 → -A5), altına çift tıklayıp açıklamayı yazın; aynı alanlar kutu seçiliyken sağ panelde
  *Cihaz kutusu* bölümündedir. Pinleri ekleyip hepsini seçin ve *Seçimden cihaz oluştur* deyin: cihaz bu tanımı ve
  açıklamayı alır, köşeye marka/model de gelir.
- **Yerinde düzenlenen yazılar (çift tık):** cihaz tanımı, işlev metni, marka/model satırı (ilk kelime marka, kalanı
  model), sipariş no, tasarım kutusunun tanım/açıklaması, pin adı/açıklaması, klemens no, kablo no, potansiyel ve
  sayfa bağlantısı adı, serbest metinler ve antet alanları.
- **Proje → Etiketleri düzenle (aktif sayfa)** veya **(tüm proje)**; araç çubuğundaki düğme yalnız aktif sayfayı düzenler: etiketler semboller, kablolar,
  diğer etiketler ve metinlerle en az çakışacak yere alınır; gerekirse kablo demetinin dışına kaydırılır. Pin
  numaraları bağlantı ucunun boş yanına, kablo numaraları kablonun boş bir noktasına geçer. Elle konumlananlara
  dokunulmaz; tek adımda geri alınır. Yeni yerleştirilen cihazın etiketi de kendiliğinden boş yere konur.
- **Pin numaraları:** cihaz başına gizlenebilir veya bağlantı ucunun öbür yanına alınabilir (sağ panel).
- **Kablo numarası:** numarayı tutup kablo boyunca sürükleyin; kablonun karşı yanına geçirince öbür yana yazılır.
  Sağ panelde konum (%) ve yan da girilebilir.
- **Yazılar (tüm proje):** boş alana tıklayınca sağ panelin altında *Yazılar*: yazı tipi (Arial, Calibri,
  Segoe UI, Tahoma, Verdana, Consolas, Times New Roman) ve cihaz etiketi, işlev metni, çapraz referans, pin
  numarası, kablo numarası, potansiyel adı, sayfa bağlantısı yazı boyları (mm). Ekran ve PDF aynı fontu kullanır.
  Boylar değişince *Etiketleri düzenle* ile çakışmaları giderin.

## Kablo etiketi formatı ve etiket yazıcısı listesi

**Proje → Kablo etiketi formatı…** (Proje araç çubuğunda da var):

![Kablo etiketi formatı penceresi: hazır format kartları, etiket parçaları ve kablo önizlemesi](../images/kilavuz/09-kablo-etiketi.png)

1. **Hazır format** kartından başlayın: sadece numara, cihazdan cihaza, terminal detaylı (`-Q1:2 → -T1:L1`),
   numara ve potansiyel, kaynak/hedef potansiyel, tam detaylı. Kartlarda projenizdeki gerçek kablodan örnek görünür.
2. **Parçalar:** etiket, kutucuklardan oluşur. Alttaki düğmelerden değişken (Kablo no, Kaynak cihaz, Kaynak uç,
   Hedef cihaz, Potansiyel, Gerilim, Sayfa, Kolon…), ayraç (`|`, `→`, `:`, `-`, `/`…) ya da sabit metin ekleyin;
   kutucukları sürükleyerek veya ◀ ▶ ile sıralayın, ✕ ile silin. Her değişkende **boşsa** ne olacağı seçilir:
   *ayraçla gizle* (eksik uçta `-Q1: →` yerine `-Q1 →`), *gizle* ya da *? yaz*.
3. **Önizleme:** projedeki kablolardan birkaç satır; o kabloda bulunmayan bilgi sarı yazıyla belirtilir. Projede
   kablo yoksa önizleme örnek veriyle yapılır ve öyle yazar.
4. **Şemada:** *sadece kablo numarası* (önerilen) ya da *tam etiket*.
5. Formatı ad vererek **şablon** olarak kaydedebilirsiniz; proje dosyasıyla saklanır. **Gelişmiş** kutusu formatı
   metin olarak (`{WireNumber} | {Potential}`) gösterir; tanınmayan değişken kırmızı uyarılır.

Etiket her kablo parçası için ayrı hesaplanır: aynı potansiyeldeki parçaların kaynağı/hedefi farklıdır; T düğümüne
bağlı uçta öbür daldaki en yakın cihaz alınır, potansiyel ve sayfa bağlantısı uçlarında adları kullanılır. Kablo
numaraları (net) değişmez, kilitli numaralar korunur.

**Raporlar → Kablo etiketleri — etiket yazıcısı için (CSV)** ve Excel raporlarındaki *Kablo etiketleri* sayfası: her kablonun iki ucu için
bir satır (etiket, kablo no, uç, bağlı uç, potansiyel, kesit, renk, konum). Etiket yazıcısının (Partex, Brady, Phoenix
vb.) programına doğrudan aktarılır.
