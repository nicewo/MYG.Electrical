# Pano Yerleşimi (2D) — Geliştirme Planı

Hedef: şemadaki cihazları gerçek ölçülerle pano montaj plakasına yerleştirmek; kablo kanalı ve DIN ray çizmek;
EPLAN tarzı siyah-beyaz ölçülü çıktı, malzeme listesi ve kesim listesi üretmek. 3D yok.

## Mimari kararlar
- **Ayrı "Ürün" modeli yok.** Cihaz kütüphanesi (`DeviceTemplate`) ve proje cihazı (`DeviceRecord`) zaten üretici,
  model, sipariş no taşıyor ve kullanıcı kütüphane klasöründe (bulut) cihaz başına JSON olarak duruyor. Ölçüler
  `Footprint` olarak bu iki kayda eklendi. Böylece mevcut cihaz düzenleme penceresi ve çok bilgisayarlı kütüphane
  eşitlemesi değişmeden çalışır.
- Proje cihazı ölçüyü **kopyalar** (proje başka bilgisayarda kütüphanesiz de aynı ölçüyle açılır).
- Pano yerleşimi ayrı modül değil, yeni bir **sayfa tipi** (`PageType.PanelLayout`): aynı antet, aynı PDF.
- Üretici CAD dosyaları depoya konmaz (lisans). Ön görünüş parametrik kutu + üretici/kod yazısı.
- Ölçüler yerleşik kütüphanede `verify: true` ile gelir; katalogdan doğrulanınca işaret kaldırılır.
- Biçim sürümü 19 → 20 (cihaz kaydında `footprint`); sayfa tipi için Faz 2'de 21.

## Fazlar
1. **Cihaz ölçüsü (Footprint)** — model, kütüphane JSON, cihaz düzenleme penceresi, biçim sürümü, testler. ✔ (bkz. durum)
2. **Pano yerleşim sayfası** — sayfa tipi, pano G×Y×D + montaj plakası, DIN ray, kablo kanalı (20x20 … 80x100),
   5 mm ızgara ve yakalama, ölçülendirme.
3. **Cihaz yerleştirme** — "yerleştirilmemiş cihazlar" paneli, sürükle-bırak, rayda otomatik dizme, şema değişince
   geçersiz/eksik işareti.
4. **Çıktılar** — siyah-beyaz ölçülü PDF, malzeme listesi (SiparisForm'a aktarılabilir CSV/JSON), kesim listesi,
   uyarılar (sığmama, ray doluluğu, çakışma).
5. (Sonra) DXF içe aktarma ile kullanıcının kendi CAD'ini ürüne bağlama.

## Durum
- Faz 1: tamam (commit 9dd83bc), cihaz ölçüsü (Footprint).
- Faz 2-4: tamam (biçim 21, 422 test geçiyor): pano sayfası, ray/kanal/ölçü araçları, cihaz yerleştirme (sırayla + otomatik), pano denetimi, PDF (SceneComposer.Panel), malzeme ve kesim listesi (CSV).
- Kararlar: koordinatlar kağıt mm, gerçek mm = kağıt × ölçek (1:1,2,5,10,20); ızgara 5 mm gerçek; kapı cihazları plakada yer almaz ama BOM'a girer; kesim listesi 2000 mm boy, 2 mm kerf, FFD.
- Yapılmadı: DXF içe aktarma (Faz 5); yerleşik cihaz ölçüleri katalogdan doğrulanmadı (verify=true); Schneider/WAGO/Veichi/Delta AS ölçüleri eklenmedi.
