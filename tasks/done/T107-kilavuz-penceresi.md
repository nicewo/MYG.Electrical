---
model: sonnet
max_turns: 28
---
# Uygulama içi kılavuz penceresi (2/7)

Amaç: F1 ve Yardım → Kullanım kılavuzu tarayıcı yerine program içinde, internetsiz açılsın.

## Dosyalar
- src/MYG.Electrical.App/Views/GuideWindow.xaml(.cs): yeni; stil örneği ShortcutsWindow.xaml
- src/MYG.Electrical.App/Services/GuideRenderer.cs: yeni, Markdown → FlowDocument
- src/MYG.Electrical.App/MYG.Electrical.App.csproj ve Directory.Packages.props
- src/MYG.Electrical.App/ViewModels/MainViewModel.cs: `UserGuideCommand` (satır 107), Services/IDialogService.cs + DialogService.cs: `ShowGuide(string? topic)`

## Yapılacak
- `docs/kilavuz/*.md` ve kullandıkları `docs/images` resimleri uygulamaya Resource olarak gömülür. Kaynak tek yer: docs/kilavuz.
- Markdown ayrıştırma: Markdig'in güncel kararlı sürümü. THIRD-PARTY-NOTICES.md'ye lisansını ekle.
- Başlık, liste (iç içe), tablo, kalın, kod, kod bloğu, resim ve bağlantı desteklenir. Koyu tema renkleri Themes'ten gelir; tablo okunur, uzun satır kaydırılır, metin seçilip kopyalanabilir.
- Sol: konu ağacı (dosyanın `#` adı, altında `##` başlıkları). Sağ: içerik. Üstte geri ve ileri.
- Pencere modsuzdur: açıkken çizim yapılır. İkinci F1 yenisini açmaz, olanı öne getirir. Boyut ve konum hatırlanır.
- `.md` bağlantısı ve `#başlık` pencere içinde açılır; yalnız http(s) bağlantısı tarayıcıya gider.
- `BrandInfo.UserGuideUrl` kullanılmıyorsa kaldır. Diğer GitHub menüleri kalır.

## Kabul
- Kodda kılavuz için `OpenUrl` kalmadı; internet yokken açılır.
- 16 konu da hatasız işlenir; işlenemeyen öğe düz metin olarak görünür, program çökmez.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:28, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed:
- `src/MYG.Electrical.App/Services/GuideRenderer.cs` (yeni)
- `src/MYG.Electrical.App/Views/GuideWindow.xaml` ve `GuideWindow.xaml.cs` (yeni)
- `src/MYG.Electrical.App/Services/DialogService.cs`, `IDialogService.cs`, `AppSettingsService.cs` (pencere boyutu ve konumu)
- `src/MYG.Electrical.App/ViewModels/MainViewModel.cs`, `App.xaml.cs`, `BrandInfo.cs` (`UserGuideUrl` kaldırıldı)
- `src/MYG.Electrical.App/MYG.Electrical.App.csproj`, `Directory.Packages.props` (Markdig 1.8.0), `THIRD-PARTY-NOTICES.md`
- `tests/MYG.Electrical.Drawing.Tests`: `GuideRendererTests.cs` (yeni) ve `.csproj`. Görev listesinde yoktu; 16 konunun işlendiğini ve iç bağlantıların hedef bulduğunu doğrulamak için ekledim.
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata. `dotnet test --solution MYG.Electrical.slnx --no-build` 543/543 başarılı.
Remaining: Pencere çalıştırılıp elle denenmedi. F1, gömülü konu ve resimlerin yüklenmesi, koyu tema görünümü, geri/ileri ve boyut hatırlama uygulamada kontrol edilmeli. Kılavuza yeni bir resim eklenirse `.csproj` içine `Resource` satırı da eklenmeli.
