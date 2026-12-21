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
    public void Built_in_footprints_are_valid_and_flagged_for_verification()
    {
        Assert.Empty(Devices.Warnings);
        var withFootprint = Devices.All.Where(t => t.Footprint is not null).ToList();
        Assert.True(withFootprint.Count >= 40, $"{withFootprint.Count}");
        Assert.All(withFootprint, t =>
        {
            Assert.True(t.Footprint!.IsValid, t.Id);
            Assert.True(t.Footprint.Depth >= 0, t.Id);
            Assert.True(t.Footprint.Verify, $"{t.Id}: yerleşik ölçüler katalogdan doğrulanana kadar 'verify' olmalı");
        });
        Assert.Equal(MountType.DinRail, Devices.Find("dev.mcb.c16.1p")!.Footprint!.Mount);
        Assert.Equal(MountType.Door, Devices.Find("dev.button.start")!.Footprint!.Mount);
        Assert.Equal(MountType.Plate, Devices.Find("dev.vfd.22kw")!.Footprint!.Mount);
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
}
