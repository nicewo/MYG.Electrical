using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

public class ArrangeTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;

    private static (EditorSession S, RectangleObject A, RectangleObject B, RectangleObject C) ThreeBoxes(bool snap)
    {
        var s = new EditorSession(ProjectDocument.CreateNew("T"), Lib);
        s.Settings.SnapEnabled = snap;
        var a = new RectangleObject { X = 10.3, Y = 20, Width = 10, Height = 5 };
        var b = new RectangleObject { X = 40, Y = 31.7, Width = 20, Height = 8 };
        var c = new RectangleObject { X = 101, Y = 24, Width = 6, Height = 12 };
        foreach (var r in new[] { a, b, c })
        {
            s.AddObject(r);
        }
        s.SelectAll();
        return (s, a, b, c);
    }

    [Fact]
    public void Align_without_snap_uses_exact_edges_and_is_one_undo_step()
    {
        var (s, a, b, c) = ThreeBoxes(snap: false);
        Assert.Equal(2, s.AlignSelection(AlignMode.Left));
        Assert.All(new[] { a, b, c }, r => Assert.Equal(10.3, r.X, 9));
        s.AlignSelection(AlignMode.Bottom);
        Assert.All(new[] { a, b, c }, r => Assert.Equal(39.7, r.Y + r.Height, 9));
        s.Undo();
        s.Undo();
        Assert.Equal((40, 31.7), (b.X, b.Y));
    }

    [Fact]
    public void Align_with_snap_moves_by_whole_grid_steps()
    {
        var (s, a, b, c) = ThreeBoxes(snap: true);
        var grid = s.Settings.GridSpacing;
        var before = new[] { a.Y, b.Y, c.Y };
        s.AlignSelection(AlignMode.Top);
        var after = new[] { a.Y, b.Y, c.Y };
        for (var i = 0; i < 3; i++)
        {
            var steps = (after[i] - before[i]) / grid;
            Assert.Equal(Math.Round(steps), steps, 9);
        }
        Assert.True(Math.Abs(b.Y - 20) < grid, "en yakın ızgara adımına");
    }

    [Fact]
    public void Center_align_with_snap_puts_device_connection_points_on_one_vertical()
    {
        var s = new EditorSession(ProjectDocument.CreateNew("T"), Lib);
        var k1 = s.PlaceSymbol(Lib.Find(SymbolIds.Coil)!, new Point2D(100, 100));
        var k2 = s.PlaceSymbol(Lib.Find(SymbolIds.NormallyOpen)!, new Point2D(135, 150));
        s.SelectAll();
        s.AlignSelection(AlignMode.CenterX);
        Assert.Equal(k1.SnapPoint.X, k2.SnapPoint.X, 9);
        Assert.Equal(0, k1.SnapPoint.X % s.Settings.GridSpacing, 9);
    }

    [Fact]
    public void Distribute_keeps_outer_objects_and_equalizes_gaps()
    {
        var (s, a, b, c) = ThreeBoxes(snap: false);
        Assert.Equal(1, s.DistributeSelection(horizontal: true));
        Assert.Equal(10.3, a.X, 9);
        Assert.Equal(101, c.X, 9);
        Assert.Equal(b.X - (a.X + a.Width), c.X - (b.X + b.Width), 9);
    }

    [Fact]
    public void Same_size_takes_the_largest_and_z_order_moves_selection()
    {
        var (s, a, b, c) = ThreeBoxes(snap: false);
        Assert.Equal(3, s.MakeSameSize(width: true, height: true));
        Assert.All(new[] { a, b, c }, r => Assert.Equal((20, 12), (r.Width, r.Height)));

        s.Select(a);
        Assert.True(s.MoveZOrder(ZOrderMove.ToFront));
        Assert.Same(a, s.ActivePage.Objects[^1]);
        Assert.True(s.MoveZOrder(ZOrderMove.Backward));
        Assert.Same(a, s.ActivePage.Objects[^2]);
        s.Undo();
        Assert.Same(a, s.ActivePage.Objects[^1]);
    }
}
