---
model: sonnet
max_turns: 22
---
# Ölçekli sayfada ızgara ve yeni nesne (2/3)

Amaç: küçültülmüş sayfada sonradan taşınan, eklenen, yapıştırılan nesne eskilerle aynı hatta kalsın.

Hazır olan: `Page.DrawingScale` (1 = ölçeksiz; 0.8 sayfada nesneler 4 mm katında, semboller Scale 0.8).

## Dosyalar
- src/MYG.Electrical.Core/Editing/EditorSession.Panel.cs: `GridSpacing` (16)
- src/MYG.Electrical.Core/Editing/EditorSession.cs: `PlaceSymbol` (301), `PlaceDevice` (350), 385'teki yerleştirme, `Paste` (614)
- src/MYG.Electrical.Drawing/DrawingCanvas.cs: önizleme (499)
- tests/MYG.Electrical.Core.Tests/DrawingScaleTests.cs: yeni

## Yapılacak
- Şema sayfasında `GridSpacing = Settings.GridSpacing * DrawingScale`. Pano sayfası aynı kalır. Görünen ızgara ve ok tuşu adımı zaten buradan geliyor.
- Yeni sembol ve cihaz sayfanın oranıyla eklenir; önizleme aynı boyda görünür.
- Yapıştırma: kaynak sayfanın oranı farklıysa grup hedef orana çevrilir (konum + ölçek), sonra hedef ızgaraya oturur; aradaki bağlantılar korunur. Yapıştırma kaydırması da ızgara katıdır.
- Oran 1 olan sayfada hiçbir davranış değişmez.

## Kabul
- Test: 0.8 sayfada eklenen sembolün pinleri 4 mm katında ve eski bir cihazla hizalanınca kablo oluşuyor; 1 → 0.8 yapıştırmada bağlantı sayısı aynı; oran 1'de eski sonuç.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:18, sonnet)
Local build: dotnet ok

Küçültülmüş şema sayfasında ızgara, yeni sembol ve cihaz, önizleme ve yapıştırma artık sayfanın çizim oranını kullanıyor.
- Listede olmayan `PageRefit.cs` dosyasına, mevcut ölçekleme ve ızgaraya oturtma mantığını yapıştırmada kullanmak için `Rescale` ekledim.
- Oran kuralı yalnız sembol ve cihazlara uygulanıyor. Sonradan eklenen bağlantı noktası, potansiyel oku gibi nesnelerin boyutu değişmiyor, yalnız yeni ızgaraya oturuyor.
- Önizlemeyi uygulama arayüzünde elle denemedim.
STATUS: SUCCESS
Files changed: `src/MYG.Electrical.Core/Editing/EditorSession.Panel.cs`, `src/MYG.Electrical.Core/Editing/EditorSession.cs`, `src/MYG.Electrical.Core/Editing/PageRefit.cs`, `src/MYG.Electrical.Drawing/DrawingCanvas.cs`, `tests/MYG.Electrical.Core.Tests/DrawingScaleTests.cs` (yeni)
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 537/537 başarılı
Remaining: none
