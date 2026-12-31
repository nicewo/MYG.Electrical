---
model: sonnet
max_turns: 25
---
# Tüm projeyi yeni kağıda geçir (3/5)

Amaç: `EditorSession.SetProjectPaper(PageFormat)` bütün sayfaları yeni kağıda yeniden yerleştirsin, tek Ctrl+Z ile geri alınsın.

## Dosyalar (src/MYG.Electrical.Core)
- Editing/EditorSession.Paper.cs: yeni (partial)
- Editing/EditorSession.cs: `AddPage` (77-86), `BeginBatch` (234), `SetDocumentProperty` (734)
- Editing/EditorSession.Panel.cs: `FitPanelToPaper` (59-87), örnek al
- Cabinet/PanelGeometry.cs: `ChooseLayout` (93), `Fits` (250), `Rescale` (218)
- tests/MYG.Electrical.Core.Tests/ProjectPaperTests.cs: yeni

## Yapılacak
- Şema ve kapak: `PageRefit` (Editing/PageRefit.cs) sonucu geri alınabilir komutla uygulanır. Sayfa yönü korunur.
- Pano sayfası: `PageRefit` kullanılmaz; seçilen kağıtta panonun sığdığı en büyük standart ölçek (`PanelGeometry.Scales`) seçilir ve `PanelRescaleCommand` ile uygulanır. Gerçek mm ölçüleri değişmez. Hiçbir ölçek sığmıyorsa sayfa olduğu gibi kalır ve sonuçta bildirilir.
- `Settings.PaperFormat` aynı batch içinde değişir. Batch sonunda etiketler `ArrangeLabels(allPages: true)` ile yalnız gerekliyse düzenlenir; kablo numaraları değişmez.
- Etkin sayfa ve ekran olayları (`PagesChanged`) doğru kalır.
- `AddPage` yeni sayfayı proje kağıdıyla açar (şu an etkin sayfanınkini alıyor).
- Dönen sonuç: değişen sayfa sayısı, küçültülen sayfaların adı ve oranı, sığmayanlar.

## Kabul
- Test: kapak + 2 şema + pano içeren A3 proje A4 olur, içerik çerçevede; bağlantılar ve kablo numaraları aynı; tek geri al hepsini ve ayarı birebir eski haline getirir; yinele çalışır.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 09:17, sonnet)
Local build: dotnet ok

`EditorSession.SetProjectPaper(PageFormat)` eklendi. Bütün sayfaları yeni kağıda yerleştiriyor ve tek Ctrl+Z ile geri alınıyor. `AddPage` artık yeni sayfayı proje kağıdıyla açıyor. Arayüze henüz bağlanmadı.
- Kağıdı zaten hedef formatta olan sayfalara dokunulmuyor.
- Panosu (`Enclosure`) olmayan pano sayfasında yalnız kağıt değişiyor, ölçek aynı kalıyor.
- Geri/ileri almada bütün sayfaların kabloları baştan hesaplanıyor. Aksi halde etkin olmayan sayfalarda eski kablo önbelleği kalırdı.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Editing/EditorSession.Paper.cs (yeni), src/MYG.Electrical.Core/Editing/EditorSession.cs, tests/MYG.Electrical.Core.Tests/ProjectPaperTests.cs (yeni)
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo`: 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build`: 512/512 başarılı
Remaining: none
