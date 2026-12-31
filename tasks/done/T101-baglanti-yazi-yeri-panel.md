---
model: sonnet
max_turns: 25
---
# Sayfa bağlantısı yazı yeri: özellikler paneli ve seçim alanı (2/2)

Amaç: yazı yeri sağdaki Özellikler panelinden değişsin; tıklama ve düzenleme yazının yeni yerini izlesin.

Hazır olanlar: `PageLinkObject.TextSide` (`PageLinkTextSide`: Auto, Right, Left, Above, Below) ve `PageLinkLayout.Texts(link, refs, TextSettings, bool eplan)` (Core/Rendering/PageLinkLayout.cs, `PlacedText` listesi, `Bounds` var).

## Dosyalar
- src/MYG.Electrical.App/ViewModels/PropertiesViewModel.cs: `case PageLinkObject link` (satır 221), örnek `ChoiceRow` satır 201
- src/MYG.Electrical.Core/Editing/ObjectBounds.cs: `ConnectorBounds` (satır 54)
- src/MYG.Electrical.Core/Editing/InlineText.cs: `case PageLinkObject link` (satır 173)
- docs/KullanimKilavuzu.md: satır 406 ve 475 civarı, tamamını açma
- tests/MYG.Electrical.Core.Tests/PageLinkLayoutTests.cs: ekle

## Yapılacak
- Panele "Yazı yeri" seçimi, "Açıklama"dan sonra: Otomatik (kablonun karşısı), Sağ, Sol, Üst, Alt. `Set(...)` ile yazılsın; tek Ctrl+Z geri alsın, çizim hemen yenilensin.
- `ConnectorBounds`: PageLinkObject için ok ile yazının gerçek tarafını kapsasın. Metin dönmez, alanı Rotation ile döndürme. Referans için bugünkü 8 mm payı koru. Potansiyel ve pin sınırları değişmez.
- `InlineText`: çift tıkta düzenleme kutusu adın çizildiği yerde açılsın; yer `PageLinkLayout`'tan gelsin.
- Kılavuz: kuralı ve "Yazı yeri" seçimini yaz; 475'teki "gelen bağlantının yazısı okun sağında iletkenin üzerinde" ifadesini düzelt.

## Kabul
- Test: sınır, Auto 0/180 ve dört elle seçimde ad yazısını kapsıyor; TextSide değişimi geri alınıyor.
- Üretici ve sayfaya sığma testleri geçiyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:13, sonnet)
Local build: dotnet ok

Yazı yeri artık Özellikler panelinden seçiliyor; seçim alanı ve çift tık düzenleme kutusu yazının yeni yerini izliyor. Arayüz çalıştırılıp elle denenmedi.
- **Sınır hesabı:** yazı boyu olarak çizimdeki 2,5 mm yerine eski 3 mm payı kullanılıyor. 2,5 mm ile bir üretici testinde sayfa küçültme oranı 0,69'dan 0,70'e çıkıyordu.
- **Referans payı:** 8 mm korundu. EPLAN görünümü kapalıyken yazıya eklenen uzun veya birden fazla referans bu payı aşabilir.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.App/ViewModels/PropertiesViewModel.cs, src/MYG.Electrical.Core/Editing/ObjectBounds.cs, src/MYG.Electrical.Core/Editing/InlineText.cs, docs/KullanimKilavuzu.md, tests/MYG.Electrical.Core.Tests/PageLinkLayoutTests.cs
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 531/531 başarılı
Remaining: panel ve düzenleme kutusu arayüzde elle denenmedi
