---
model: sonnet
max_turns: 25
---
# Kağıda sığdırma hesabı (1/5)

Amaç: bir sayfadaki çizimi başka kağıt boyuna yeniden yerleştiren, arayüzden bağımsız `PageRefit` sınıfı ve testi.

## Dosyalar (src/MYG.Electrical.Core)
- Editing/PageRefit.cs: yeni
- Editing/ObjectBounds.cs: `Get(obj, catalog)`, yalnız bak
- Rendering/PageLayout.cs: `DrawingArea(page, frame)`, yalnız bak
- Network/ProjectNetwork.cs: `Build(document, catalog)` (satır 50-60), yalnız bak
- Model/*.cs: yalnız konum/boyut alanları, `grep -n "double"` yeter
- tests/MYG.Electrical.Core.Tests/PageRefitTests.cs: yeni

## Yapılacak
Şema sayfası için sıra:
1. İçerik yeni çizim alanına sığıyorsa yalnız içeri taşı (grid adımının katı).
2. Sığmıyorsa boşlukları daralt: X ve Y ayrı ayrı, sembol/cihaz/yazı/resim/bağlantı sınırlarının dolu aralıkları katı kalır, aradaki boşluk en az 10 mm'ye iner. Kaydırma grid katıdır. Aynı X/Y'deki nesneler aynı kayar; çizgi, dikdörtgen, kablo uçları aynı fonksiyondan geçer.
3. Hâlâ sığmıyorsa hepsini tek oranla küçült: konumlar, sembol `Scale`, çizgi/dikdörtgen/resim boyutu, yazı ve alan yüksekliği, junction `Size`, etiket ofsetleri. Oranlı küçültmeden sonra grid'e yuvarlama yapma (hizalar bozulur).
- Kablolar pin hizasından otomatik oluşur: 2. adımdan sonra bağlantılar öncekiyle aynı değilse 2. adımı atla, doğrudan 3'ü uygula.
- Kağıt büyürse nesneler büyütülmez, yalnız alan içinde kalır.
- Kapak: en-boy oranı aynı olduğundan her şey tek oranla ölçeklenir (büyürken de).
- Sonuç: yeni nesne durumları (geri alınabilsin), uygulanan oran, sığdı mı. Nesne kimlikleri korunur.

## Kabul
- Testler: A3→A4 sonrası tüm sınırlar çizim alanında; kablo bağlantıları aynı; sığan sayfada ölçek 1; dönmüş sembol ve kapak örneği var.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 09:13, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Editing/PageRefit.cs (yeni), tests/MYG.Electrical.Core.Tests/PageRefitTests.cs (yeni)
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 hata, 0 uyarı; `dotnet test --solution MYG.Electrical.slnx --no-build` 508/508 başarılı
Remaining:
- Pano sayfası görevde tanımlı değildi: yalnız taşınıyor veya tek oranla küçültülüyor, `PanelScale` güncellenmiyor.
- Sınırlar `ObjectBounds` ile hesaplanıyor. Cihaz etiket yazıları bu sınırlara dahil olmadığı için kenarda alanın dışına taşabilir.
- Adı boyu boş (`NameHeight` null) cihaz pini yazıları küçültmede proje boyunda kalıyor.
