---
model: sonnet
max_turns: 28
---
# Kılavuz güncelleme: cihazlar, raporlar, çıktı (7/7)

Amaç: kalan konular programın bugünkü haliyle aynı olsun.

## Dosyalar
- docs/kilavuz/07-cihazlar.md, 08-plc-ve-surucu.md, 12-raporlar.md, 13-cikti-ve-revizyon.md, 15-sorun-giderme.md

## Yapılacak
- Yalnız adı geçen kılavuz dosyalarını aç. Kodu tarama, bir davranışı doğrulamak için grep kullan. Kodda bulamadığın özelliği yazma.
- 07: kütüphane sekmeleri, favoriler, cihaz ölçüsü alanı, kütüphaneden düzenleme ve silme.
- 08: kütüphanede bugün bulunan PLC ve sürücü modellerini `src/MYG.Electrical.Symbols` altında ad grep'iyle denetle, listeyi eşitle.
- 12: Raporlar menüsündeki her komut için tek satırlık tablo (ne içerir, dosya türü). DRC kural kodları listesini `src/MYG.Electrical.Core/Drc` içindeki kodlarla eşitle (grep `DRC-`).
- 13: Yazdır (Ctrl+P) ile doğrudan yazdırma, sayfa seçimi ve siyah-beyaz; rapor sayfaları listesine kablolama listesi (kodda varsa).
- 15: şu sorular olsun: kablo neden bağlanmıyor (hat, yön, ızgara), kablo renginin kendiliğinden yazılması, sayfa A4'e sığmıyor, SmartScreen uyarısı, çöküş sonrası kurtarma, bulut klasöründe cihaz görünmüyor, log klasörü.
- Akım, kesit, gerilim gibi değerleri ve standart numaralarını değiştirme; koddaki tabloyla farklıysa düzeltmeden sonuçta bildir.
- Dil: sahadaki teknisyene, kısa cümle. Sınıf adı yazma.

## Kabul
- `GuideMenuTests` geçiyor, bağlantılar kırık değil, README'deki kılavuz bağlantısı çalışıyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:38, sonnet)
Local build: dotnet ok

Dört kılavuz dosyası güncellendi: cihazlar, raporlar, çıktı ve sorun giderme. `08-plc-ve-surucu.md` değişmedi, çünkü PLC ve sürücü model listesi kütüphaneyle zaten aynıydı. Kesit denetimindeki Iz değerleri de koddaki tabloyla aynı.
STATUS: SUCCESS
Files changed: docs/kilavuz/07-cihazlar.md, docs/kilavuz/12-raporlar.md, docs/kilavuz/13-cikti-ve-revizyon.md, docs/kilavuz/15-sorun-giderme.md
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 558/558 geçti
Remaining: none
