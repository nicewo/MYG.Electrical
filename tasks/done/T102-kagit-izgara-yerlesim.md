---
model: sonnet
max_turns: 28
---
# Kağıt değişince ızgarada kal: yerleşim hesabı (1/3)

Amaç: şema sayfası küçültülünce nesneler ve pinler ızgara dışına düşmesin (bugün A3→A4'te ölçek 0.832, x = 59.057 kalıyor).

## Dosyalar
- src/MYG.Electrical.Core/Editing/PageRefit.cs: `Refit` (28), `Scaled` (81), `Shift` (sonda), `MinGapMm`
- src/MYG.Electrical.Core/Pages/Page.cs: yeni `DrawingScale` (varsayılan 1)
- src/MYG.Electrical.Core/Editing/EditorSession.Paper.cs: `SetProjectPaper`
- src/MYG.Electrical.Core/Editing/EditorSession.cs: satır 594, şablondan sayfa
- tests/MYG.Electrical.Core.Tests/PageRefitTests.cs

## Yapılacak
- `Page.DrawingScale`: şema sayfasının çizim oranı. Eski dosyada alan yoksa 1. Kapak ve pano sayfasında hep 1.
- Şemada sıra: taşı → boşluğu en az 10 mm'ye daralt → olmazsa en az 5 mm'ye daralt → en son ölçekle.
- Şema ölçeği yalnız 0.9, 0.8, 0.7 ... 0.3; sığan en büyüğü. Ölçekten sonra bütün nesneler `5 * oran` mm'nin katına taşınır (0.8'de 4 mm); kayan nokta artığı kalmaz. Ortalama da bu adımla yapılır.
- Başlamadan önce sayfa zaten ölçekliyse 1'e geri aç, sonra yerleştir. Oran `DrawingScale`; o 1 ama cihazların hepsinin `Scale` değeri aynı ve 1'den küçükse (eski dosya) o değer. Böylece A3→A4→A3 ölçek 1'e döner.
- `PageRefitResult.Scale` sayfanın yeni çizim oranıdır; iki çağıran da `DrawingScale`'e yazar, geri alma eski değeri getirir.
- Kapak ve pano davranışı değişmez.
- Yeni alan: `ProjectDocument.CurrentFormatVersion` +1, `ProjectSerializer.Migrate` adımı.

## Kabul
- Test: sığmayan A3 şema → A4: bütün pinler `5 * oran` katında, bağlantılar aynı, içerik alanda; 5 mm daraltmayla sığan sayfa ölçek 1'de kalıyor; A3→A4→A3 ölçek 1; geri al `DrawingScale`'i döndürüyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:17, sonnet)
Local build: dotnet ok

Kağıt küçültülünce şema artık sırayla taşınıyor, boşluklar 10 mm'ye, sonra 5 mm'ye daraltılıyor, en son 0.9–0.3 kademeleriyle ölçekleniyor. Derleme uyarısız, 534 testin tamamı geçti.
- **Izgara dışı pinler:** Bazı sembol pinleri 5 mm ızgarada değil (üreticideki `ETH` pini 4 mm ofsette). Her nesneyi tek tek ızgaraya oturtmak bu bağlantıyı koparıyordu. Böyle sayfalarda nesneler yalnız birlikte kaydırılıyor; bağlantılar korunuyor, ama o pinler `5 * oran` katında olmayabiliyor.
- **Daha küçük oran:** Kademeli ölçek yüzünden üreticinin A4'teki geniş PLC sayfaları artık 0.69 yerine 0.60'a küçülüyor. İlgili testin beklentisini buna göre güncelledim.
- **Örnek projeler:** `samples/` altındaki üç dosyaya elle `formatVersion: 31` ve `drawingScale: 1` yazdım; çizimleri yeniden üretmedim.
- **A3→A4→A3:** Ölçek 1'e dönüyor, ancak daraltılan boşluklar geri açılmıyor.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Editing/PageRefit.cs, src/MYG.Electrical.Core/Editing/EditorSession.Paper.cs, src/MYG.Electrical.Core/Editing/EditorSession.cs, src/MYG.Electrical.Core/Pages/Page.cs, src/MYG.Electrical.Core/Pages/ProjectDocument.cs, src/MYG.Electrical.Infrastructure/Serialization/ProjectSerializer.cs, tests/MYG.Electrical.Core.Tests/PageRefitTests.cs, tests/MYG.Electrical.Serialization.Tests/FormatCompatibilityTests.cs, tests/MYG.Electrical.Serialization.Tests/MachineGeneratorTests.cs, samples/DuzHatSirlama.myge, samples/KamaraFirin.myge, samples/PompaIstasyonu.myge
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` başarılı (0 uyarı, 0 hata); `dotnet test --solution MYG.Electrical.slnx --no-build` 534/534 geçti
Remaining: ızgara dışı pinli sembol içeren ölçekli sayfalarda bu pinler `5 * oran` katında olmayabilir
