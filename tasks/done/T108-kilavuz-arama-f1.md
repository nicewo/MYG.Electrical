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


## Result (2026-12-31 17:30, sonnet)
Local build: dotnet ok

F1 artık o an yapılan işin konusunu açıyor, kılavuza da arama kutusu (Ctrl+F) eklendi. Pencereyi elle açıp aramayı, vurgulamayı ve F1'i denemedim.
- **Görev dosya listesi dışında değişenler:**
  - `MainWindow.xaml`: F1 yeni `ContextHelpCommand`'a bağlandı; menü eskisi gibi son konuyu açıyor.
  - `AppSettingsService.cs`: son konu kaydediliyor.
  - `GuideRenderer.cs`: başlık bağlantı adı kuralı Core'a taşındı, tek kaynak oldu.
- **Sürücü tanıma:** sembol kimliğinde `vfd`, `inverter`, `drive`, `servo` veya `softstarter` geçmesine bakılıyor.
- **Çizgiler:** seçili çizgi ve bağlantı noktası (junction) da 06-kablolama konusunu açıyor.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Help/GuideIndex.cs (yeni), tests/MYG.Electrical.Core.Tests/GuideIndexTests.cs (yeni), src/MYG.Electrical.App/Views/GuideWindow.xaml, src/MYG.Electrical.App/Views/GuideWindow.xaml.cs, src/MYG.Electrical.App/Views/MainWindow.xaml, src/MYG.Electrical.App/ViewModels/MainViewModel.cs, src/MYG.Electrical.App/Services/GuideRenderer.cs, src/MYG.Electrical.App/Services/AppSettingsService.cs
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` başarılı (0 uyarı, 0 hata); `dotnet test --solution MYG.Electrical.slnx --no-build` 556/556 geçti
Remaining: arama arayüzü, vurgulama ve F1 elle denenmedi
