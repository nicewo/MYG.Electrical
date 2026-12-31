# Dosya

## Kaydetme ve açma

- Proje tek bir `.myge` dosyasıdır (resimler dahil).
- Kurulum `.myge` dosyalarını Windows'a tanıtır: Gezgin'de "MYG Electrical projesi" türü ve program simgesiyle
  görünür, çift tıklayınca programda açılır. Kayıt kullanıcıya özeldir (yönetici izni gerekmez), program her
  açılışta denetler, kaldırınca silinir. Daha önce "Birlikte aç" ile başka bir program "her zaman" seçildiyse
  Windows o seçimi korur: dosyaya sağ tıklayın → Birlikte aç → MYG Electrical → "Her zaman".
- Her kayıtta önceki sürüm `<dosya>.myge.bak` olarak saklanır. Kayıt herhangi bir nedenle yarım kalırsa
  mevcut dosya değişmez.
- Açılışta onarılan sorunlar (ör. eksik resim) bir liste halinde gösterilir.
- **Son açılanlar:** Dosya → Son açılanlar (son 10 proje; dosya taşındıysa listeden kaldırmayı sorar).
- **Otomatik kurtarma:** kaydedilmemiş değişiklik varsa program 3 dakikada bir ayrı bir kurtarma kopyası yazar
  (`%AppData%\MYG.Electrical\Kurtarma`; asıl dosyanıza dokunmaz). Elektrik kesilir ya da program çökerse sonraki
  açılışta sorar: **Evet** kurtarılan çalışmayı açar (asıl dosya yoluyla, kaydedilmemiş olarak; kontrol edip Ctrl+S),
  **Hayır** kopyayı siler, **İptal** bir sonraki açılışa bırakır. Normal kapanışta ve kayıtta kopya silinir.
  Aralık `settings.json` içinde `AutosaveMinutes` (0 = kapalı).
