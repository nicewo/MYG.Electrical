using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Kablolama listesi: klemens düzeyinde uçlar, kanal ağı yolu, renk önerisi, yüksük, kapak demeti.</summary>
public class WiringListTests
{
    private static PanelDuctObject Duct(double x1, double y1, double x2, double y2) =>
        new() { X = Math.Min(x1, x2), Y = Math.Min(y1, y2), Width = Math.Max(2, Math.Abs(x2 - x1)), Height = Math.Max(2, Math.Abs(y2 - y1)) };

    [Fact]
    public void Route_follows_connected_ducts_and_reports_gaps()
    {
        // ┌─ üst yatay kanal, sol dikey kanal ─┐ L şeklinde birleşik
        var top = Duct(10, 10, 110, 12);
        var left = Duct(10, 10, 12, 110);
        var r = PanelWiring.Route([top, left], new Point2D(100, 20), new Point2D(20, 100), 1);
        Assert.True(r.Connected);
        Assert.Equal(2, r.Ducts.Count);
        // giriş 8 + üst kanalda ~89 + sol kanalda ~88 + çıkış 8: kuş uçuşu (160) değil, kanal boyunca
        Assert.InRange(r.Paper, 180, 200);
        // kopuk kanal: yine de yol verir, Connected=false
        var far = Duct(60, 60, 110, 62);
        var g = PanelWiring.Route([top, far], new Point2D(20, 20), new Point2D(100, 70), 1);
        Assert.False(g.Connected);
    }

    [Fact]
    public void Wiring_list_has_terminal_level_ends_lengths_ferrules_and_door_bundle()
    {
        var p = new DuzHatSirlama();
        var s = p.Session;
        var plate = s.AddPanelPage(800, 1000, 300);
        s.ActivePage = plate;
        s.AutoPlacePanel();
        var front = s.AddPanelPage(800, 1000, 300, front: true);
        s.ActivePage = front;
        s.AutoPlacePanel();

        var rows = WiringList.Build(p.Doc, s.Network);
        Assert.NotEmpty(rows);
        // Uçlar cihaz:klemens, sıralı (Nereden ≤ Nereye)
        Assert.All(rows, r => Assert.True(r.FromPin.Length > 0 && r.ToPin.Length > 0));
        Assert.All(rows, r => Assert.True(NaturalComparer.Instance.Compare(r.FromDevice, r.ToDevice) <= 0));
        var placedOnPlate = rows.Where(r => r.Bundle == WiringBundle.Plate).ToList();
        Assert.NotEmpty(placedOnPlate);
        Assert.All(placedOnPlate, r => Assert.True(r.LengthMm >= 2 * PanelWiring.EndSlackMm));
        if (rows.FirstOrDefault(r => r.Bundle == WiringBundle.DoorToPlate) is { } door)
        {
            Assert.True(door.LengthMm >= WiringList.HingeLoopMm + 2 * PanelWiring.EndSlackMm);
        }
        Assert.All(rows.Where(r => r.Bundle == WiringBundle.NotPlaced), r => Assert.Null(r.LengthMm));

        var table = WiringList.Table(p.Doc, s.Network);
        Assert.Equal(rows.Count, table.Rows.Count);
        Assert.Equal("Kablolama listesi", table.Title);
        // Smart Script: her kablo iki uç, numaralı kabloda etiket = numara, cihaza göre sıralı
        var markers = WiringList.SmartScriptMarkers(p.Doc, s.Network);
        Assert.Equal(2 * rows.Count, markers.Rows.Count);
        Assert.Equal("Etiket", markers.Headers[0]);
        var numbered = rows.First(r => r.Number.Length > 0);
        Assert.Equal(2, markers.Rows.Count(m => m[0] == numbered.Number && m[3] == numbered.Number && (m[4] == numbered.From || m[4] == numbered.To)) );
        var devicesInOrder = markers.Rows.Select(m => m[4].Split(':')[0]).ToList();
        Assert.Equal(devicesInOrder.OrderBy(d => d, NaturalComparer.Instance), devicesInOrder);
        if (Environment.GetEnvironmentVariable("MYG_WIRING_OUT") is { Length: > 0 } mo)
        {
            Infrastructure.Reports.XlsxReportWriter.Write([markers], mo + "-smartscript.xlsx");
        }
        // PDF rapor sayfaları pano projesinde kablolama listesini içerir
        Assert.Contains(ReportPages.Build(p.Doc, s.Network, p.Catalog), x => x.Page.Name.StartsWith("Kablolama listesi", StringComparison.Ordinal));
        if (Environment.GetEnvironmentVariable("MYG_WIRING_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllLines(outPath + ".txt", table.Rows.Select(r => string.Join(" | ", r)));
            using var f = File.Create(outPath + ".pdf");
            new Infrastructure.Pdf.PdfExporter(s.Catalog, Serilog.Core.Logger.None).Export(p.Doc, f,
                new Infrastructure.Pdf.PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, IncludeReports = true });
        }
    }

    [Fact]
    public void Ferrule_colors_and_iec_color_suggestion()
    {
        Assert.Equal("1,5 BK", WiringList.Ferrule(1.5));
        Assert.Equal("0,75 GY", WiringList.Ferrule(0.75));
        Assert.Equal("2,5 BU", WiringList.Ferrule(2.5));
        Assert.Equal("0,34", WiringList.Ferrule(0.34));
    }
}
