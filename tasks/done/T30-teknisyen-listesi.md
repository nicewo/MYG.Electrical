# Telefonda işaretlenen kablolama listesi
model: sonnet
max_turns: 40

Pano teknisyeni kablolama listesini telefonda açıp çektiği kabloyu işaretleyebilsin.
- `src/MYG.Electrical.Core/Cabinet/WiringList.cs` → `Table(doc, network)` aynı veriyi veriyor. `src/MYG.Electrical.Core/Reports/WiringChecklistHtml.cs`: bu tablodan tek dosyalık, internetsiz çalışan HTML üretir.
- Sayfa: üstte proje adı, revizyon, ilerleme çubuğu ("34 / 120 kablo"); büyük dokunma alanlı satırlar (kablo no, nereden → nereye, kesit, renk, boy, yüksük); dokununca yapıldı, tekrar dokununca geri. Arama, "yalnız kalanlar", cihaza göre gruplama. Koyu/açık tema telefona uyar.
- İşaretler `localStorage`'da proje kimliği + revizyonla saklanır; erişim try/catch içinde, çalışmazsa sayfa yine kullanılır ve uyarır. "Sorun var" işareti + kısa not; "Özeti kopyala" kalan ve sorunlu kabloları metin olarak verir.
- Bütün metinler HTML için kaçırılır (cihaz adında `<` olabilir).
- Menü: `Views/MainWindow.xaml` içinde "Kablolama listesi — teknisyen için (CSV)…" öğesinin yanına "Kablolama listesi — telefon için (HTML)…". Kullanım kılavuzuna kısa bölüm.
- Testler: satır sayısı, kaçırma, boş liste, İngilizce çıktı ayarında başlıklar.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi yalnız görev açıkça isterse.
- Kayıtlı ayar ve dosya biçimleri geriye uyumlu kalır (yeni alanlar isteğe bağlı).
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Kullanıcıya görünen yeni özellik README'ye 1-2 satırla eklenir. Uydurma teknik veri (register, sipariş no, arıza kodu) yazılmaz.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-24 21:56, sonnet)
Local build: dotnet ok

Telefon için kablolama listesi HTML'i hazır. Build 0 uyarı ve 0 hata verdi, 486 testin hepsi geçti. Sayfayı gerçek bir telefonda ya da tarayıcıda açıp denemedim; dokunma, `localStorage` ve panoya kopyalama davranışı doğrulanmadı.
Menüde "Kablolama listesi — telefon için (HTML)…" öğesi CSV öğesinin yanında. Kullanım kılavuzuna (5l bölümü) ve README'ye kısa notlar eklendi.
- **Proje kimliği:** `ProjectInfo` içinde ayrı bir kimlik alanı yok. Saklama anahtarı proje no (boşsa proje adı) ve revizyondan kuruluyor. Proje no ve revizyon aynı kalan iki farklı proje aynı işaretleri paylaşır.
- **Kablo anahtarı:** Her kablonun anahtarı kablo no, uçlar ve sıra numarasından oluşuyor. Şemada kablo eklenir ya da çıkarılırsa aynı revizyondaki eski işaretler kayabilir. Revizyonu artırmak listeyi temiz başlatır.
- **Çıktı dili:** Sayfanın kendi metinleri (arama kutusu, "Yalnız kalanlar" vb.) de proje çıktı diline göre Türkçe ya da İngilizce geliyor.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Reports/WiringChecklistHtml.cs (yeni), src/MYG.Electrical.App/ViewModels/MainViewModel.cs, src/MYG.Electrical.App/Views/MainWindow.xaml, tests/MYG.Electrical.Serialization.Tests/WiringChecklistHtmlTests.cs (yeni), docs/KullanimKilavuzu.md, README.md
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` başarılı (0 uyarı, 0 hata); `dotnet test --solution MYG.Electrical.slnx --no-build` 486/486 başarılı
Remaining: Sayfanın telefon tarayıcısında dokunma, localStorage ve panoya kopyalama davranışı donanimda dogrulanmadi.
