using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>EPLAN düzenindeki PLC kütüphanesi ve pin işlev yazıları.</summary>
public class PlcLibraryTests
{
    [Fact]
    public void Plc_library_loads_and_every_device_fits_an_a4_page()
    {
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        var devices = BuiltInDeviceLibrary.Load(catalog);
        Assert.Empty(catalog.Warnings);
        Assert.Empty(devices.Warnings);
        var plc = devices.All.Where(d => d.Id.StartsWith("dev.plc.", StringComparison.Ordinal) && d.Symbol.StartsWith("plc.", StringComparison.Ordinal)).ToList();
        Assert.True(plc.Count >= 25, plc.Count.ToString());
        foreach (var id in new[] { "dev.plc.delta.as228t", "dev.plc.delta.dvp12se11t", "dev.plc.delta.dvp12sa211r", "dev.plc.siemens.1214c.dcdcdc",
                     "dev.plc.siemens.1211c.dcdcdc", "dev.plc.veichi.vc5-1616mat", "dev.plc.veichi.vh210-0808tn" })
        {
            Assert.NotNull(devices.Find(id));
        }
        var as228 = devices.Find("dev.plc.delta.as228t")!;
        Assert.Equal(["plc.delta.as228t.2"], as228.Parts);
        var p1 = catalog.Find(as228.Symbol)!;
        Assert.Equal(SymbolRole.Main, p1.Role);
        Assert.Equal(8, p1.ConnectionPoints.Count(c => c.Function == PinFunction.Input));
        Assert.Contains(p1.ConnectionPoints, c => c.Id == "X0.7" && c.Description == "X0.7");
        var p2 = catalog.Find("plc.delta.as228t.2")!;
        Assert.Equal(["X0.8", "X0.9", "X0.10", "X0.11", "X0.12", "X0.13", "X0.14", "X0.15"],
            p2.ConnectionPoints.Where(c => c.Function == PinFunction.Input).Select(c => c.Id));
        Assert.Equal(["Y0.8", "Y0.9", "Y0.10", "Y0.11"], p2.ConnectionPoints.Where(c => c.Function == PinFunction.Output).Select(c => c.Id));
        // A4 yatay: x 25'e konunca 290'da biter (çerçeve 292)
        foreach (var s in catalog.All.Where(s => s.Id.StartsWith("plc.", StringComparison.Ordinal)))
        {
            Assert.True(s.ConnectionPoints.All(c => c.X % 5 == 0 && c.Y % 5 == 0), s.Id);
            Assert.True(s.ConnectionPoints.Max(c => c.X) <= 265, s.Id);
        }
    }

    [Fact]
    public void Pin_texts_wrap_inside_the_box_and_undo_and_survive_save()
    {
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        var doc = ProjectDocument.CreateNew("PLC");
        doc.Pages[1].Format = PageFormat.A4;
        var s = new EditorSession(doc, catalog) { ActivePage = doc.Pages[1] };
        var d = catalog.Find("plc.delta.as228t")!.CreateDevice(25, 100, "CPU");
        s.AddPlacements([d]);
        s.SetPinText(d, "X0.0", "PANO ACİL STOP");
        s.SetPinText(d, "Y0.1", "KULE | SARI");
        var texts = s.Annotations.PinFunctionTexts(d).ToList();
        // 25 mm aralık, 3 mm yazı: "PANO ACİL" + "STOP"; elle bölünmüş "KULE" / "SARI"
        Assert.Equal(["PANO ACİL", "STOP", "KULE", "SARI"], texts.Select(t => t.Text));
        Assert.True(texts[0].Position.Y > 100 && texts[1].Position.Y > texts[0].Position.Y);   // girişte pinin altında
        Assert.True(texts[3].Position.Y < 145 && texts[2].Position.Y < texts[3].Position.Y);   // çıkışta pinin üstünde
        Assert.All(texts, t => Assert.True(t.Bounds.Left > 25 && t.Bounds.Right < 290));

        // Yerinde düzenleme: yazının üstüne ve boş kanalın yazı yerine çift tık
        var hit = s.FindInlineText(texts[0].Position, 0.5)!;
        Assert.Equal((InlineTextKind.DevicePinText, "X0.0", "PANO ACİL STOP"), (hit.Kind, hit.PinId, hit.Text));
        var empty = s.FindInlineText(new(25 + 60 + 25 * 3, 100 + 8), 0.5)!;
        Assert.Equal((InlineTextKind.DevicePinText, "X0.3", ""), (empty.Kind, empty.PinId, empty.Text));
        Assert.Null(s.ApplyInlineText(empty, "START\nBUTON"));
        Assert.Equal("START\nBUTON", d.PinText("X0.3"));
        s.Undo();
        Assert.Equal("", d.PinText("X0.3"));

        var back = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(doc));
        var d2 = back.Pages[1].Objects.OfType<DeviceObject>().Single();
        Assert.Equal("PANO ACİL STOP", d2.PinText("X0.0"));

        // Kablo adı PLC adresinden (pin açıklaması)
        Assert.DoesNotContain(DrcEngine.Run(doc, s.Network, catalog), f => f.Severity == DrcSeverity.Error);
        var pdf = Environment.GetEnvironmentVariable("PLC_PDF");
        using var stream = pdf is { Length: > 0 } ? (Stream)File.Create(pdf) : new MemoryStream();
        Assert.Empty(new PdfExporter(catalog, Serilog.Core.Logger.None).Export(doc, stream,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome }));
    }
}
