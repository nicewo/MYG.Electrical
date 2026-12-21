using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Serialization.Tests;

public class PanelSerializationTests
{
    [Fact]
    public void Panel_page_round_trips_through_json()
    {
        var lib = BuiltInSymbolLibrary.Instance;
        var devices = BuiltInDeviceLibrary.Load(lib);
        var s = new EditorSession(ProjectDocument.CreateNew(), lib);
        s.PlaceDevice(devices.Find("dev.mcb.c16.1p")!, new Point2D(100, 100));
        s.AddPanelPage(800, 600, 250);
        s.AutoPlacePanel();

        var back = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(s.Document));
        var page = back.Pages.Single(PanelGeometry.IsPanelPage);
        Assert.Equal(s.ActivePage.PanelScale, page.PanelScale);
        Assert.Equal(s.ActivePage.Objects.Count, page.Objects.Count);
    }
}
