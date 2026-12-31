# Başlangıç

## Kurulum ve güncelleme

1. [Son sürüm](https://github.com/nicewo/MYG.Electrical/releases/latest) sayfasından
   `MYG.Electrical-win-Setup.exe` dosyasını indirip çalıştırın. Yönetici izni gerekmez; program
   `%LocalAppData%\MYG.Electrical` altına kurulur, Başlat menüsüne ve masaüstüne kısayol eklenir.
2. Program imzasız olduğu için Windows SmartScreen uyarı verebilir: **Ek bilgi → Yine de çalıştır**.
3. Program her açılışta internet varsa yeni sürümü denetler, arka planda indirir ve
   **şimdi yeniden başlatılsın mı?** diye sorar. *Hayır* derseniz program kapanınca kurulur.
   Elle denetleme: **Yardım → Güncellemeleri denetle**. Kullanılan sürüm sağ alttaki durum çubuğunda yazar.

## Ekran düzeni

| Bölüm | İçerik |
|---|---|
| Üst menü | Dosya, Düzen, Görünüm, Ekle, Çizim, Pano, Sayfa, Proje, Raporlar, Araçlar, Yardım |
| Araç çubukları | Gruplu küçük simgeler: **Dosya**, **Düzen**, **Çizim** (seç, çizgi, dikdörtgen, metin, resim, bilgi alanı ▾), **Bağlantı** (sembol, dirsek, T, çapraz, potansiyel ▾, sayfa bağlantısı), **Cihaz tasarımı** (kutu, güç/motor/DI/DO/AI/AO/PLC pinleri, cihaz oluştur), **Sayfa**, **Proje** (DRC, numaralandırma, raporlar), **Görünüm**. Varsayılan: iki satır, hepsi açık (yeni proje / yeni sayfa menüde). Grubu sol kenarındaki noktalı tutamaktan sürükleyerek sırasını ya da satırını değiştirin; alanın dışına çekerseniz ayrı küçük pencere olur, köşesindeki çarpıyla kapanır. Kapanan grubu **Görünüm → Araç çubukları**'ndan (veya araç alanında sağ tık) yeniden açınca varsayılan yerine döner. Düzen kapanışta kaydedilir. |
| Sol panel | Proje ağacı, sayfalar, IEC sembol kütüphanesi (aranabilir) |
| Orta | Çizim alanı: beyaz sayfa, grid, antet |
| Sağ panel | Seçili nesnenin özellikleri; seçim yoksa sayfa ve proje (kapak/antet) bilgileri |
| Durum çubuğu | İmleç koordinatı (mm), zoom, grid/snap, kablo sayısı, aktif sayfa, sürüm |

## Paneller

Proje gezgini (sayfalar), Kütüphane, Özellikler, DRC, Mesajlar, Çapraz referanslar ve Proje bilgisi
Visual Studio'daki gibi **yerleştirilebilir panellerdir**:

- Başlıktaki **×** paneli gizler; **Görünüm → Paneller** menüsünden tekrar açılır.
- Başlıktan **sürükleyin**: ekranda çıkan hedeflere bırakarak sola/sağa/alta yerleştirin, başka panelle aynı
  sekme grubuna koyun veya boşa bırakıp **ayrı pencere** yapın (ikinci monitöre taşınabilir).
- Başlıktaki **raptiye** paneli kenara gizler (üstüne gelince açılır).
- Panel başlığına sağ tıklayınca çıkan menü: **Kayan** (serbest pencere), **Ayrı pencere**, **Yerleştir**,
  **Sekmeli belge olarak yerleştir**, **Otomatik gizle**, **Gizle**.
- Düzen kapanışta kaydedilir ve sonraki açılışta aynen gelir. **Görünüm → Paneller → Varsayılan düzene dön**
  ilk haline getirir.

Proje gezgini, projeyi ve sayfaları tek ağaçta gösterir; üstteki + ▲ ▼ ✕ düğmeleri sayfa ekler, taşır, siler.
Sayfaya tıklayınca açılır.
