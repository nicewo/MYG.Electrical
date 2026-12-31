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
