---
model: sonnet
max_turns: 20
---
# Antette uzun yazı alt satıra insin

Amaç: EPLAN antetinde hiçbir yazı hücre çizgisini aşmasın; sığmayan yazı kelime sınırından alt satıra insin.

Hata: A3'te "2 KANAT YANA AÇILIR GARAJ KAPISI + AYDINLATMA, ESP32 KONTROL KARTI" proje açıklaması firma hücresine taşıyor. A4'te ise aynı yazı hücre dolmadan kesiliyor.

## Dosyalar
- src/MYG.Electrical.Core/Rendering/EplanFrame.cs: `ComposeTitleBlock` (yerel `T`), `Fit`, `SplitTwo`
- tests/MYG.Electrical.Core.Tests/EplanTitleBlockTests.cs: yeni

## Neden
- `T`: `k >= 1` iken sınır sabit 200 mm, yani hücreye bakmıyor.
- `k < 1` iken sınır, o satırda çizilmeyen dikey çizgiyi de sayıyor (açıklama hücresi X[5]-X[7], X[6] yalnız satır 3'te var).
- `AverageCharWidthRatio` büyük harfte dar kalıyor; büyük harfler için güvenli bir genişlik tahmini kullan. Ortak sabiti değiştirme, başka yerler kullanıyor.

## Yapılacak
- Her yazıya gerçek hücresini ver (sol, sağ, kullanılabilir satırlar): açıklama X[5]-X[7] satır 0-2; firma X[7]-X[8] satır 0-3; sayfa adı X[8]-X[9] satır 0-3; makine adı X[9]-X[11] satır 0-1; proje no X[10]-X[11] satır 2-3.
- Bu hücrelerde sığmayan yazı kelime sınırından alt satıra iner. Açıklama alta yaslı kalır: tek satırsa bugünkü yerinde, uzadıkça yukarı doğru satır eklenir. Diğerleri üstten başlar.
- Satırlar yetmezse yazı en çok %70'e kadar küçülür; yine sığmazsa son satır "…" ile biter.
- Tek satırlık küçük hücreler (tarih, isim, revizyon) kendi hücresinde küçülür, gerekirse "…" ile kesilir.
- Kısa yazıların yeri ve boyu bugünkü gibi kalır.

## Kabul
- Test: yukarıdaki açıklama A3 ve A4 yatayda birden fazla satır, tüm kelimeler var, hiçbir satır hücre sağını aşmıyor; boşluksuz çok uzun kelime de taşmıyor; kısa yazı tek satır.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 09:11, sonnet)
Local build: dotnet ok

Antetteki yazılar artık kendi hücresinde kalıyor: sığmayanlar kelime sınırından alt satıra iniyor. Gerekirse %70'e kadar küçülüyor, yine sığmazsa "…" ile bitiyor. Büyük harfler için daha geniş bir genişlik tahmini kullandım; ortak sabit değişmedi. Görsel veya baskı çıktısını kontrol etmedim.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Rendering/EplanFrame.cs, tests/MYG.Electrical.Core.Tests/EplanTitleBlockTests.cs (yeni)
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` → 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` → 504/504 başarılı
Remaining: PDF/ekran çıktısı gözle kontrol edilmedi. Hesaba göre A4'te dar "Kontrol eden" etiketi %70'te bile sığmıyor ve "…" ile kesiliyor (eski kod da kesiyordu). Tam görünmesi istenirse bu hücre veya etiket için ayrı karar gerekir.
