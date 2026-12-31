---
model: sonnet
max_turns: 28
---
# Kılavuz: pano yerleşimi bölümünü yaz (6/7)

Amaç: pano yerleşimi baştan sona anlatılsın; bugün yalnız delik planı ve kapak dizilimi yazılı.

## Dosyalar
- docs/kilavuz/11-pano.md
- Yalnız bak: src/MYG.Electrical.App/Views/MainWindow.xaml satır 251-316 (`Pa_no` menüsü), src/MYG.Electrical.App/ViewModels/MainViewModel.Panel.cs, src/MYG.Electrical.Core/Editing/EditorSession.Panel.cs (public üyelerin özet yorumları)

## Yapılacak
- Yalnız adı geçen kılavuz dosyalarını aç. Kodu tarama, bir davranışı doğrulamak için grep kullan. Kodda bulamadığın özelliği yazma.
- Bölüm iş sırasını izlesin: sayfa açma ve pano ölçüsü → DIN ray → kablo kanalı ölçüleri → cihaz yerleştirme (sırayla, otomatik, kütüphanedeki Pano sekmesinden) → ölçü → kapak → denetim → listeler.
- Ayrıca anlat: ölçüsü olmayan cihazda tahmini ölçü ve doğrusunun nereye girileceği, cihaz ölçülerini yenile, ilerleme sayacı ve süzgeç, bağlantı çizgileri, kanal doluluğu, denetim işaretleri, şemada / panoda göster, ölçek ve "Kağıda sığdır".
- Pano menüsündeki her liste için tek satırlık tablo: ne içerir, kim kullanır, dosya türü.
- Delik planındaki ölçü, pay ve uyarıların hiçbiri kaybolmaz. Kesim ve delik ölçüsünün üretimden önce cihazın kendi belgesinden doğrulanacağını yaz.
- Dil: sahadaki teknisyene, kısa cümle, numaralı adımlar. Sınıf adı yazma.

## Kabul
- Pano menüsündeki her komut bölümde geçiyor; `GuideMenuTests` geçiyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`
