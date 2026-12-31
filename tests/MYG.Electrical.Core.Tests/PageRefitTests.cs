using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

public class PageRefitTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;

    private static Page Schematic(params DrawingObject[] objects)
    {
        var page = Page.Create("S", PageType.Schematic);
        page.Objects.AddRange(objects);
        return page;
    }

    private static PageRefitResult ToA4(Page page, FrameStyle frame = FrameStyle.Classic) =>
        PageRefit.Refit(page, PageFormat.A4, PageOrientation.Landscape, frame, Lib);

    private static void AssertInside(PageRefitResult result, FrameStyle frame = FrameStyle.Classic)
    {
        Assert.True(result.Fits);
        var area = PageLayout.DrawingArea(Page.Create("T", PageType.Schematic, PageFormat.A4), frame).Inflate(0.001);
        Assert.All(result.Objects, o => Assert.True(area.Contains(ObjectBounds.Get(o, Lib)), o.GetType().Name));
    }

    private static List<(PinRef, PinRef)> Wires(IEnumerable<DrawingObject> objects) =>
        new AutoWireEngine().Compute(objects).Select(w => (w.From, w.To)).OrderBy(w => w.ToString()).ToList();

    [Fact]
    public void Smaller_paper_keeps_everything_inside_with_same_connections()
    {
        var fuse = Lib.Find(SymbolIds.Fuse)!.CreateDevice(40, 40, "-F1");
        var lower = Lib.Find(SymbolIds.Fuse)!.CreateDevice(40, 260, "-F2");
        var rotated = Lib.Find(SymbolIds.Fuse)!.CreateDevice(380, 150, "-F3");
        rotated.Rotation = 90;
        var page = Schematic(fuse, lower, rotated, new LineObject { X1 = 40, Y1 = 275, X2 = 390, Y2 = 275 });
        Assert.NotEmpty(Wires(page.Objects));

        var result = ToA4(page);

        AssertInside(result);
        Assert.Equal(Wires(page.Objects), Wires(result.Objects));
        Assert.Equal(page.Objects.Select(o => o.Id), result.Objects.Select(o => o.Id));
        Assert.Equal((40, 40), (fuse.X, fuse.Y));
    }

    [Fact]
    public void Content_that_cannot_be_compressed_is_scaled_uniformly()
    {
        var rect = new RectangleObject { X = 25, Y = 20, Width = 380, Height = 240 };
        var image = new ImageObject { X = 30, Y = 25, Width = 370, Height = 230 };

        var result = ToA4(Schematic(rect, image));

        AssertInside(result);
        Assert.True(result.Scale < 1);
        Assert.Equal(380 * result.Scale, ((RectangleObject)result.Objects[0]).Width, 6);
    }

    [Fact]
    public void Page_that_fits_is_only_moved_by_grid_steps()
    {
        var rect = new RectangleObject { X = 300, Y = 200, Width = 50, Height = 30 };

        var result = ToA4(Schematic(rect));

        AssertInside(result);
        Assert.Equal(1, result.Scale);
        var moved = (RectangleObject)result.Objects[0];
        var steps = (moved.X - rect.X) / Geometry.GeometryConstants.DefaultGridSpacingMm;
        Assert.Equal(Math.Round(steps), steps, 6);
        Assert.Equal(50, moved.Width);
    }

    [Fact]
    public void Cover_is_scaled_as_a_whole_in_both_directions()
    {
        var cover = ProjectDocument.CreateNew(format: PageFormat.A3).Pages[0];

        var small = ToA4(cover, FrameStyle.Eplan);
        var large = PageRefit.Refit(cover, PageFormat.A2, PageOrientation.Landscape, FrameStyle.Eplan, Lib);

        AssertInside(small, FrameStyle.Eplan);
        Assert.True(small.Scale < 1);
        Assert.True(large.Scale > 1);
    }
}
