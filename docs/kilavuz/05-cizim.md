# Çizim

## Çizim

- **Grid ve snap:** 5 mm grid; Görünüm menüsünden veya araç çubuğundan açılıp kapatılır.
- **Küçültülmüş sayfa:** Şema küçük kağıda sığsın diye küçültüldüyse ızgara adımı da aynı oranda küçülür (ör. oran
  0,8 ise 4 mm). Yeni koyduğunuz sembol de aynı oranda küçük gelir. Güncel adım alttaki durum çubuğunda yazar.
- **Sağ tık menüsü:** Kes, Kopyala, Yapıştır, Sil, Döndür 90°, Etiketi sıradaki konuma al, Panoda göster,
  Şemada göster, Klemensleri köprüle, Köprüyü kaldır, Tümünü seç, Sayfaya sığdır.
- **Çizgi / dikdörtgen:** Aracı seçin, başlangıç ve bitiş noktasına tıklayın.
- **Metin:** T ile tıklayın; içeriği ve yüksekliği sağ panelden düzenleyin.
- **Seçme ve taşıma:** Tıklayın veya alan seçin; sürükleyin ya da ok tuşlarını kullanın.
- **Alan seçimi (AutoCAD/EPLAN gibi):** soldan sağa sürüklerseniz yalnızca tamamen alanın içinde kalanlar seçilir
  (turuncu çerçeve); sağdan sola sürüklerseniz alana değen her şey seçilir (yeşil kesikli çerçeve). Ctrl ile
  seçime eklenir.
- **Yazıyı yerinde düzenleme:** bir yazıya çift tıklayın; tam yerinde, aynı boyda bir kutu açılır. **Enter** kaydeder,
  **Esc** vazgeçer, dışarı tıklamak kaydeder; Ctrl+Z ile geri alınır. Pin açıklaması ve metinlerde **Shift+Enter**
  yeni satır açar (ANA PANO / ACİL STOP). Çalıştığı yazılar: tasarım pininin adı ve açıklaması (açıklaması boş pine
  çift tıklamak açıklamayı açar), cihaz etiketi ve işlev metni, klemens numarası, kablo numarası (elle yazılan numara
  kilitlenir), potansiyel ve sayfa bağlantısı adı, metin nesneleri, kapaktaki bilgi alanları (değer proje bilgisine
  yazılır). Cihaz etiketi kontak/PLC kanalı gibi başka parçalarda da kullanılıyorsa bütün cihaz mı yoksa yalnız bu
  parça mı yeniden adlandırılsın diye sorulur. Sembol gövdesine çift tık eskisi gibi cihaz özelliklerini açar.
- **Çoklu seçimi taşıma:** birden fazla nesne seçiliyken seçimin herhangi bir yerinden (sembol, etiket, pin numarası,
  pin yazısı) tutup sürükleyince hepsi birlikte taşınır. Bu sırada etiket ve yazılar tek başına taşınmaz; tek başına
  taşımak için önce yalnız o nesneyi seçin.
- **Hizala araç çubuğu** (ve Düzen → Hizala / Sıra): seçimi sola, yatay ortaya, sağa, üste, dikey ortaya, alta
  hizalar; 3+ nesnede yatay/dikey aralıkları eşitler (en dıştakiler yerinde kalır); dikdörtgen ve resimlerde aynı
  genişlik/yükseklik/boyut (seçimdeki en büyüğü); en öne/en arkaya, bir öne/bir arkaya. **Izgaraya yakala açıksa**
  her nesne tam ızgara adımı kadar kayar, ortalamada cihazların bağlantı noktaları aynı hizaya gelir (kablolar düz
  çıkar); **kapalıysa** kenarlar tam değerle hizalanır. Her işlem tek Geri Al adımıdır.

  ![Ana besleme şemasında birlikte seçilmiş, turuncu çerçeveli birkaç cihaz](../images/kilavuz/05-hizala-secim.png)

- **Çoklu seçimde ortak özellikler:** birden fazla nesne seçiliyken sağ panel, hepsinde bulunan düzenlenebilir
  özellikleri gösterir (yazı boyu, kalın, yön, hizalama, etiket konumu, pin numaraları, üretici/model…). Değerler
  aynıysa değer, farklıysa `*` yazar (onay kutusunda belirsiz ■). Yeni değer yazınca seçili nesnelerin hepsine
  uygulanır ve tek Geri Al adımıdır. Tanım (-K1), klemens no, pin/potansiyel adı gibi her nesneye özel alanlar
  listelenmez.
- **Döndürme:** R (90° adımlar). Sağ tık menüsünde de vardır.
- **Kopyala / yapıştır:** Yapıştırılan cihazlar yeni tanım numarası alır (-K1 → -K2).

## Resim ekleme

**Ekle → Resim…** veya araç çubuğundaki resim düğmesi:

1. Dosyayı seçin (PNG, JPG, BMP, GIF, TIFF). Resim **projenin içine kopyalanır**; orijinal dosya
   silinse de proje bozulmaz.
2. Boyutu mm olarak girin (en-boy oranı korunabilir).
3. **Saydamlık** kutusunu işaretleyip önizlemede saydam olacak renge tıklayın. **Hassasiyet** (0–100)
   arttıkça o renge yakın tonlar da silinir. Kenarlarda açık renk hale kalırsa 15–25 deneyin.
4. Tamam'dan sonra sayfada resmin sol üst köşesine tıklayın.

Sonradan değiştirmek için resmi seçip sağ paneldeki **Resim ayarları…** düğmesine basın.
