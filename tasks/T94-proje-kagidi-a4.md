---
model: sonnet
max_turns: 25
---
# Proje kağıdı ayarı, varsayılan A4 (2/5)

Amaç: kağıt boyu projenin ayarı olsun, yeni proje A4 yatay başlasın.

## Dosyalar (src/)
- MYG.Electrical.Core/Pages/ProjectSettings.cs: `ProjectSettings`, `PaperFormat` eklenecek
- MYG.Electrical.Core/Pages/ProjectDocument.cs: `CurrentFormatVersion` (28), `CreateNew` (satır 77-99)
- MYG.Electrical.Core/Pages/CoverTemplate.cs: `Standard` (73) ve `Eplan` (130) varsayılan parametresi
- MYG.Electrical.Infrastructure/Serialization/ProjectSerializer.cs: `Migrate` (204)
- MYG.Electrical.Core/Editing/PageRefit.cs: kapak ölçekleme, yalnız kullan

## Yapılacak
- `ProjectSettings.PaperFormat` (`PageFormat`), yeni projede A4. Sürümü 29 yap; eski dosyada değer şema sayfalarının en çok kullanılan formatından alınır (yoksa A3). Eski dosyanın sayfaları açılışta DEĞİŞMEZ.
- `CreateNew`: kapak ve ilk sayfa proje kağıdıyla kurulur. Kullanıcının kayıtlı kapak şablonu A3 olsa da kapak A4'e oranla küçültülür. Çağıran başka format isteyebilsin (isteğe bağlı parametre).
- `CoverTemplate.Standard/Eplan` varsayılanı A4.
- `Page.Format` ve `CoverTemplate.Format` özelliklerinin A3 başlangıç değerine ve `Page.Create` varsayılanına DOKUNMA: eski dosyaların okunması buna bağlı olabilir.
- Varsayılanı A3 sayan testlerde yalnız beklentiyi düzelt ya da A3'ü açıkça ver.

## Kabul
- Test: yeni proje A4 yatay; A3 şablonla yeni projede kapak A4 ve içerik çerçeve içinde; v28 A3 dosya açılınca sayfalar A3 ve ayar A3; kaydet/aç ayarı korur.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`
