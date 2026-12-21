# Görev: Proje üreticisine DC motor (röleyle çift yön), çoklu güç kaynağı ve saha tarafı

Repo: D:\Github\MYG.Electrical (WPF / .NET 10). İlgili kod: `src/MYG.Electrical.Core/Generation/`
(`MachineSpec.cs`, `MachineSpecPrompt.cs`, `ProjectGenerator.cs`), örnek: `samples/MakineTarifiOrnek.json`,
format: `docs/ProjectFormat.md`, semboller: `src/MYG.Electrical.Symbols/Library/*.json`.
Kurallar: mevcut EPLAN düzeni, siyah-beyaz çıktı, PLC giriş kablosu BEYAZ / çıkış YEŞİL, sayfa başına tek PLC kartı,
mevcut testler geçmeli. Commit'lerde Claude/Anthropic imzası OLMAYACAK.

## Amaç
"Makine tarifi" JSON'undan (myg-makine/1) şu projeyi otomatik çizebilmek:
`D:\Github\CengizKapi\docs\CengizGaraj-MakineTarifi.json` (garaj kapısı, ESP32 kart). Şu an üretici sadece
3 faz AC motor (inverter/direkt) biliyor; DC motor, birden fazla güç kaynağı ve saha klemensleri çizmiyor.

## Gerçek sistem (garaj kapısı)
- Besleme 1x230VAC → ana sigorta → 2 güç kaynağı: **PSU1 24VDC** ve **PSU2 12VDC**.
- **ESP32 kartı 24VDC** ile beslenir (kart üstünde step-down). Kartın giriş/çıkışları PC817 optoyla 24V'a göre çalışır.
- **Kapı motorları 36VDC**: 24V ve 12V kaynakları **seri bağlı** (PSU1 + ucu → PSU2 − ucu; 36V = PSU2 + / PSU1 −).
  (Bu varsayım; kullanıcı farklı derse düzelt.)
- 2 kapı, her birinde **çanak anten lineer aktüatör DC motoru**. Her kapı için **2 adet 2 kontaklı (2 C/O) röle**:
  AÇ rölesi ve KAPAT rölesi. Röleler motorun +/− uçlarını yer değiştirerek yön verir
  (H-köprü röle bağlantısı: her iki röle bırakıkken motorun iki ucu da 0V'a (−) bağlı → motor frenli/duruk;
  AÇ çekince M1=+36V, M2=0V; KAPAT çekince M1=0V, M2=+36V). Çizimde iki rölenin aynı anda çekmesini engelleyen
  **NC kilitleme** (AÇ rölesi bobin hattında KAPAT'ın NC kontağı ve tersi) olsun.
- Her kapıda 2 **limit switch (NO)**: açık limit, kapalı limit → ESP girişine (PC817, LOW aktif).
  İlave donanım güvenliği: limit switch'ler ayrıca birer **güvenlik rölesi** çeker; o rölenin NC kontağı aynı yöndeki
  motor rölesinin bobin hattını keser (limit görülünce o yöne gidemez, ters yöne gidebilir).
- Pano üstünde kapı başına 1 **buton** (NO, 24V) → ESP girişi.
- 2 **lamba rölesi** (garaj aydınlatması 230VAC'yi anahtarlar), 1 **durum LED'i**.
- ESP32 pinleri: girişler GPIO13 K1 açık limit, GPIO12 K1 kapalı limit, GPIO14 K2 açık limit, GPIO27 K2 kapalı limit,
  GPIO26 K1 buton, GPIO25 K2 buton, GPIO33 yedek, GPIO32 yedek; çıkışlar GPIO16 K1 AÇ, GPIO17 K1 KAPAT,
  GPIO5 K2 AÇ, GPIO18 K2 KAPAT, GPIO19 Lamba1, GPIO21 Lamba2, GPIO22 yedek, GPIO23 LED.

## Yapılacaklar
1. **Şema genişletmesi (MachineSpec + MachineSpecPrompt + örnek + doküman):**
   - `besleme.gucKaynaklari`: [ { "ad", "gerilim": "24VDC", "akim", "marka", "model", "siparisNo", "seriBaglanti": "PSU1" } ]
     (eski tek `gucKaynagiAkim` geriye uyumlu kalsın). Seri bağlı kaynaklar tek potansiyel olarak çizilsin (+36V).
   - `motorlar[].yolVerme: "dcRole"` + `"gerilim": "36VDC"`, `"besleme": "<güç kaynağı adı veya +36V potansiyeli>"`,
     `"limitler": true` (açık/kapalı limit girişlerini kendisi ekler), `"limitGuvenlikRolesi": true`,
     `"kilitleme": true`. Çift yönlü DC'de otomatik: AÇ ve KAPAT çıkışları (röle bobini), iki limit girişi,
     güvenlik röleleri, NC kilitleme, motor klemensleri (saha).
   - `plc.tip: "kart"` gibi bir seçenek: PLC yerine özel kontrol kartı (ESP32). Adres yerine pin adı yazılabilsin:
     `girisler[].pin`, `cikislar[].pin` (örn. "GPIO13"); verilirse adres sırası yerine bu pin adı kutuda görünsün.
   - `cikislar[].tip: "lambaRolesi"` → 230VAC aydınlatma devresi (sigorta + röle kontağı + armatür, saha klemensi).
2. **ProjectGenerator sayfaları** (EPLAN düzeni, mevcut stil):
   - Giriş güç: 1x230VAC (L, N, PE) — 3 faz değilse 3 faz çizme; ana sigorta 1P+N, PSU1 24V, PSU2 12V, seri 36V potansiyeli.
   - **DC motorlar sayfası**: kapı başına motor sigortası (36V hattı), AÇ/KAPAT 2C/O röle kontakları (H-köprü),
     motor klemensi (`-X2`) ve **saha** motoru `iec.motor.dc`.
   - **Röle bobinleri / kilitleme sayfası**: kart çıkışı → (güvenlik rölesi NC) → (karşı rölenin NC) → bobin → 0V.
   - **Saha sayfası**: saha klemens bloğu (`-X2`, `-X3`), limit switch'ler (`iec.limitswitch`), butonlar,
     lambalar/armatür; kablo numaraları sinyal adıyla.
   - **Kontrol kartı sayfası**: ESP32 kartı kara kutu, pinler pin adı + görev yazısıyla (mevcut PLC sayfası mantığı).
   - Aydınlatma sayfası: 230VAC sigorta, lamba röle kontakları, armatürler.
3. Semboller: mevcut `iec.motor.dc`, `iec.relay.co`, `iec.contact.no/nc`, `iec.coil`, `iec.limitswitch`,
   `iec.psu.24vdc`, `iec.mcb.1pn`, `iec.terminal`, `iec.light` kullan; 12V kaynak için PSU sembolünün metnini değiştir
   (yeni sembol gerekirse `user.` değil yerleşik kütüphaneye `tools/symbolgen` ile ekle).
4. `D:\Github\CengizKapi\docs\CengizGaraj-MakineTarifi.json` dosyasını yeni şemaya göre güncelle (yukarıdaki sistem).
5. Test: `tests/MYG.Electrical.Core.Tests` altına bu JSON'dan üretimin hatasız olduğunu, beklenen sayfa/cihaz/sinyal
   sayılarını ve DC motor rölelerinde kilitleme kontağının bulunduğunu doğrulayan testler. Mevcut testler geçsin.
6. Bitince programda **Yardım → Yapay zekâ ile proje oluştur → Dosyadan aç** ile garaj JSON'unu yükleyip
   sayfaların ekran görüntüsünü al (tools/screenshots.ps1 varsa kullan), sorunları düzelt.
