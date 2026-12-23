using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;
using MYG.Electrical.Infrastructure.Reports;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Kapak delik/kesim planı: standart Ø22,3, katalog kesimi (HMI), koordinatlar, denetim, DXF.</summary>
public class DoorCutoutTests
{
    private static (EditorSession S, Page Front) Door()
    {
        var lib = BuiltInSymbolLibrary.Instance;
        var devices = BuiltInDeviceLibrary.Load(lib);
        var s = new EditorSession(ProjectDocument.CreateNew(), lib);
        s.PlaceDevice(devices.Find("dev.hmi.delta.7")!, new Point2D(180, 100));
        s.PlaceDevice(devices.Find("dev.button.start")!, new Point2D(100, 150));
        s.PlaceDevice(devices.Find("dev.lamp.red.24v")!, new Point2D(140, 150));
        var front = s.AddPanelPage(600, 800, 250, front: true);
        s.ActivePage = front;
        s.AutoPlacePanel();
        return (s, front);
    }

    [Fact]
    public void Cutouts_use_catalogue_or_standard_sizes_with_real_coordinates()
    {
        var (s, front) = Door();
        var cutouts = DoorCutouts.OnPage(s.Document, front, out var missing);
        Assert.Empty(missing);
        Assert.Equal(3, cutouts.Count);
        var hmi = Assert.Single(cutouts, c => c.Shape == CutoutShape.Rect);
        Assert.Equal((196.9, 142.9, false), (hmi.Width, hmi.Height, hmi.Standard));
        Assert.All(cutouts.Where(c => c.Shape == CutoutShape.Round), c => Assert.Equal((22.3, true), (c.Width, c.Standard)));
        Assert.Equal("Ø22,3", cutouts.First(c => c.Shape == CutoutShape.Round).SizeText);
        // Koordinat kapak içinde (gerçek mm)
        Assert.All(cutouts, c => Assert.True(c.X > 0 && c.X < 600 && c.Y > 0 && c.Y < 800, $"{c.Device.Reference} {c.X},{c.Y}"));

        var table = PanelReports.Cutouts(s.Document);
        Assert.Equal(3, table.Rows.Count);
        Assert.Contains(table.Rows, r => r[4] == "196,9 x 142,9" && r[7] == "");

        // DXF: 2 CIRCLE (r = 11,15), HMI kesimi kapalı POLYLINE, kapak çerçevesi
        var dxf = DoorDxfWriter.Build(s.Document, out var count);
        Assert.Equal(3, count);
        Assert.Equal(2, CountOf(dxf, "CIRCLE\n8\nDELIK"));
        Assert.Contains("\n40\n11.15\n", dxf);
        Assert.Contains("POLYLINE\n8\nKESIM", dxf);
        Assert.Contains("POLYLINE\n8\nKAPAK", dxf);
        Assert.EndsWith("EOF\n", dxf);
        if (Environment.GetEnvironmentVariable("MYG_DOOR_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllText(outPath + ".dxf", dxf);
            using var f = File.Create(outPath + ".pdf");
            new Infrastructure.Pdf.PdfExporter(s.Catalog, Serilog.Core.Logger.None).Export(s.Document, f,
                new Infrastructure.Pdf.PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, PageIndices = [s.Document.Pages.IndexOf(front)] });
        }
    }

    private static int CountOf(string text, string part) => (text.Length - text.Replace(part, "", StringComparison.Ordinal).Length) / part.Length;

    [Fact]
    public void Overlapping_and_edge_cutouts_are_reported_and_explicit_size_overrides_standard()
    {
        var (s, front) = Door();
        var doc = s.Document;
        var buttons = front.Objects.OfType<PanelDeviceObject>().Where(d => d.Width < 50).ToList();
        // İki buton üst üste
        buttons[1].X = buttons[0].X + 5;
        buttons[1].Y = buttons[0].Y;
        var issues = PanelChecks.Run(doc, front);
        Assert.Contains(issues, i => i.Severity == PanelIssueSeverity.Error && i.Message.Contains("üst üste", StringComparison.Ordinal));
        // Kenara yapışık
        var door = PanelGeometry.Enclosure(front)!;
        buttons[0].X = door.X;
        Assert.Contains(PanelChecks.Run(doc, front), i => i.Message.Contains("kenarına", StringComparison.Ordinal));

        // Katalog kesimi (ör. Ø16 buton) standardı ezer; kaydedip açınca korunur
        var record = DeviceRegistry.Find(doc, buttons[0].Reference)!;
        record.Footprint = record.Footprint!.Clone();
        record.Footprint.Cutout = CutoutShape.Round;
        record.Footprint.CutoutWidth = 16.2;
        var c = DoorCutouts.OnPage(doc, front, out _).Single(x => x.Device == buttons[0]);
        Assert.Equal((16.2, false), (c.Width, c.Standard));
        var loaded = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(doc));
        Assert.Equal(16.2, DeviceRegistry.Find(loaded, record.Reference)!.Footprint!.CutoutWidth);
    }
}
