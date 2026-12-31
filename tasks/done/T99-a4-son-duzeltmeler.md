---
model: sonnet
max_turns: 25
---
# A4 geçişinden kalan iki hata ve gözle kontrol

Amaç: A4 antedinde etiketler kesilmesin, kapak şablonu proje kağıdına uysun, sonuç gerçek PDF'te görülsün.

## Dosyalar
- src/MYG.Electrical.Core/Rendering/EplanFrame.cs: `X` sütun dizisi (satır 22 civarı), `ComposeTitleBlock` içindeki `people` satırları
- src/MYG.Electrical.Core/Editing/EditorSession.cs: `ApplyCoverTemplate` (582 civarı)
- src/MYG.Electrical.Core/Editing/PageRefit.cs: kapak ölçekleme, yalnız kullan
- tests/MYG.Electrical.Core.Tests/EplanTitleBlockTests.cs ve ProjectPaperTests.cs: test eklenecek

## Yapılacak
1. A4 yatayda "Kontrol eden" etiketi "…" ile kesiliyor. Etiket sütununu (X[3]-X[4]) yanındaki değer sütunundan (X[4]-X[5]) en az gereken kadar genişlet. A4 yatayda Tarih, Düzenleyen, Kontrol eden, Orijin tam görünsün; diğer sütunların yeri değişmesin.
2. `ApplyCoverTemplate`: şablon hangi boyda olursa olsun kapak `Settings.PaperFormat` boyuna oranla ölçeklenir. Şu an A3 projeye kapak eklenince A4 geliyor. Tek adımda geri alınır.
3. samples/MakineTarifiOrnek.json ve samples/GarajKapisiOrnek.json'dan (ikincisini bellekte A4 yaparak) geçici klasöre PDF üret, kapak + bir güç + bir PLC sayfasına bak. Yazı taşması, üst üste binme, kopuk kablo var mı kontrol et. Küçük hatayı düzelt, büyükse sonuçta sayfa adıyla yaz. PDF'leri commit etme.

## Kabul
- Test: A4 yatay antette dört etiket tam; A3 projede kapak A3, A4 projede A4 ve içerik çerçevede.
- Sonuçta PDF'te görülenler, en küçük yazının mm boyu yazılı.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 09:40, sonnet)
Local build: dotnet ok

- **Kapak:** iki projede de A4 ve çerçevenin içinde.
- **Kopuk kablo:** baktığım sayfalarda görmedim.
- **En küçük yazı:** 1,19 mm (BEYAZ, YEŞİL, KAHVE kablo renk etiketleri). PLC pin yazıları 1,24 mm, antet etiketleri 1,55 mm. Ölçüm cihaz, antet ve kablo yazılarını kapsıyor. "…" ile kesilen yazı yok.
**Düzeltmediğim taşma ve binmeler** (yerleşim değişikliği gerektiriyor, küçük hata değil):
| Proje / sayfa | Sorun |
|---|---|
| Makine, **CPU PLC (1/2)** | K2 kontak aynası antedin üstüne taşıyor. K1 ve SSR1 aynaları `Y0.3`/`Y0.4` bağlantı yazıları ve `0VDC` kablolarıyla üst üste. |
| Makine, **CPU PLC (1/2)** | Soldaki `+24VDC` ve `0VDC` bağlantı yazılarının üstünden kablo geçiyor. B1/B2 çevresinde kablo etiketleri sıkışık. |
| Garaj, **KONTROL KARTI** | K9 kontak aynası `GPIO18` yazısına biniyor. Soldaki `+24VDC` ve `0VDC` yazılarının üstünden kablo geçiyor. |
| Garaj, **GİRİŞ GÜÇ** | `0VDC` etiketi `+36VDC` kablosunun kesiştiği noktaya denk geliyor (hafif). |
PDF'leri üretmek için geçici bir test yazdım ve test projesinin hedef çatısını geçici olarak değiştirdim. İkisi de geri alındı. PDF'ler `%TEMP%\t99pdf` klasöründe duruyor, repoya girmedi.
STATUS: SUCCESS
Files changed: `src/MYG.Electrical.Core/Rendering/EplanFrame.cs`, `src/MYG.Electrical.Core/Editing/EditorSession.cs`, `tests/MYG.Electrical.Core.Tests/EplanTitleBlockTests.cs`, `tests/MYG.Electrical.Core.Tests/ProjectPaperTests.cs`
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 hata, 0 uyarı; `dotnet test --solution MYG.Electrical.slnx --no-build` 516/516 geçti
Remaining: Yukarıdaki tabloda yazan binme ve taşmalar (CPU PLC (1/2), KONTROL KARTI, GİRİŞ GÜÇ) ayrı bir görev ister. `X[4]` kayınca değer sütunu daraldı, uzun Düzenleyen adı küçülür veya "…" ile kesilebilir.
