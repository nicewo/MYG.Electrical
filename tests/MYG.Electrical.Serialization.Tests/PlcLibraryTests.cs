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
        Assert.Empty(as228.Parts); // 16 giriş + 12 çıkış tek kutuda
        var box = catalog.Find(as228.Symbol)!;
        Assert.Equal(16, box.ConnectionPoints.Count(c => c.Function == PinFunction.Input));
        Assert.Equal(12, box.ConnectionPoints.Count(c => c.Function == PinFunction.Output));
        Assert.Contains(box.ConnectionPoints, c => c.Id == "X0.15" && c.Description == "X0.15");
        // A4 yatay: x 25'e konunca 290'da biter (çerçeve 292)
        foreach (var s in catalog.All.Where(s => s.Id.StartsWith("plc.", StringComparison.Ordinal)))
        {
            Assert.True(s.ConnectionPoints.All(c => c.X % 5 == 0 && c.Y % 5 == 0), s.Id);
            Assert.True(s.ConnectionPoints.Max(c => c.X) <= 265, s.Id);
            Assert.Equal(SymbolRole.Standalone, s.Role);
        }
    }

    [Fact]
    public void Pin_texts_wrap_inside_the_box_and_undo_and_survive_save()
    {
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        var doc = ProjectDocument.CreateNew("PLC");
        doc.Pages[1].Format = PageFormat.A4;
        var s = new EditorSession(doc, catalog) { ActivePage = doc.Pages[1] };
        var d = catalog.Find("plc.gen.cpu8")!.CreateDevice(25, 100, "CPU");
        s.AddPlacements([d]);
        s.SetPinText(d, "X0", "PANO ACİL STOP");
        s.SetPinText(d, "Y1", "KULE | SARI");
        var texts = s.Annotations.PinFunctionTexts(d).ToList();
        // 25 mm aralık, 3 mm yazı: "PANO ACİL" + "STOP"; elle bölünmüş "KULE" / "SARI"
        Assert.Equal(["PANO ACİL", "STOP", "KULE", "SARI"], texts.Select(t => t.Text));
        Assert.True(texts[0].Position.Y > 100 && texts[1].Position.Y > texts[0].Position.Y);   // girişte pinin altında
        Assert.True(texts[3].Position.Y < 145 && texts[2].Position.Y < texts[3].Position.Y);   // çıkışta pinin üstünde
        Assert.All(texts, t => Assert.True(t.Bounds.Left > 25 && t.Bounds.Right < 290));

        // Yerinde düzenleme: yazının üstüne ve boş kanalın yazı yerine çift tık
        // 16 kanallı kutuda (10 mm aralık) işlev yazısı dik
        var d16 = catalog.Find("plc.delta.as228t")!.CreateDevice(25, 10, "A2");
        d16.PinTexts["X0.12"] = "GRUP 1 FAN ARIZA";
        var dense = s.Annotations.PinFunctionTexts(d16).ToList();
        Assert.All(dense, t => Assert.Equal(270, t.Rotation));
        Assert.True(dense[0].Bounds.Height > dense[0].Bounds.Width);
        var hit = s.FindInlineText(texts[0].Position, 0.5)!;
        Assert.Equal((InlineTextKind.DevicePinText, "X0", "PANO ACİL STOP"), (hit.Kind, hit.PinId, hit.Text));
        var empty = s.FindInlineText(new(25 + 60 + 25 * 3, 100 + 8), 0.5)!;
        Assert.Equal((InlineTextKind.DevicePinText, "X3", ""), (empty.Kind, empty.PinId, empty.Text));
        Assert.Null(s.ApplyInlineText(empty, "START\nBUTON"));
        Assert.Equal("START\nBUTON", d.PinText("X3"));
        s.Undo();
        Assert.Equal("", d.PinText("X3"));

        var back = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(doc));
        var d2 = back.Pages[1].Objects.OfType<DeviceObject>().Single();
        Assert.Equal("PANO ACİL STOP", d2.PinText("X0"));

        // Kablo adı PLC adresinden (pin açıklaması)
        Assert.DoesNotContain(DrcEngine.Run(doc, s.Network, catalog), f => f.Severity == DrcSeverity.Error);
        var pdf = Environment.GetEnvironmentVariable("PLC_PDF");
        using var stream = pdf is { Length: > 0 } ? (Stream)File.Create(pdf) : new MemoryStream();
        Assert.Empty(new PdfExporter(catalog, Serilog.Core.Logger.None).Export(doc, stream,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome }));
    }
}

/// <summary>EPLAN düzenindeki sürücü (inverter) kütüphanesi.</summary>
public class DriveLibraryTests
{
    [Fact]
    public void Drives_load_and_control_texts_stay_on_one_line_beside_the_terminal()
    {
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        var devices = BuiltInDeviceLibrary.Load(catalog);
        Assert.Empty(catalog.Warnings);
        Assert.Empty(devices.Warnings);
        foreach (var (id, terminals) in new[]
                 {
                     ("dev.vfd.veichi.ac10", new[] { "R/L", "T/N", "U", "TA", "TC", "X1", "X4", "A+" }),
                     ("dev.vfd.veichi.ac310", new[] { "R", "X7", "PLC", "AI2", "AO2" }),
                     ("dev.vfd.delta.me300", new[] { "R/L1", "U/T1", "MI5", "DCM", "RA", "S1" }),
                     ("dev.vfd.delta.ms300", new[] { "MI7", "MO2", "SG+", "ACI", "DFM" }),
                     ("dev.vfd.veichi.ac300", new[] { "X5/PUL", "AO", "A+", "AI2" }),
                     ("dev.vfd.veichi.ac70", new[] { "X6", "PUL", "Y2", "VS1", "AS" }),
                     ("dev.vfd.delta.vfd-el", new[] { "MI6", "AFM", "AVI" }),
                     ("dev.vfd.delta.c2000", new[] { "FWD", "MI8", "RA2", "AUI", "-10V", "STO1", "SCM2", "AFM2" }),
                     ("dev.vfd.delta.cp2000", new[] { "RA3", "RC3", "AVI2", "MI8", "SG-" }),
                 })
        {
            var t = devices.Find(id)!;
            var def = catalog.Find(t.Symbol)!;
            Assert.All(terminals, p => Assert.Contains(def.ConnectionPoints, c => c.Id == p));
            Assert.True(def.ConnectionPoints.All(c => c.X % 5 == 0 && c.Y % 5 == 0), id);
        }
        var doc = ProjectDocument.CreateNew("Sürücü");
        var s = new EditorSession(doc, catalog) { ActivePage = doc.Pages[1] };
        var d = catalog.Find("vfd.veichi.ac10")!.CreateDevice(100, 50, "DRV1");
        s.AddPlacements([d]);
        s.SetPinText(d, "X1", "İLERİ ÇALIŞ | KOMUTU");
        var line = Assert.Single(s.Annotations.PinFunctionTexts(d));
        Assert.Equal("İLERİ ÇALIŞ KOMUTU", line.Text);
        Assert.True(line.Bounds.Right < 170 && line.Bounds.Left > 100);
    }
}
