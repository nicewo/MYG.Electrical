---
model: sonnet
max_turns: 25
---
# Kağıt türü seçimi arayüzde (5/5)

Amaç: kullanıcı kağıt türünü proje genelinde tek yerden seçsin, tüm sayfalar ona göre yerleşsin.

## Dosyalar
- src/MYG.Electrical.App/Views/MainWindow.xaml: `_Proje` menüsü (satır 331)
- src/MYG.Electrical.App/ViewModels/MainViewModel.cs: komut
- src/MYG.Electrical.App/ViewModels/PropertiesViewModel.cs: `BuildProjectRows` (660), `BuildPageRows` (596)
- docs/KullanimKilavuzu.md: yalnız ilgili bölüm (grep "kağıt"), README.md 1 satır

## Yapılacak
- Proje menüsünün en üstüne "Kağıt türü" alt menüsü: A4, A3, A2, A1; geçerli olan işaretli.
- Özellikler panelinde proje satırlarının en başına "Kağıt" bölümü: "Kağıt türü (tüm proje)" seçimi.
- İkisi de `Session.SetProjectPaper(format)` çağırır (Core/Editing/EditorSession.Paper.cs). Onay sorma, tek Ctrl+Z geri alır.
- Durum çubuğu özeti: "Kağıt A4: 12 sayfa yerleştirildi, 3 sayfa küçültüldü (en az %78)". Sığmayan sayfa varsa adlarıyla bilgi penceresi göster.
- İşlemden sonra görünüm sayfaya sığdırılır, menü ve panel güncellenir (geri al/yinele sonrası da).
- Sayfadaki "Format" satırı kalsın, adı "Format (yalnız bu sayfa)" olsun.

## Kabul
- Yeni proje açılınca menüde ve panelde A4 seçili.
- Menüden ve panelden değişim aynı sonucu verir; mevcut koyu tema stilleri kullanılır.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 09:21, sonnet)
Local build: dotnet ok

Proje genelinde kağıt türü seçimi artık hem **Proje → Kağıt türü** menüsünde hem de Özellikler panelindeki **Kağıt** bölümünde. İkisi aynı yolu kullanıyor: durum çubuğuna özet yazılıyor, sığmayan sayfalar bilgi penceresinde listeleniyor ve görünüm sayfaya sığdırılıyor. Sayfadaki satırın adı "Format (yalnız bu sayfa)" oldu. Arayüzü çalıştırıp görsel olarak denemedim; App katmanı için otomatik test de yok.
STATUS: SUCCESS
Files changed:
- `src/MYG.Electrical.App/ViewModels/MainViewModel.Paper.cs` (yeni)
- `src/MYG.Electrical.App/ViewModels/MainViewModel.cs`
- `src/MYG.Electrical.App/ViewModels/PropertiesViewModel.cs`
- `src/MYG.Electrical.App/Views/MainWindow.xaml`
- `docs/KullanimKilavuzu.md`
- `README.md`
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 513/513 başarılı
Remaining: Arayüz elle doğrulanmadı (menüdeki işaret, panel, bilgi penceresi, geri al/yinele sonrası sığdırma).
