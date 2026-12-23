using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Infrastructure.Reports;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Pano: kağıt yönü, kapak dizilimi, montaj plakası delik planı.</summary>
public class PanelDrillTests
{
    private static EditorSession Session(params string[] devices)
    {
        var lib = BuiltInSymbolLibrary.Instance;
        var lib2 = BuiltInDeviceLibrary.Load(lib);
        var s = new EditorSession(ProjectDocument.CreateNew(), lib);
        var x = 60.0;
        foreach (var id in devices)
        {
            s.PlaceDevice(lib2.Find(id)!, new Point2D(x, 120));
            x += 40;
        }
        return s;
    }

    [Fact]
    public void Tall_panel_gets_portrait_paper_and_wide_panel_landscape()
    {
        var s = Session();
        Assert.Equal(PageOrientation.Portrait, s.AddPanelPage(600, 1200, 300).Orientation);
        Assert.Equal(PageOrientation.Landscape, s.AddPanelPage(1200, 800, 300).Orientation);
        Assert.Equal(PageOrientation.Landscape, s.AddPanelPage(600, 600, 250).Orientation);
        var tall = s.AddPanelPage(600, 1200, 300);
        Assert.True(PanelGeometry.Enclosure(tall)!.Bounds.Bottom < tall.Height); // sığdı
    }

    [Fact]
    public void Door_is_arranged_hmi_on_top_then_lamps_then_buttons_centered()
    {
        var s = Session("dev.hmi.delta.7", "dev.button.start", "dev.button.stop", "dev.lamp.green.24v", "dev.lamp.red.24v", "dev.button.estop");
        var front = s.AddPanelPage(600, 800, 250, front: true);
        s.ActivePage = front;
        s.AutoPlacePanel();
        var cutouts = DoorCutouts.OnPage(s.Document, front, out _);
        var hmi = cutouts.Single(c => c.Shape == CutoutShape.Rect);
        Assert.Equal(300, hmi.X, 0.6); // ortalı
        var round = cutouts.Where(c => c.Shape == CutoutShape.Round).ToList();
        Assert.All(round, c => Assert.True(c.Y > hmi.Y + hmi.Height / 2, "lamba/buton HMI'nin altında"));
        var lampsY = round.Where(c => c.Device.Caption.Contains("amba", StringComparison.OrdinalIgnoreCase) || c.Device.Reference.StartsWith("-P", StringComparison.Ordinal)).Select(c => c.Y).Distinct().ToList();
        var buttonY = round.Where(c => c.Device.Reference.StartsWith("-S", StringComparison.Ordinal)).Select(c => c.Y).Distinct().ToList();
        Assert.Single(lampsY);
        Assert.Single(buttonY);
        Assert.True(buttonY[0] > lampsY[0]);
        // Acil stop buton satırının sonunda
        var row = round.Where(c => Math.Abs(c.Y - buttonY[0]) < 0.5).OrderBy(c => c.X).ToList();
        Assert.True(row[^1].Width == DoorCutouts.PushbuttonHole);
        Assert.DoesNotContain(PanelChecks.Run(s.Document, front), i => i.Severity == PanelIssueSeverity.Error);
        if (Environment.GetEnvironmentVariable("MYG_PLATE_OUT") is { Length: > 0 } outPath)
        {
            using var f = File.Create(outPath + "-door.pdf");
            new Infrastructure.Pdf.PdfExporter(s.Catalog, Serilog.Core.Logger.None).Export(s.Document, f,
                new Infrastructure.Pdf.PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, PageIndices = [s.Document.Pages.IndexOf(front)] });
        }
        // Bir cihazı kaydır, "Kapağı diz" geri getirir, tek geri alma
        var d = front.Objects.OfType<PanelDeviceObject>().First();
        var (x0, y0) = (d.X, d.Y);
        d.X += 20;
        Assert.True(s.ArrangeDoor() >= 1);
        Assert.Equal((x0, y0), (d.X, d.Y));
        Assert.Equal(0, s.ArrangeDoor());
    }

    [Fact]
    public void Plate_holes_for_rails_ducts_and_devices()
    {
        Assert.Equal([20, 135, 250, 365, 480], PlateDrilling.Stations(500, 20, 150));
        Assert.Equal([30], PlateDrilling.Stations(60, 30, 300));

        var s = Session("dev.mcb.c16.1p", "dev.vfd.2.2kw.1ph");
        var page = s.AddPanelPage(800, 600, 250);
        s.ActivePage = page;
        s.AutoPlacePanel();
        var holes = PlateDrilling.OnPage(s.Document, page, out var missing);
        Assert.Contains(holes, h => h.Kind == "Ray");
        Assert.Contains(holes, h => h.Kind == "Kanal");
        Assert.All(holes, h => Assert.Equal(4.2, h.Diameter));
        // Ray delikleri en çok 150 mm arayla
        foreach (var g in holes.Where(h => h.Kind == "Ray").GroupBy(h => h.Owner))
        {
            var xs = g.OrderBy(h => h.X).Select(h => h.X).ToList();
            Assert.All(xs.Zip(xs.Skip(1)), p => Assert.InRange(p.Second - p.First, 1, 150.01));
        }
        // Sürücü plakaya vidalı: delik aralığı girilmemiş → uyarı; girilince 4 delik
        var drive = Assert.Single(missing);
        Assert.Contains(PanelChecks.Run(s.Document, page), i => i.Message.Contains("bağlantı delikleri", StringComparison.Ordinal));
        var record = DeviceRegistry.Find(s.Document, drive.Reference)!;
        record.Footprint = record.Footprint!.Clone();
        record.Footprint.HolePitchX = 60;
        record.Footprint.HolePitchY = 140;
        holes = PlateDrilling.OnPage(s.Document, page, out missing);
        Assert.Empty(missing);
        var dh = holes.Where(h => h.Kind == "Cihaz").ToList();
        Assert.Equal(4, dh.Count);
        Assert.Equal(60, dh.Max(h => h.X) - dh.Min(h => h.X), 0.2);
        Assert.Equal(140, dh.Max(h => h.Y) - dh.Min(h => h.Y), 0.2);

        var table = PanelReports.PlateHoles(s.Document);
        Assert.Equal(holes.Count, table.Rows.Count);
        var dxf = PlateDxfWriter.Build(s.Document, out var count);
        Assert.Equal(holes.Count, count);
        Assert.Contains("POLYLINE\n8\nPLAKA", dxf);
        Assert.Contains("\n40\n2.1\n", dxf);
        if (Environment.GetEnvironmentVariable("MYG_PLATE_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllText(outPath + ".dxf", dxf);
            using var f = File.Create(outPath + ".pdf");
            new Infrastructure.Pdf.PdfExporter(s.Catalog, Serilog.Core.Logger.None).Export(s.Document, f,
                new Infrastructure.Pdf.PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, PageIndices = [s.Document.Pages.IndexOf(page)] });
        }
    }
}
