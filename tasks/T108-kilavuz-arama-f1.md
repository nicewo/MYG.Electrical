---
model: sonnet
max_turns: 22
---
# Kılavuzda arama ve duruma göre F1 (3/7)

Amaç: teknisyen aradığını yazarak bulsun, F1 o an yaptığı işin konusunu açsın.

Hazır olan: `GuideWindow` ve `IDialogService.ShowGuide(string? topic)`; konular `docs/kilavuz/NN-ad.md`, uygulamaya gömülü.

## Dosyalar
- src/MYG.Electrical.Core/Help/GuideIndex.cs: yeni, saf metin işi (konu, başlık, arama, F1 eşlemesi)
- src/MYG.Electrical.App/Views/GuideWindow.xaml(.cs)
- src/MYG.Electrical.App/ViewModels/MainViewModel.cs: `UserGuideCommand`
- tests/MYG.Electrical.Core.Tests/GuideIndexTests.cs: yeni

## Yapılacak
- Arama kutusu (Ctrl+F): bütün konularda arar, sonuçta konu, başlık ve kısa alıntı görünür. Türkçe büyük/küçük harf (İ/i, I/ı) ve aksansız yazım eşleşir ("sigorta secimi", "KABLO"). Birden çok kelimenin hepsi aranır; başlıkta geçen önce gelir.
- Sonuca tıklayınca o başlığa gider ve kelimeyi vurgular.
- F1 eşlemesi: pano veya kapak yerleşim sayfası → 11-pano, kapak sayfası → 03-kapak, seçili kablo, klemens, potansiyel ya da sayfa bağlantısı → 06-kablolama, PLC veya sürücü → 08-plc-ve-surucu, diğer cihaz → 07-cihazlar. Seçim yoksa son açılan konu, ilk kullanımda 01-baslangic.
- Menüden açınca hep son konu.

## Kabul
- Test: Türkçe harf eşleşmesi, çok kelime, başlık önceliği, boş arama, F1 eşlemesi.
- Eşlemedeki her konu dosyası gerçekten var (test).

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`
