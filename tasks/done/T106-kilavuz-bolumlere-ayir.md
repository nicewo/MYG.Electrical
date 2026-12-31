---
model: sonnet
max_turns: 18
---
# Kılavuzu bölüm dosyalarına ayır (1/7)

Amaç: 655 satırlık tek dosya, uygulama içinde konu konu açılabilecek küçük dosyalara ayrılsın.

## Dosyalar
- docs/KullanimKilavuzu.md: tamamını okuma; başlıkları `grep -n '^##'` ile al, betikle böl
- docs/KlavyeKisayollari.md
- docs/kilavuz/*.md: yeni

## Yapılacak
Eski başlık → yeni dosya (sırayla birleştir):
- 01-baslangic: 1, 2, 4a
- 02-proje-ve-sayfalar: 3
- 03-kapak: 3a
- 04-yapay-zeka: 3b
- 05-cizim: 4, 7
- 06-kablolama: 6, 5b, 5b-1, 5f
- 07-cihazlar: 5, 5e
- 08-plc-ve-surucu: 5-PLC, 5-SÜRÜCÜ, 5a ve altındaki "Sürücü ve diğer cihazlar"
- 09-etiketler: 5c, 5a-2
- 10-eplan-gorunumu: 5b-2
- 11-pano: 5k, 5j
- 12-raporlar: 5d, 5l, 5g
- 13-cikti-ve-revizyon: 9, 5h, 5i
- 14-dosya: 8
- 15-sorun-giderme: 10
- 16-kisayollar: KlavyeKisayollari.md içeriği

Kurallar:
- Her dosya tek `#` konu adıyla başlar, altında numarasız `##` başlıklar. "5b-2." gibi numaralar kalkar.
- Metin kaybolmaz. "bkz. 5e" gibi atıflar dosya bağlantısı olur: `[Kütüphane klasörü](07-cihazlar.md#kütüphane-klasörü)`. Resim yolları `../images/...`.
- docs/KullanimKilavuzu.md yalnız giriş cümlesi ve konu bağlantıları listesi olarak kalır. docs/KlavyeKisayollari.md yeni dosyaya tek satır bağlantı verir.

## Kabul
- Betikle karşılaştır: başlık ve atıf satırları dışında eski dosyanın her satırı yeni dosyalarda bir kez var.
- Kırık bağlantı yok.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 17:24, sonnet)
Local build: dotnet ok

Kılavuz bölüm dosyalarına ayrıldı; satır ve bağlantı denetimi ile build/test geçti, şimdi sonucu raporluyorum.
Kılavuz `docs/kilavuz/` altında 16 dosyaya ayrıldı. Bir noktada görevdeki örnekten ayrıldım: başlık parantezli kısmıyla korunduğu için bağlantı `#kütüphane-klasörü-bulut-birden-fazla-bilgisayar` oldu; örnekteki kısa `#kütüphane-klasörü` kırık kalırdı.
STATUS: SUCCESS
Files changed: docs/KullanimKilavuzu.md, docs/KlavyeKisayollari.md, docs/kilavuz/01-baslangic.md … 16-kisayollar.md (16 yeni dosya)
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo`: 0 uyarı, 0 hata. `dotnet test --solution MYG.Electrical.slnx --no-build`: 541/541 başarılı. Bölme betiğinin karşılaştırması (boş, başlık ve atıf satırları hariç): eksik 0, fazla 0, kırık göreli bağlantı yok.
Remaining: none
