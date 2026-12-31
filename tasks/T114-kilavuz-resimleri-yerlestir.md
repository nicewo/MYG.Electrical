---
model: sonnet
max_turns: 18
---
# Ekran görüntülerini kılavuza yerleştir (2/2)

Amaç: resimler ilgili adımın yanında, hem uygulama içi kılavuzda hem GitHub'da görünsün.

Hazır olan: docs/images/kilavuz/NN-ad.png; NN kılavuz dosyasının numarası (06-sayfa-baglantisi → 06-kablolama.md). Uygulama docs/kilavuz'un kullandığı resimleri gömüyor.

## Dosyalar
- docs/kilavuz/*.md: yalnız numarası resimle eşleşenler; yeri `grep -n '^##'` ile bul
- src/MYG.Electrical.App/MYG.Electrical.App.csproj: alt klasörün gömüldüğünü denetle
- src/MYG.Electrical.App/Services/GuideRenderer.cs: resim gösterimi
- tests/MYG.Electrical.Core.Tests/GuideMenuTests.cs: resim denetimi ekle

## Yapılacak
- Her resmi anlattığı adımın hemen altına koy: `![Kısa açıklama](../images/kilavuz/06-sayfa-baglantisi.png)`. Açıklama resimde ne görüldüğünü söylesin. Klasörde olmayan resme bağlantı verme.
- Resim metnin yerini almaz; adımlar resimsiz de anlaşılır kalır.
- Eski resimlerden (docs/images) aynı şeyi gösteren varsa kılavuzdan çıkar, dosyayı silme.
- Pencerede resim genişliğe sığar, büyütülmez; tıklayınca gerçek boyda açılır, Esc kapatır.
- Test: kılavuzdaki her resim dosyası var; docs/images/kilavuz'da kullanılmayan resim yok.

## Kabul
- Test geçiyor, kırık resim yok.
- Gömülen resimlerin toplamı 4 MB altında; sonuçta toplamı yaz.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`
