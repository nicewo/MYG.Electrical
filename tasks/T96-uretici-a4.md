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
