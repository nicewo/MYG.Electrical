---
model: sonnet
max_turns: 20
---
# Silinen kablo rengi geri gelmesin

Amaç: "Damar rengi" silinince otomatik BEYAZ/YEŞİL geri yazılmasın; kullanıcı otomatiğe de dönebilsin.

Neden: `WireColor` boş rengi "proje kuralı" sayıyor, PLC girişine giden kabloya `PlcInputWireColor` (BEYAZ), çıkışa `PlcOutputWireColor` (YEŞİL) yazıyor.

## Dosyalar
- src/MYG.Electrical.Core/Devices/WireData.cs: yeni `ColorHidden` (bool, varsayılan false)
- src/MYG.Electrical.Core/Network/ProjectNetwork.cs: `WireColor` (218)
- src/MYG.Electrical.App/ViewModels/PropertiesViewModel.cs: "Damar rengi" (534)
- docs/KullanimKilavuzu.md: grep "damar rengi", 2 satır
- tests/MYG.Electrical.Core.Tests/WireLabelTests.cs: ekle

## Yapılacak
- `ColorHidden` true ise `WireColor` boş döner. Elle renk yazılırsa false olur ve o renk kullanılır. WireData'yı kopyalayan veya boş mu diye bakan yerler alanı taşısın (grep "CableType").
- "Damar rengi" alanı silinince `ColorHidden = true`.
- Altına "Renk yazısı" seçimi: "Otomatik" ve "Yazma". Otomatik, elle rengi siler ve proje kuralına döner. Otomatik renk varsa salt okunur satırda göster: "Otomatik renk: BEYAZ (PLC girişi)".
- Tek Ctrl+Z geri alır. Hiç dokunulmamış kablolarda bugünkü davranış aynı.
- Şema, kablo etiketi ve rapor rengi `WireColor` üzerinden aldığı için aynı sonucu verir; ProjectReports.cs:221 `data.Color` boşken damar adına düşüyor, gizliyken boş kalsın.
- Yeni alan: `ProjectDocument.CurrentFormatVersion` +1, `ProjectSerializer.Migrate` adımı.

## Kabul
- Test: PLC giriş kablosunda otomatik BEYAZ; gizlenince boş; elle MOR yazınca MOR; kaydet/aç sonrası gizli kalıyor.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`
