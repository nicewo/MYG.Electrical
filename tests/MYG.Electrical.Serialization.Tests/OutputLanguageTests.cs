using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>İngilizce çıktı: antet, rapor başlık/sütunları, hücre sözcükleri; kullanıcı metni değişmez.</summary>
public class OutputLanguageTests
{
    [Fact]
    public void Reports_and_pages_are_translated_but_user_text_is_not()
    {
        var p = new DuzHatSirlama();
        p.Doc.Settings.OutputLanguage = OutputLanguage.English;

        var io = OutputText.Translate(ProjectReports.PlcIoList(p.Doc, p.Session.Network, p.Catalog), p.Doc);
        Assert.Equal("PLC I/O list", io.Title);
        Assert.Equal(["PLC", "Address / terminal", "Type", "Function", "Field device", "Potential", "Position"], io.Headers);
        Assert.Contains(io.Rows, r => r[2] == "Input");
        Assert.DoesNotContain(io.Rows, r => r[2] == "Giriş");

        var built = ReportPages.Build(p.Doc, p.Session.Network, p.Catalog);
        Assert.Equal("Table of contents", built[0].Page.Name);
        Assert.Contains(built, x => x.Page.Name.StartsWith("Terminal diagram", StringComparison.Ordinal));
        Assert.Contains(built[0].Slice.Table.Rows, r => r[2] == "Schematic");
        Assert.Contains(built[0].Slice.Table.Rows, r => r[1] == p.Doc.Pages[1].Name); // sayfa adı çevrilmez

        Assert.Equal("Cable 4G2,5", OutputText.Cell(OutputLanguage.English, "Kablo 4G2,5"));
        Assert.Equal("Apply signal → X0.0 LED / watch = 1", OutputText.Cell(OutputLanguage.English, "Sinyali ver → X0.0 LED / izleme = 1"));
        Assert.Equal("Y0.0 force → -K1:A1 runs", OutputText.Cell(OutputLanguage.English, "Y0.0 zorla → -K1:A1 çalıştı"));
        Assert.Equal("Acil stop", OutputText.Cell(OutputLanguage.English, "Acil stop"));
        Assert.Equal("Giriş", OutputText.Cell(OutputLanguage.Turkish, "Giriş"));

        // Ayar kaydedilir; PDF İngilizce rapor sayfalarıyla üretilir
        var loaded = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(p.Doc));
        Assert.Equal(OutputLanguage.English, loaded.Settings.OutputLanguage);
        using var ms = new MemoryStream();
        new PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, ms, new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, IncludeReports = true });
        if (Environment.GetEnvironmentVariable("MYG_EN_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllBytes(outPath, ms.ToArray());
        }
        Assert.True(ms.Length > 0);
    }
}
