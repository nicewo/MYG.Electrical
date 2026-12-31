---
model: sonnet
max_turns: 22
---
# Bozulmuş sayfayı ızgaraya oturt komutu (3/3)

Amaç: eski sürümde A4'e geçirilip ızgara dışında kalmış sayfalar tek tıkla düzelsin.

Hazır olan: `PageRefit.Refit` eski ölçeği kendisi geri açıp sayfayı ızgarada yeniden yerleştirir; sonuç oranı `Page.DrawingScale`'e yazılır.

## Dosyalar
- src/MYG.Electrical.Core/Editing/EditorSession.Paper.cs: `SetProjectPaper` örnek
- src/MYG.Electrical.App/ViewModels/MainViewModel.Paper.cs: komut
- src/MYG.Electrical.App/Views/MainWindow.xaml: `_Proje` menüsü (331), "Kağıt türü"nün altı
- docs/KullanimKilavuzu.md: grep "Kağıt türü", 2-3 satır
- tests/MYG.Electrical.Core.Tests/ProjectGridFixTests.cs: yeni

## Yapılacak
- `EditorSession.AlignProjectToGrid()`: yalnız pinlerinden biri `5 * DrawingScale` ızgarasının dışında olan şema sayfaları; aynı kağıtta `Refit`. Düzgün sayfaya, kapağa ve panoya dokunma.
- Bağlantı kümesi değişecekse ya da sığmıyorsa o sayfayı olduğu gibi bırak ve adını sonuçta bildir. Elle bir nesnesi kaydırılmış sayfada nesneleri tek tek yuvarlama.
- Tek Ctrl+Z hepsini geri alır. Kablo bilgileri (numara, renk) korunur.
- Menü: "Sayfaları ızgaraya oturt". Durum çubuğu: "2 sayfa ızgaraya oturtuldu", bırakılan sayfa adları varsa ekle.
- Dosya açılınca böyle sayfa varsa durum çubuğunda bu komutu öner; kendiliğinden değiştirme.

## Kabul
- Test: 0.832 ölçekli, 59.057 gibi konumlu sayfa düzeliyor, bağlantı ve kablo verisi aynı; düzgün sayfa değişmiyor; geri alma çalışıyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`
