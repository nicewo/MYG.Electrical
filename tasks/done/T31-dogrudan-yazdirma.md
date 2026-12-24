# Doğrudan yazdırma
model: sonnet
max_turns: 40

Şimdi yazdırmak için PDF almak gerekiyor.
- `Dosya > Yazdır…` (Ctrl+P): WPF `PrintDialog`; tüm sayfalar / geçerli sayfa / aralık. Her sayfa `src/MYG.Electrical.Drawing/WpfSceneSink.cs` ile vektörel çizilir (ekran görüntüsü değil). Grid, seçim ve ekran yardımcıları basılmaz; siyah-beyaz ayarı PDF çıktısıyla aynı davranır (PDF dışa aktarmanın sahneyi nasıl kurduğuna bak ve aynı yolu kullan).
- Kağıt yönü sayfaya göre; varsayılan gerçek ölçü (1:1). Yazdırılabilir alana sığmıyorsa orantılı küçültülür ve kullanıcıya oran söylenir (ör. "A3 sayfa A4'e %70 basılacak").
- Kısayol çakışmasını `ShortcutCatalog.cs`'den kontrol et, kısayol belgesini güncelle.
- Ölçek/yerleşim hesabı arayüzden ayrı ve testli. `docs/Roadmap.md`: "Doğrudan yazdırma" ve zaten yapılmış olan `.myge` dosya ilişkilendirmesi işaretlensin.
- Gerçek yazıcı denenmediği için sonuca 'donanımda doğrulanmadı' yaz.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi yalnız görev açıkça isterse.
- Kayıtlı ayar ve dosya biçimleri geriye uyumlu kalır (yeni alanlar isteğe bağlı).
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Kullanıcıya görünen yeni özellik README'ye 1-2 satırla eklenir. Uydurma teknik veri (register, sipariş no, arıza kodu) yazılmaz.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-24 21:59, sonnet)
Local build: dotnet ok

`Dosya > Yazdır…` (Ctrl+P) eklendi. Derleme ve 499 testin hepsi geçti. Gerçek yazıcıyla denenmedi, bu yüzden yazdırma tarafı **donanımda doğrulanmadı**.
- **Kısayol çakışması:** Ctrl+P zaten "Tüm projeyi PDF'e aktar" idi. Ctrl+P'yi Yazdır'a verdim, PDF dışa aktarmayı Ctrl+Shift+P'ye taşıdım. Menü, araç çubuğu ipucu, `ShortcutCatalog.cs`, `docs/KlavyeKisayollari.md` ve `docs/KullanimKilavuzu.md` buna göre güncellendi.
- **Yazdırma:** WPF `PrintDialog` ile tüm sayfalar, geçerli sayfa veya aralık seçilebiliyor. Her sayfa `WpfSceneSink` ile vektörel çiziliyor. Çizim PDF'in kullandığı sahne yolunu izliyor; grid, seçim ve ekran yardımcıları basılmıyor. Siyah-beyaz ayarı PDF'inkiyle aynı (`PdfMonochrome`).
- **Kapsam farkı:** PDF'teki "rapor sayfaları ekle" seçeneği yazdırmada yok, yalnızca projenin kendi sayfaları basılıyor.
- **Ölçek:** Varsayılan 1:1. Sayfa yazdırılabilir alana sığmazsa orantılı küçülür, hiç büyütülmez. Kağıt yönü sayfaya göre seçilir. Küçültme olunca bilgi kutusu çıkıyor, ör. "A3 sayfa A4'e %71 basılacak". Görev metnindeki örnek %70'ti. A3'ü A4'ün yazdırılabilir alanına sığdırınca oran %70,7 çıktığı için %71 yazıyor.
- **Hesap ve test:** Ölçek ve yerleşim hesabı arayüzden ayrı, `Core/Printing/PrintLayout.cs` içinde. Sayfa aralığı ayrıştırma da orada. `PrintLayoutTests.cs` ile test edildi.
- **Dokümanlar:** README'ye bir satır eklendi. `docs/Roadmap.md`'de "Doğrudan yazdırma" ve `.myge` dosya ilişkilendirmesi işaretlendi. Roadmap'te bu iki madde tek satırda duruyordu. Yazdırma işaretlenince MSIX kurulum paketi de "yapıldı" görünmesin diye onu ayrı satır olarak açık bıraktım.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Printing/PrintLayout.cs (yeni), src/MYG.Electrical.App/Services/DirectPrinter.cs (yeni), tests/MYG.Electrical.Core.Tests/PrintLayoutTests.cs (yeni), src/MYG.Electrical.App/ViewModels/MainViewModel.cs, src/MYG.Electrical.App/Views/MainWindow.xaml, src/MYG.Electrical.App/ShortcutCatalog.cs, docs/KlavyeKisayollari.md, docs/KullanimKilavuzu.md, docs/Roadmap.md, README.md
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` → başarılı, 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` → 499/499 başarılı
Remaining: Gerçek yazıcıda yazdırma, yazıcının yazdırılabilir alanı ve kağıt yönü donanımda doğrulanmadı. Yazdırılabilir alan kağıtta ortalı varsayılıyor (yazıcının kenar kayması hesaba katılmıyor).
