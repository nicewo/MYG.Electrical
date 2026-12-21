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
}
