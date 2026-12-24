---
model: sonnet
max_turns: 25
---
# Lisans ve üçüncü taraf bildirimleri

Amaç: repoda ve kurulan uygulamada lisans durumu açık ve tutarlı olsun.
- Lisans: **GPL-3.0-or-later**. Metin hazır: `tasks/ref/GPL-3.0.txt`. OKUMA ve yeniden yazma; şu komutla köke taşı: `node -e "require('fs').renameSync('tasks/ref/GPL-3.0.txt','LICENSE')"` (node yoksa `python -c "import os;os.replace('tasks/ref/GPL-3.0.txt','LICENSE')"`).
- README "Lisans" bölümü: GPL-3.0-or-later, telif satırı, `LICENSE` ve `THIRD-PARTY-NOTICES.md` bağlantısı. Lisans seçilmediğini söyleyen eski metin varsa kaldır.
- AvalonDock Ms-PL lisanslıdır ve GPL ile doğrudan uyumlu değildir. Köke `LICENSE-EXCEPTION.md` ekle: GPLv3 madde 7 kapsamında, programı Dirkster.AvalonDock (Ms-PL) ile bağlayıp birlikte dağıtmaya izin veren kısa bir ek izin (İngilizce + Türkçe özet). README Lisans bölümünden bağla. `LICENSE` metnine dokunma.
- `THIRD-PARTY-NOTICES.md`: kurulumla dağıtılan paketlerin adı, sürümü, lisansı, bağlantısı. Dosya varsa yalnız eksikleri tamamla. Sürümleri `Directory.Packages.props` / `.csproj` dosyalarından al; test paketleri yazılmaz.
- Bilinen lisanslar (bunları kullan, araştırma yapma): .NET Runtime / WPF / System.* / Microsoft.Data.Sqlite / DocumentFormat.OpenXml / CommunityToolkit.Mvvm / Velopack / QRCoder / PDFsharp-MigraDoc / ClosedXML = MIT; HidSharp / PdfPig / ZXing.Net / Serilog / SQLitePCLRaw = Apache-2.0; SQLite = public domain; Dirkster.AvalonDock = Ms-PL. Listede olmayan bir paketin lisansını UYDURMA: tabloya "doğrulanmadı" yaz ve Remaining'de bildir.
- Lisans dosyası ve `THIRD-PARTY-NOTICES.md` ana uygulama projesinin publish çıktısına kopyalansın (`<None Include=... CopyToPublishDirectory="PreserveNewest" Link=... />`).
- Uygulamada Hakkında penceresi veya sürüm yazan bir ayar alanı varsa oraya tek satır lisans bilgisi ekle; yoksa yeni ekran yapma.

## Ortak kurallar
- Arayüz metinleri Türkçe; mevcut stil kullanılır. Yeni NuGet paketi eklenmez.
- Telif satırı: `© 2026 Muhammed Yusuf Gültekin (MYG TECH)`. Üçüncü taraf telif/lisans bildirimleri silinmez, değiştirilmez.
- Hiçbir belgede veya commit metninde Claude/Anthropic adı geçmez.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo`


## Result (2026-12-24 22:54, sonnet)
Local build: dotnet ok

Lisans dosyaları, README bölümü, Hakkında penceresi satırı ve publish kopyalama tamam; build 0 uyarı, 0 hata. Test çalıştırmadım. İlk build'de csproj'daki bir yazım hatası (`"Link` arasında eksik boşluk) yüzünden hata aldım, düzelttim.
- **LICENSE:** `tasks/ref/GPL-3.0.txt` köke `LICENSE` olarak taşındı, içeriğine dokunulmadı.
- **LICENSE-EXCEPTION.md:** GPLv3 madde 7 kapsamında Dirkster.AvalonDock (Ms-PL) ile bağlama ve birlikte dağıtma izni. İngilizce metin ve Türkçe özet var.
- **README "Lisans":** "lisans seçilmedi" metni kaldırıldı. Yerine GPL-3.0-or-later, `LICENSE` ve `LICENSE-EXCEPTION.md` bağlantıları ile telif satırı geldi. `THIRD-PARTY-NOTICES.md` bağlantısı korundu.
- **THIRD-PARTY-NOTICES.md:** Dosya zaten vardı ve sürümler `Directory.Packages.props` ile uyumluydu. Yalnızca "uygulamanın lisansı belirlenmedi" cümlesini GPL ve istisna dosyasına yapılan atıfla değiştirdim.
- **Publish:** `LICENSE`, `LICENSE-EXCEPTION.md` ve `THIRD-PARTY-NOTICES.md`, ana uygulama projesinde `<None Include ... CopyToPublishDirectory="PreserveNewest">` ile publish çıktısına kopyalanıyor.
- **Hakkında penceresi:** `LICENSE NOTICE` metni (`BrandInfo.LicenseNotice`) güncellendi. Artık telif satırı ve GPL-3.0-or-later bilgisi yazıyor. Yeni ekran eklemedim.
STATUS: SUCCESS
Files changed: LICENSE (taşındı), LICENSE-EXCEPTION.md (yeni), README.md, THIRD-PARTY-NOTICES.md, src/MYG.Electrical.App/MYG.Electrical.App.csproj, src/MYG.Electrical.App/BrandInfo.cs
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` → başarılı, 0 uyarı, 0 hata. Test çalıştırılmadı.
Remaining: Hakkında penceresindeki bileşen listesi (`BrandInfo.ThirdPartyComponents`) AvalonDock, DocumentFormat.OpenXml ve System.IO.Packaging'i içermiyor, ama `THIRD-PARTY-NOTICES.md` içeriyor. Görev kapsamı dışında olduğu için dokunmadım. Publish'e kopyalamanın çıktıda göründüğünü `dotnet publish` ile doğrulamadım.
