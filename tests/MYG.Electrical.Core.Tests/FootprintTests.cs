using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

public class FootprintTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;
    private static readonly DeviceLibrary Devices = BuiltInDeviceLibrary.Load(Lib);

    [Fact]
    public void Built_in_footprints_are_valid()
    {
        Assert.Empty(Devices.Warnings);
        var withFootprint = Devices.All.Where(t => t.Footprint is not null).ToList();
        Assert.True(withFootprint.Count >= 40, $"{withFootprint.Count}");
        Assert.All(withFootprint, t =>
        {
            Assert.True(t.Footprint!.IsValid, t.Id);
            Assert.True(t.Footprint.Depth >= 0, t.Id);
            // doğrulanmış (verify=false) ölçüler yalnızca katalogdan kontrol edilmiş cihazlarda olabilir (aşağıdaki test)
        });
        Assert.Equal(MountType.DinRail, Devices.Find("dev.mcb.c16.1p")!.Footprint!.Mount);
        Assert.Equal(MountType.Door, Devices.Find("dev.button.start")!.Footprint!.Mount);
        Assert.Equal(MountType.Plate, Devices.Find("dev.vfd.22kw")!.Footprint!.Mount);
    }

    [Theory]
    [InlineData("dev.mcb.c16.1p", 18, 90, 76)]            // Siemens 5SL6 veri sayfası
    [InlineData("dev.mcb.c16.3p", 54, 90, 76)]
    [InlineData("dev.relay.1co.24vdc", 6.2, 87.9, 75.6)]  // Finder 38.51
    [InlineData("dev.terminal.fused", 8.2, 72.5, 56.5)]   // Phoenix Contact UK 5-HESI
    [InlineData("dev.plc.siemens.1212c.dcdcdc", 90, 100, 75)]
    [InlineData("dev.plc.siemens.1214c.dcdcdc", 110, 100, 75)]
    [InlineData("dev.hmi.delta.7", 215, 161, 35.5)]       // Delta DOP-107
    [InlineData("dev.plc.veichi.vc5-1616mat", 160, 90, 92.7)]
    public void Catalog_verified_footprints_match_manufacturer_data(string id, double w, double h, double d)
    {
        var f = Devices.Find(id)!.Footprint!;
        Assert.False(f.Verify, id);
        Assert.Equal((w, h, d), (f.Width, f.Height, f.Depth));
    }

    [Fact]
    public void Placing_a_device_copies_the_footprint_to_the_project_record_independently()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Lib);
        var t = Devices.Find("dev.mpcb.9-14")!;
        s.PlaceDevice(t, new Point2D(100, 100));

        var rec = Assert.Single(s.Document.Devices);
        Assert.NotNull(rec.Footprint);
        Assert.Equal(45, rec.Footprint!.Width);
        Assert.NotSame(t.Footprint, rec.Footprint);
        Assert.NotSame(rec.Footprint, rec.Clone().Footprint);
    }

    [Fact]
    public void Editing_template_info_keeps_or_clears_the_footprint()
    {
        var t = Devices.Find("dev.contactor.9a.24vdc")!;
        var info = t.Info with { Footprint = new Footprint { Width = 45, Height = 90, Depth = 100, Mount = MountType.DinRail } };
        var edited = t.WithInfo(info, "user.k1");
        Assert.Equal(90, edited.Footprint!.Height);
        Assert.False(edited.Footprint.Verify);

        var cleared = edited.WithInfo(edited.Info with { Footprint = new Footprint { Width = 0, Height = 0 } });
        Assert.Null(cleared.Footprint);
    }

    [Fact]
    public void Footprint_comparison_treats_missing_as_equal_only_to_missing()
    {
        Assert.True(Footprint.Same(null, null));
        Assert.False(Footprint.Same(null, new Footprint { Width = 1, Height = 1 }));
        Assert.True(Footprint.Same(new Footprint { Width = 5, Height = 6, Depth = 7 }, new Footprint { Width = 5, Height = 6, Depth = 7 }));
        Assert.False(Footprint.Same(new Footprint { Width = 5, Height = 6 }, new Footprint { Width = 5, Height = 7 }));
    }

    [Theory]
    [InlineData("iec.mcb.1p koruma", 18, MountType.DinRail)]
    [InlineData("iec.mcb.3p koruma", 54, MountType.DinRail)]
    [InlineData("user.duzhat-ac10 motor ve sürücü", 150, MountType.Plate)]
    [InlineData("iec.pushbutton.no", 30, MountType.Door)]
    [InlineData("iec.terminal klemens", 6.2, MountType.DinRail)]
    [InlineData("bilinmeyen cihaz", 36, MountType.DinRail)]
    public void Estimated_footprint_follows_symbol_kind(string key, double width, MountType mount)
    {
        var fp = Cabinet.FootprintEstimator.Estimate(key);
        Assert.Equal(width, fp.Width);
        Assert.Equal(mount, fp.Mount);
        Assert.True(fp.IsValid && fp.Verify);
    }
}
