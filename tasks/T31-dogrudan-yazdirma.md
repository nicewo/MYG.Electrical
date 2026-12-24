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
