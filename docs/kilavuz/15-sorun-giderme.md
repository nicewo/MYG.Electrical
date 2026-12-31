# Sorun giderme

## Kablo neden bağlanmıyor?

- **Hat:** iki pin aynı yatay ya da dikey hatta olmalı.
- **Yön:** pinler birbirine bakmalı. Gerekirse cihazı **R** ile döndürün.
- **Araya giren pin:** daha yakında uygun pin varsa kablo ona gider.
- **Izgara:** **Görünüm → Izgaraya yakala** açık olsun. Kaymış sayfalar için **Proje → Sayfaları ızgaraya oturt**.
- Dönüş gerekiyorsa bağlantı noktası kullanın (bkz. [Kablolama](06-kablolama.md)).

## Kablo rengi kendiliğinden yazılıyor

- **Kablo rengini yaz** açıksa renk kablonun yanında görünür. İstemiyorsanız bu işareti kaldırın: boş alana
  tıklayın, sağ panelde **Görünüm (EPLAN)** bölümü.
- PLC giriş ve çıkışına bağlı kablolar aynı bölümdeki **PLC giriş / çıkış kablosu rengi** ayarını alır.
- Elle renk verdiğiniz kablo kendi rengini korur.

## Sayfa A4'e sığmıyor

- **Proje → Kağıt türü → A4** sayfaları A4'e yerleştirir, gerekirse küçültür.
- Sığmayan sayfa olduğu gibi kalır ve adı bir pencerede yazılır. O sayfayı ikiye bölün ya da **A3** seçin.
- Pano yerleşimi sayfasında **Kağıda sığdır (A4, en büyük çizim)** komutunu kullanın.

## Windows SmartScreen uyarısı

Program imzasız olduğu için çıkabilir: **Ek bilgi → Yine de çalıştır**.

## Program çöktü ya da elektrik kesildi

Programı yeniden açın. Kurtarma kopyası varsa sorar:

- **Evet:** kurtarılan çalışmayı açar. Kontrol edip **Ctrl+S** ile kaydedin.
- **Hayır:** kopyayı siler.
- **İptal:** sonraki açılışta yine sorar.

## Bulut klasöründe cihaz görünmüyor

- İki bilgisayarda da **Araçlar → Kütüphane klasörü…** aynı bulut klasörünü göstermeli.
- Bulut sürücüsü bağlı olsun ve eşitleme bitsin. Sürücü kapalıyken açtıysanız programı yeniden başlatın.
- **Araçlar → Kütüphane klasörünü aç** ile `Devices\` içinde cihazın dosyası geldi mi bakın.
- Ayrıntı: [Kütüphane klasörü](07-cihazlar.md#kütüphane-klasörü-bulut-birden-fazla-bilgisayar).

## Log klasörü ve hata bildirimi

- **Loglar:** Araçlar → Log klasörünü aç (`%LocalAppData%\MYG.Electrical\logs`).
- **Hata bildirimi ve öneriler:** Yardım → Hata bildir / öneri (GitHub Issues). Mümkünse son log dosyasını ekleyin.
