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


## Result (2027-01-01 12:00, sonnet)
Local build: dotnet ok

13 ekran görüntüsü kılavuzda ilgili adımların yanına yerleştirildi; derleme uyarısız, 559 testin hepsi geçti.
- **Boyut:** gömülen resimlerin toplamı 1.493.699 bayt (yaklaşık 1,42 MiB), 4 MB sınırının altında. Bunun 1.429.644 baytı yeni görüntüler, kalanı iki eski resim.
- **Eski resimler:** `klemens-koprusu.png` ve `eplan-gorunum.png` kaldı, çünkü yeni görüntülerin hiçbiri aynı şeyi göstermiyor.
- **Pencere davranışı:** resme tıklayınca gerçek boyda açılıyor, Esc kapatıyor. Bunu uygulamayı çalıştırıp elle denemedim, GitHub görünümüne de bakmadım.
STATUS: SUCCESS
Files changed: docs/kilavuz/{01-baslangic, 02-proje-ve-sayfalar, 03-kapak, 05-cizim, 06-kablolama, 07-cihazlar, 08-plc-ve-surucu, 09-etiketler, 11-pano, 12-raporlar, 13-cikti-ve-revizyon}.md, src/MYG.Electrical.App/MYG.Electrical.App.csproj, src/MYG.Electrical.App/Services/GuideRenderer.cs, tests/MYG.Electrical.Core.Tests/GuideMenuTests.cs
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 559/559 geçti
Remaining: `08-plc-sayfasi.png` eski küçük "DI 8" / "CPU" kutularını gösteriyor. Aynı kılavuz (08) bu kutuların listeden kaldırıldığını ve PLC'nin A4 tek kutu düzeninde olduğunu yazıyor. Görüntünün EPLAN düzeniyle yeniden çekilmesi iyi olur. Resim penceresi ayrıca elle denenmeli.
