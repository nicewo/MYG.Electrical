---
model: sonnet
max_turns: 25
---
# Makine tarifinden üretilen proje A4 olsun (4/5)

Amaç: yapay zekâ JSON'undan üretilen projede varsayılan kağıt A4 olsun ve her sayfa sığsın.

## Dosyalar (src/MYG.Electrical.Core/Generation)
- MachineSpec.cs: `Kagit` (117-118), varsayılan "A4"
- MachineSpecPrompt.cs: `"kagit"` geçen satırlar 22, 122, 167
- ProjectGenerator.cs: `Run()` başı (105-114) ve sonu (155-175)
- tests/MYG.Electrical.Serialization.Tests/MachineGeneratorTests.cs, tests/MYG.Electrical.Core.Tests/DcMotorGeneratorTests.cs: yalnız ilgili testler

## Yapılacak
- Üreticinin koordinatları A3'e göre sabit (InX 30, OutX 385). Bunları yeniden yazma: proje A3 kurulur, sayfalar bitince A4 istenmişse `EditorSession.SetProjectPaper(PageFormat.A4)` çağrılır (Editing/EditorSession.Paper.cs), ardından `ArrangeLabels(allPages: true)` çalışır.
- "A4 seçildi: ... sığmayabilir" uyarısını kaldır. Yerine yalnız oranı 0,70'in altına düşen veya sığmayan sayfa için adını ve oranını yazan uyarı ver.
- Üretilen projede geri alma geçmişi önceki davranışla aynı kalsın.
- İstem metninde varsayılan A4, A3 seçenek olarak anlatılsın. JSON'da "A3" yazan eski tarifler A3 üretmeye devam eder.

## Kabul
- Test: örnek tarif `kagit` olmadan A4 üretir, tüm sayfaların içeriği çizim alanında; "A3" ile üretilenle aynı kablo bağlantıları ve numaraları çıkar.

## Verify
`dotnet build MYG.Electrical.slnx -v q -nologo` ve `dotnet test --solution MYG.Electrical.slnx --no-build`


## Result (2026-12-31 09:20, sonnet)
Local build: dotnet ok

Tarifte `kagit` yoksa üretilen proje artık A4. "A3" yazan tarifler yine A3 üretiyor. Build temiz, 513 testin hepsi geçti.
- **PLC sayfalarında uyarı:** Örnek tarifte dört PLC sayfası (CPU 1/2 ve 2/2, Modül 1 1/2 ve 2/2) 0,69 oranına küçülüyor. Eşik 0,70 olduğu için her biri uyarı veriyor. İstersen eşik 0,68'e indirilebilir ya da PLC sayfa yerleşimi ayrı bir görevde daraltılabilir. PDF'te okunabilirliğini gözle kontrol etmedim.
- **Kapak:** A3 kapağı küçültmek 0,68 oranıyla gereksiz uyarı verecekti. Bunun yerine hazır A4 kapak şablonunu kullandım; diğer sayfalar görevdeki gibi A3 kurulup A4'e yerleştiriliyor.
- **Örnek tarif:** `samples/MakineTarifiOrnek.json` "A4" yapıldı, çünkü bir test istem metnindeki örneğin bu dosyayla aynı olmasını şart koşuyor. `GarajKapisiOrnek.json` "A3" olarak kaldı.
- **Testler:** Mevcut örnek testi artık A4 küçültme uyarılarına izin veriyor; sığmayan sayfa olursa yine başarısız olur.
STATUS: SUCCESS
Files changed: src/MYG.Electrical.Core/Generation/ProjectGenerator.cs, src/MYG.Electrical.Core/Generation/MachineSpec.cs, src/MYG.Electrical.Core/Generation/MachineSpecPrompt.cs, samples/MakineTarifiOrnek.json, tests/MYG.Electrical.Serialization.Tests/MachineGeneratorTests.cs
Build/Test: `dotnet build MYG.Electrical.slnx -v q -nologo` 0 uyarı, 0 hata; `dotnet test --solution MYG.Electrical.slnx --no-build` 513/513 geçti
Remaining: Örnek tarifte 4 PLC sayfası 0,69 oranı için uyarı veriyor; PDF görsel kontrolü yapılmadı
