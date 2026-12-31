---
model: sonnet
max_turns: 25
---
# Sayfa bağlantısı yazı yeri: çekirdek ve çizim (1/2)

Amaç: sayfa bağlantısı okunun yazısı kablonun karşı tarafında dursun, istenirse elle seçilebilsin.

## Dosyalar
- src/MYG.Electrical.Core/Model/ConnectorObjects.cs: `PageLinkObject` (satır 122)
- src/MYG.Electrical.Core/Rendering/PageLinkLayout.cs: yeni
- src/MYG.Electrical.Core/Rendering/SceneComposer.cs: `ComposePageLink` (satır 368-420)
- tests/MYG.Electrical.Core.Tests/PageLinkLayoutTests.cs: yeni
- Yalnız bak: `PlacedText` (AnnotationLayout.cs:11), `ConnectorGeometry` (ColorScheme.cs:99)

## Yapılacak
- `enum PageLinkTextSide { Auto, Right, Left, Above, Below }`; `PageLinkObject.TextSide` (varsayılan Auto), `CloneWithNewId` kopyalasın. Eski dosyada alan yoksa Auto.
- `PageLinkLayout.Texts(link, refs, TextSettings, bool eplan)`: ad ve referans için `PlacedText` listesi. Yer hesabı yalnız burada; ComposePageLink bunu çizsin.
- Auto: kablo `link.Direction` yönünde çıkar. Left ise yazı sağda, Right ise solda. Up/Down bugünkü yerinde kalsın.
- Bugünkü hata: EPLAN dalında Direction Right iken yazı iletkenin üstüne biniyor (`link.Anchor + 0.6`).
- Solda: "AD / 5.9" sırası aynı, bloğun sağ ucu okun sol kenarından 1.5 mm uzakta. Sağda: sol ucu okun sağ kenarından 1.5 mm.
- Above/Below: ok gövdesine göre ortalı, oka ve kabloya değmez.
- Elle seçilen taraf kablonun tarafıysa yazı iletkenin üstüne kaldırılır, çizgiye binmez.
- Okun şekli, yönü, pin yeri, yazı boyları ve renkler değişmez. EPLAN olmayan görünüm de aynı kurala uyar.
- Yeni alan: `ProjectDocument.CurrentFormatVersion` +1, `ProjectSerializer.Migrate` adımı.

## Kabul
- Test: Rotation 0 yazı sağda, 180 solda; iki görünümde de yazı ok ve kabloyla kesişmiyor; dört elle seçim; clone TextSide'ı koruyor.
- Eski yeri bekleyen test varsa yeni kurala göre güncelle.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:10, sonnet)
Local build: dotnet ok

Sayfa bağlantısı yazısı artık Auto'da kablonun karşı tarafında duruyor, istenirse dört taraftan biri seçilebiliyor. Elle seçim şimdilik yalnız modelde var; panel arayüzü T101'in işi.
- **EPLAN üst üste binme:** Direction Right iken yazının iletkene binmesi düzeldi. Yer hesabı artık yalnız `PageLinkLayout` içinde.
- **Dosya formatı:** sürüm 30 oldu. `textSide` Auto iken dosyaya yazılmıyor, bu yüzden `samples/` dosyalarında yalnız sürüm satırı değişti.
- **Dikey kablo:** Auto'da yazı eski yerinde kaldı.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Model/ConnectorObjects.cs, src/MYG.Electrical.Core/Rendering/PageLinkLayout.cs (yeni), src/MYG.Electrical.Core/Rendering/SceneComposer.cs, src/MYG.Electrical.Core/Pages/ProjectDocument.cs, src/MYG.Electrical.Infrastructure/Serialization/ProjectSerializer.cs, tests/MYG.Electrical.Core.Tests/PageLinkLayoutTests.cs (yeni), tests/MYG.Electrical.Serialization.Tests/FormatCompatibilityTests.cs, samples/PompaIstasyonu.myge, samples/KamaraFirin.myge, samples/DuzHatSirlama.myge
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 hata, 0 uyarı; `dotnet test --solution MYG.Electrical.slnx --no-build` 524/524 geçti
Remaining: Ekranda ve çıktıda görsel kontrol yapılmadı.
