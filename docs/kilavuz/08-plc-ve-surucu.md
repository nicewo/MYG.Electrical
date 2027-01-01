# PLC ve sürücü

## PLC ve G/Ç modülleri (EPLAN düzeni)

Cihazlar → **PLC ve Otomasyon** altında marka (Delta, Siemens, VEICHI, Genel), içinde model: firma EPLAN projelerindeki gibi A4 yatay sayfaya tek kutu
(sayfanın soluna, x ≈ 25 mm'ye koyun): üst kenarda 8 giriş, alt kenarda 8 çıkış (25 mm aralık), solda besleme ve
haberleşme uçları, sağda ortak uçlar (S/S, C0, COM, UP/ZP, 3L+/3M), içinde dik model yazısı.

![PLC girişleri sayfası: sensör ve kontaklar DI 8 modülünün girişlerine bağlı, sağda CPU](../images/kilavuz/08-plc-sayfasi.png)

- **Hazır modeller:** Delta AS228T/P/R-A, DVP12SE11R/T, DVP12SA211R/T, DVP12SA11R; Siemens CPU 1211C, 1212C,
  1214C DC/DC/DC ve DC/DC/RLY; VEICHI VC5-1616MAT, VC-0808ENT/ENR, VC-0016ENT, VC-1600ENN, VH210-0808TN,
  VH-0808ETN; ayrıca markasız 8/16 kanallı CPU, giriş, çıkış, analog modüller.
- **Tek kutu:** bütün kanallar tek sayfada. 8 kanala kadar 25 mm aralık (işlev yazısı yatay, satırlara bölünür);
  12 kanala kadar 15 mm, 16 kanala kadar 10 mm aralık ve yüksek kutu (işlev yazısı dik, aşağıdan yukarı okunur).
- **Pin işlevi:** pin kodunun (X0.0) altındaki büyük yazı ("PANO ACİL STOP") yerleşime aittir: kutunun içinde kanalın
  yerine çift tıklayıp yazın (Shift+Enter yeni satır) veya sağ paneldeki **Pin işlevleri** bölümünden girin. Uzun
  yazı kanal genişliğine göre satırlara bölünür; "|" ile elle de bölünür. Boyu: Yazılar → Pin işlev yazısı.
- **Kanal tablosu (Ctrl+Shift+K, Proje menüsü ya da sağ panel → Kanal tablosu…):** bütün PLC, modül ve sürücü
  kanalları Excel gibi tek tabloda: Cihaz · Adres · Tür · **İşlev** · Bağlı saha cihazı · Konum. İşlev sütununa yazıp
  Enter ile aşağı inin. **Excel'den yapıştırma:** sinyal listesini kopyalayın, tabloda başlanacak satırı seçip Ctrl+V:
  - Tek sütun (yalnız işlevler) → seçili kanaldan aşağı doğru sırayla dağılır; boş hücre kanalı atlar (yedek).
  - İki sütun (adres + işlev) → satırlar sıradan bağımsız doğrudan adresine gider (X0.0, I0.1, %Q0.3; Siemens
    Almanca E0.0/A0.0 da olur). Fazla sütunlar (cihaz, not) yok sayılır. "-" yazılan kanal boşaltılır.
  - **Uygula** → bütün değişiklik tek Ctrl+Z ile geri alınır. Değişen satırlar kalın görünür.
  - Süzgeç: cihaz, arama (işlev/adres/bağlı cihaz), "Yalnız boş kanallar" (yedekleri bulmak için).
  - **Excel'e kopyala:** görünen satırlar başlıklı olarak panoya (PLC programcısına liste).
  - **TIA Portal etiketleri (.xlsx):** S7-1200/1500 projesinde PLC etiketleri → etiket tablosu → İçe aktar ile
    alınır ("PLC Tags" sayfası: Name, Path, Data Type, Logical Address, Comment…). Etiket adı işlev yazısından
    üretilir (Türkçe harfler sadeleşir: "Kapı kapalı" → Kapi_kapali; aynı ad ikinci kez _2). Yalnız yazısı olan ve
    I/Q adresli kanallar girer.
  - **Sembol listesi (CSV):** Ad; Adres; Tip; Açıklama; Cihaz; Tür — Delta ISPSoft, VEICHI ve HMI programlarına
    kopyala-yapıştır için (Excel'de açılır).
- **Devreye alma G/Ç test listesi** (Kanal tablosu → Test listesi, ya da Raporlar menüsü): sahada basılıp elle
  doldurulan A4 yatay PDF (ya da tablette işaretlemek için Excel). Her kanal bir satır: ☐ işaret kutusu · Cihaz ·
  Adres · Tür · İşlev · Bağlı saha cihazı · Konum · **Test yöntemi** (giriş: "Sinyali ver → X0.0 LED / izleme = 1";
  çıkış: "Y0.0 zorla → -K1 çalıştı") · Not. Şemada kablosu bağlı ama işlevi yazılmamış kanal "(işlev yazılmamış)"
  diye listelenir, atlanmaz. Sonda yedek kanallar (kablo bağlı olmamalı), "Tümü tamam / Eksik var" ve imza alanı.
- **PLC G/Ç listesi** raporunda (Raporlar menüsü) İşlev sütunu bu yazılardır; EPLAN tipi PLC ve sürücü kutuları da listelenir.
- Genişleme modüllerinde pin adı modül üzerindeki addır (X0…X7); gerçek PLC adresi modülün sırasına göre değişir,
  pin işlevine yazabilirsiniz.
- VC5'in çıkış ortak uçları (COM0–COM2) VC ailesi düzenine göre çizildi; kendi kılavuzunuzdan doğrulayın.
- Eski küçük PLC kutuları (iec.plc.cpu, di8, do8…) listeden kaldırıldı; eski projelerde çalışmaya devam eder.

## İnverterler (EPLAN düzeni)

Cihazlar → **Motor ve Sürücü** altında marka (VEICHI: AC10, AC70, AC300, AC310; Delta: VFD-EL, ME300, MS300, C2000, CP2000). Dik kara kutu: üstte şebeke
(L1 L2 L3 PE), altta motor (U V W PE), sağ kenarda kumanda uçları 5 mm aralıkla (röle TA/TB/TC veya RA/RB/RC,
çıkışlar, +24V/COM, girişler X/MI), üst ve alt kenarın sağında haberleşme, güvenlik (STO) ve analog uçları. Sol
kenarda uç yoktur: yan yana konan sürücüler birbirine kendiliğinden bağlanmaz. Kumanda ucunun işlevi ("İLERİ ÇALIŞ",
"ARIZA") pin işlevi olarak ucun solunda yazılır (çift tık veya sağ panel). AC310 klemens adları VEICHI AC300/AC70
düzenine göre çizildi, kendi kılavuzunuzdan doğrulayın.

## Kendi PLC'nizi / cihazınızı çizmek (EPLAN tarzı)

Kütüphanede olmayan bir PLC'yi (ör. **Delta AS228T**) sayfada çizip kütüphaneye ekleyebilirsiniz:

1. **Ekle → Cihaz tasarımı → Cihaz kutusu** (veya araç çubuğundaki kesikli kutu): iki köşeye tıklayın.
2. **Giriş pini** aracını seçin, kutunun üst kenarının 5 mm üstüne tıklayın. Bağlantı adı penceresi açılır:
   `X0.0` yazın, Enter. Sonraki tıklamalarda pin adları **kendiliğinden artar**: X0.1, X0.2 … X0.15, X1.0
   (Delta AS: 16 bit). `I0.0` yazarsanız I0.7'den sonra I1.0 (Siemens), `X0` yazarsanız X1, X2, X3 gelir.
   Sıralama biçimi pencerede seçilebilir (ondalık, sekizli X0…X7, X10, bayt.bit, word.bit).
3. **Çıkış pini** (kutunun altına, kablo aşağı çıkar), **Güç + / Güç −** (L+, M), PE ve haberleşme pinleri aynı
   şekilde. R ile yön değişir. Pin aracını yeniden seçince ad penceresi tekrar açılır.
4. İsterseniz kutunun içine metin yazın (ör. "AS228T").
5. Kutuyu ve pinleri **alan seçimiyle** seçin → **Seçimden cihaz oluştur**: ad (Delta AS228T), kategori
   (PLC ve Otomasyon/Delta), üretici, model, tanım harfi (A).
6. Cihaz sol listedeki **Cihazlar** sekmesinde seçtiğiniz kategoride görünür; çift tık veya sürükle-bırakla
   istediğiniz sayfaya konur. Çizim de (işaretliyse) yeni cihazla değiştirilir, bağlı kablolar yerinde kalır.

Kayıt yeri: kütüphane klasöründe her cihaz kendi dosyasında, `Devices\userdev.delta-as228t.json` ve
`Symbols\user.delta-as228t.json` (bkz. [Kütüphane klasörü](07-cihazlar.md#kütüphane-klasörü-bulut-birden-fazla-bilgisayar)). Proje kaydedilirken kullanılan kullanıcı cihazları **projeye de gömülür**; proje başka bilgisayarda açılınca çizilir.

**Birden fazla sayfaya yayılan PLC:** girişleri ve çıkışları ayrı kutular olarak çizin. Birini "ana parça",
diğerini "ek parça" olarak oluşturun; yerleştirdikten sonra ek parçaya ana parçanın etiketini verin (-A1).
Ana parçanın etiketinin altında diğer parçaların, ek parçanın altında ana parçanın `/sayfa.kolon` konumu yazılır.

### Sürücü ve diğer cihazlar (genel cihaz tasarımı)

Siemens V20 gibi bir sürücüyü, güç kaynağını veya ölçü cihazını da aynı yolla çizip kütüphaneye kaydedebilirsiniz:

1. **Ekle → Cihaz tasarımı → Cihaz kutusu (düz çizgi)** (veya kesikli) ile kutuyu çizin.
2. Pin hazırları: **Güç girişi** (L1 → L2 → L3 → N → PE), **Motor çıkışı** (U → V → W → PE), **Dijital giriş/çıkış**
   (DI1, DO1…), **Analog** (AI1, AO1…), **Röle kontağı** (NO → COM → NC), **Haberleşme** (A+ → B−), 24V / 0V.
   Ad sırayla kendiliğinden ilerler.
3. Kutunun içine **resim** (ürün fotoğrafı, Ekle → Resim) ve **metin** (parametre notları) koyabilirsiniz; ikisi de
   cihaza girer.
4. Hepsini seçip **Seçimden cihaz oluştur**: **Cihaz türü** (PLC, Sürücü, Güç kaynağı, Ölçü/kontrol, Röle, Genel)
   kategoriyi ve tanım harfini önerir (sürücü -T, PLC -A, güç kaynağı -G).

**Pin yazıları:** her pinin bağlantı adı (X0) ve açıklaması (ANA PANO ACİL STOP) görünür. İkisini de fareyle tutup
taşıyabilir, boylarını ve **yönlerini** (yatay, dikey ↓, ters, dikey ↑) sağ panelden (*Pin yazıları*) değiştirebilirsiniz;
fare yazının üstündeyken **Ctrl+R** 90° döndürür. Son yaptığınız ayar aynı yöndeki sonraki
pinlere de uygulanır. Cihaz oluşturulunca yazılar aynı yerde ve boyda kalır.
