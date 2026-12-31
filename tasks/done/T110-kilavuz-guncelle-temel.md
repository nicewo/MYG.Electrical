---
model: sonnet
max_turns: 26
---
# Kılavuz güncelleme: başlangıç, proje, çizim (5/7)

Amaç: temel konular programın bugünkü haliyle aynı olsun.

## Dosyalar
- docs/kilavuz/01-baslangic.md, 02-proje-ve-sayfalar.md, 05-cizim.md, 06-kablolama.md, 09-etiketler.md

## Yapılacak
- Yalnız adı geçen kılavuz dosyalarını aç. Kodu tarama, bir davranışı doğrulamak için grep kullan. Kodda bulamadığın özelliği yazma.
- 01: başa "İlk projeniz" ekle: yeni projeden PDF'e 8-10 kısa adım. Kılavuzun F1 ile açıldığını ve aramayı yaz. Kütüphane sekmelerini anlat: Semboller, Cihazlar, Pano, Kapak; sayfa türüne göre kendiliğinden seçilir.
- 02: varsayılan kağıt A4; Proje → Kağıt türü bütün sayfaları yerleştirir; sığmayan sayfa önce daraltılır, sonra küçültülür; "Sayfaları ızgaraya oturt" (`AlignProjectToGrid`). Sayfa ekleme menüsündeki dört sayfa türü.
- 05: küçültülmüş sayfada ızgara adımı (`Page.DrawingScale`), sağ tık menüsü.
- 06: sayfa bağlantısında yazı yeri (`PageLinkTextSide`), PLC giriş/çıkış kablo rengi kuralı ve "Renk yazısı" (`ColorHidden`), kablo eki görünümü (dolu nokta / Y bağlantı).
- 09: etiketleri düzenle (aktif sayfa / tüm proje), Shift+R.
- Bir kodu grep ile bulamazsan (görev yapılmamışsa) o maddeyi atla ve sonuçta yaz.
- Dil: sahadaki teknisyene, kısa cümle, önce ne yapılacağı sonra ne olacağı. Sürüm, görev numarası ve sınıf adı yazma.

## Kabul
- Kılavuz menü testi (`GuideMenuTests`) geçiyor, bağlantılar kırık değil.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:34, sonnet)
Local build: dotnet ok

Beş kılavuz dosyası güncellendi; grep ile bulunamadığı için atlanan madde yok.
"05: sağ tık menüsü" maddesini çizim alanındaki sağ tık menüsünün tamamının listesi olarak yazdım, çünkü bu menüde ızgarayla ilgili bir komut yok.
STATUS: SUCCESS
Files changed: docs/kilavuz/01-baslangic.md, docs/kilavuz/02-proje-ve-sayfalar.md, docs/kilavuz/05-cizim.md, docs/kilavuz/06-kablolama.md, docs/kilavuz/09-etiketler.md
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 hata, 0 uyarı; `dotnet test --solution MYG.Electrical.slnx --no-build` 558/558 başarılı
Remaining: none
