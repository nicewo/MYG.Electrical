---
model: sonnet
max_turns: 28
---
# Kılavuz ekran görüntülerini araçla çek (1/2)

Amaç: kılavuz resimleri tek komutla, demo projelerden, hep güncel arayüzle üretilsin.

## Dosyalar
- tools/Screenshots/Program.cs: `Main` (27), `Save` (184), `SelectPage` (175)
- tools/Screenshots/Shot.cs: `Save` (139), `SaveWindow` (132), `Write` (146)
- tools/screenshots.ps1
- docs/images/kilavuz/*.png: yeni

## Yapılacak
- Araca `kilavuz` seçeneği ekle: `screenshots.ps1 -Kilavuz` çıktıyı docs/images/kilavuz'a yazar. Seçeneksiz çalışma ve docs/screenshots aynı kalır.
- `Shot`'a alan kırpma ekle: adı verilen panel ya da öğe tek başına kaydedilsin.
- Çekilecekler (samples/*.myge ile):
  01-ekran-duzeni (tüm pencere), 02-kagit-turu (proje özellikleri), 03-kapak, 05-hizala-secim (birkaç nesne seçili), 06-kablo-ozellikleri (kablo seçili, sağ panel), 06-sayfa-baglantisi, 07-kutuphane (Cihazlar sekmesi), 08-plc-sayfasi, 09-kablo-etiketi (pencere), 11-pano-yerlesimi, 11-kapak-yerlesimi, 12-drc (panelde sonuç), 13-revizyon (pencere)
- Pano görüntüleri için örnek projede bellekte pano ve kapak sayfası oluştur, ray, kanal ve otomatik yerleştirme uygula. samples dosyaları değişmez.
- Kırpılmış resim en çok 1400 px geniş, dosya en çok 300 KB. Yazılar okunur kalsın.
- Kullanıcının ayarına, kütüphane klasörüne ve gerçek projesine dokunma; araç zaten geçici klasör kullanıyor. Müşteri adı görünmesin.

## Kabul
- Komut hatasız biter, 13 resim oluşur. Her birini bir kez Read ile aç: boş, siyah, kesik ya da yanlış ekran varsa düzelt.
- Çekilemeyen resmi atla, sonuçta adını ve nedenini yaz.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `powershell -File tools/screenshots.ps1 -Kilavuz`


## Result (2027-01-01 01:27, elle tamamlandi)
13 resim docs/images/kilavuz altinda uretildi ve gozle kontrol edildi; hepsi 300 KB altinda. Guide.cs: PompaIstasyonu cekimleri basa alindi (kaydet sorusu araci kilitliyordu). Komut 34 sn, EXIT=0.
STATUS: SUCCESS
