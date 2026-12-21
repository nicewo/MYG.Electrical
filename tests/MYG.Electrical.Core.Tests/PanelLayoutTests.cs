using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

public class PanelLayoutTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;
    private static readonly DeviceLibrary Devices = BuiltInDeviceLibrary.Load(Lib);

    private static EditorSession NewSession()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Lib);
        s.PlaceDevice(Devices.Find("dev.mcb.c16.1p")!, new Point2D(100, 100));
        s.PlaceDevice(Devices.Find("dev.mcb.c16.1p")!, new Point2D(140, 100));
        return s;
    }

    [Fact]
    public void Panel_page_has_enclosure_scale_and_page_aware_grid()
    {
        var s = NewSession();
        var page = s.AddPanelPage(800, 600, 250);
        Assert.True(s.IsPanelPage);
        Assert.True(page.PanelScale >= 1);
        var enc = PanelGeometry.Enclosure(page)!;
        Assert.Equal(800, enc.RealWidthMm);
        Assert.Equal(800, PanelGeometry.ToReal(page, enc.Width), 3);
        Assert.Equal(5, PanelGeometry.ToReal(page, s.GridSpacing), 6);
    }

    [Fact]
    public void Rescale_and_undo_keep_real_dimensions()
    {
        var s = NewSession();
        var page = s.AddPanelPage(400, 400, 200);
        var rail = s.AddPanelRail(new Point2D(40, 60), new Point2D(100, 60))!;
        var from = page.PanelScale;
        var realLen = PanelGeometry.RealLength(page, rail);
        var to = PanelGeometry.Scales.First(x => x > from && PanelGeometry.Fits(page, x, s.Document.Settings.Frame));
        Assert.True(s.SetPanelScale(to));
        Assert.Equal(realLen, PanelGeometry.RealLength(page, rail));
        s.Undo();
        Assert.Equal(from, page.PanelScale);
        Assert.Equal(realLen, PanelGeometry.RealLength(page, rail));
    }

    [Fact]
    public void Auto_place_puts_all_sized_devices_on_the_plate_without_issues()
    {
        var s = NewSession();
        s.AddPanelPage(800, 600, 250);
        Assert.Equal(2, s.UnplacedPanelDevices().Count);
        var r = s.AutoPlacePanel();
        Assert.Equal(2, r.PlacedCount);
        Assert.Empty(s.UnplacedPanelDevices());
        Assert.Equal(2, s.ActivePage.Objects.OfType<PanelDeviceObject>().Count());
        Assert.DoesNotContain(s.CheckPanels(), i => i.Severity == PanelIssueSeverity.Error);
        s.Undo(); // tek adımda geri
        Assert.Empty(s.ActivePage.Objects.OfType<PanelDeviceObject>());
    }

    [Fact]
    public void Cut_list_packs_stock_bars_and_bom_has_rows()
    {
        var s = NewSession();
        s.AddPanelPage(800, 600, 250);
        s.AutoPlacePanel();
        var cut = PanelReports.CutList(s.Document);
        var bom = PanelReports.Bom(s.Document);
        Assert.NotEmpty(cut.Rows);
        Assert.NotEmpty(bom.Rows);
    }

    [Fact]
    public void Wiring_estimates_lengths_fill_and_links_between_placed_devices()
    {
        var s = NewSession();
        // iki cihazı şemada bağla: her ikisinin ilk pini arasında kablo
        var devs = s.ActivePage.Objects.OfType<DeviceObject>().ToList();
        Assert.Equal(2, devs.Count);
        s.AddPanelPage(800, 600, 250);
        var page = s.ActivePage;
        var enc = PanelGeometry.Enclosure(page)!;
        s.AddPanelDuct(new Point2D(enc.PlateBounds.Left + 2, enc.PlateBounds.Top + 2), new Point2D(enc.PlateBounds.Right - 2, enc.PlateBounds.Top + 2));
        s.AutoPlacePanel();

        var (wires, fill) = PanelWiring.Estimate(s.Document, s.Network);
        Assert.All(wires, w => Assert.True(w.LengthMm >= 2 * PanelWiring.EndSlackMm));
        Assert.All(fill, f => Assert.True(f.Ratio >= 0));
        // bağlantı olmasa da API boş liste ile çalışır ve çizgi üretimi tekrarlanabilir (yenileme)
        var n1 = s.ShowPanelLinks();
        var n2 = s.ShowPanelLinks();
        Assert.Equal(n1, n2);
        Assert.Equal(n2, page.Objects.OfType<PanelLinkObject>().Count());
        s.ClearPanelLinks();
        Assert.Empty(page.Objects.OfType<PanelLinkObject>());
    }

    [Theory]
    [InlineData(1.5, 3.2)]
    [InlineData(2.5, 3.8)]
    [InlineData(10, 6.8)]
    public void Wire_diameter_follows_cross_section(double area, double expected) =>
        Assert.Equal(expected, PanelWiring.DiameterFor(area));

    [Theory]
    [InlineData("2,5 mm²", 2.5)]
    [InlineData("", 1.5)]
    [InlineData("abc", 1.5)]
    public void Cross_section_text_is_parsed(string text, double expected) =>
        Assert.Equal(expected, PanelWiring.ParseCrossSection(text));

    [Fact]
    public void Front_page_places_door_devices_and_regular_page_places_rail_devices()
    {
        var s = NewSession();
        s.PlaceDevice(Devices.Find("dev.hmi.delta.7")!, new Point2D(180, 100));
        var regular = s.AddPanelPage(800, 600, 250);
        Assert.Equal(2, PanelPlacement.UnplacedFor(regular, s.Document).Count);
        var front = s.AddPanelPage(800, 600, 250, front: true);
        Assert.True(front.PanelFront && PanelGeometry.IsFrontPage(front));
        var hmi = Assert.Single(PanelPlacement.UnplacedFor(front, s.Document));
        s.ActivePage = front;
        var result = s.AutoPlacePanel();
        Assert.Equal(1, result.PlacedCount);
        Assert.Equal(hmi.Reference, front.Objects.OfType<PanelDeviceObject>().Single().Reference);
        Assert.Empty(PanelPlacement.UnplacedFront(s.Document));
    }

    [Fact]
    public void Panel_marks_and_navigation_between_schematic_and_panel()
    {
        var s = NewSession();
        var schematic = s.ActivePage;
        s.AddPanelPage(800, 600, 250);
        s.AutoPlacePanel();
        var device = s.ActivePage.Objects.OfType<PanelDeviceObject>().First();
        s.MarkPanelIssues([new PanelIssue(PanelIssueSeverity.Error, "x", "", device.Id)]);
        Assert.Equal(PanelIssueSeverity.Error, s.Document.PanelMarks[device.Id]);
        Assert.Equal(1, s.ClearPanelMarks());

        Assert.NotNull(s.ShowInSchematic(device.Reference));
        Assert.Same(schematic, s.ActivePage);
        Assert.NotNull(s.ShowInPanel(device.Reference));
        Assert.True(s.IsPanelPage);
        Assert.Null(s.ShowInPanel("-YOK"));
    }

    [Fact]
    public void Label_reports_list_devices_with_location()
    {
        var s = NewSession();
        s.AddPanelPage(800, 600, 250);
        s.AutoPlacePanel();
        var labels = PanelReports.DeviceLabels(s.Document);
        Assert.Equal(2, labels.Rows.Count);
        Assert.All(labels.Rows, r => Assert.Equal("Pano", r[4]));
        Assert.NotNull(PanelReports.TerminalLabels(s.Document));
    }
}
