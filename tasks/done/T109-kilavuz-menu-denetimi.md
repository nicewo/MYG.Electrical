---
model: sonnet
max_turns: 22
---
# Kılavuzdaki menü adlarını programla eşitle (4/7)

Amaç: kılavuzda yazan her menü yolu programda gerçekten olsun, sonra da eskimesin.

## Dosyalar
- tests/MYG.Electrical.Core.Tests/GuideMenuTests.cs: yeni
- src/MYG.Electrical.App/Views/MainWindow.xaml: yalnız `MenuItem Header` ve `InputGestureText` satırları, değişmez
- src/MYG.Electrical.App/ShortcutCatalog.cs: yalnız bak
- docs/kilavuz/*.md: yalnız testin gösterdiği satırlar

## Yapılacak
- Test, md dosyalarında `Menü → Alt → Alt` biçimindeki yolları bulur (ilk parça üst menü adıysa) ve xaml'daki menü ağacında arar. Alt çizgi, "…" ve sondaki parantezli açıklama karşılaştırmada yok sayılır. xaml düz XML olarak okunur.
- Test, 16-kisayollar.md tablosundaki tuşları da ShortcutCatalog.cs ve xaml ile karşılaştırır: programda olup kılavuzda olmayan ve tersi hata verir.
- Hata iletisi dosya, satır ve en yakın gerçek menü adını yazar.
- Çıkan bütün farkları kılavuzda düzelt. Menüyü değiştirme.
- 01-baslangic.md "Ekran düzeni" tablosu: üst menü bugün Dosya, Düzen, Görünüm, Ekle, Çizim, Pano, Sayfa, Proje, Raporlar, Araçlar, Yardım.

## Kabul
- İki test de geçiyor ve bilerek bozulan bir menü adını yakalıyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:32, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: tests/MYG.Electrical.Core.Tests/GuideMenuTests.cs (yeni); docs/kilavuz/01-baslangic.md, 06-kablolama.md, 09-etiketler.md, 12-raporlar.md, 16-kisayollar.md
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 558/558 başarılı
Remaining: none
