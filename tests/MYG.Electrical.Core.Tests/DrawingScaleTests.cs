using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

public class DrawingScaleTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;

    private static (EditorSession Session, Page Page) NewSession(double scale)
    {
        var session = new EditorSession(ProjectDocument.CreateNew(format: PageFormat.A3), Lib);
        var page = session.Document.Pages.First(p => p.Type == PageType.Schematic);
        page.DrawingScale = scale;
        session.ActivePage = page;
        return (session, page);
    }

    private static int WireCount(Page page) => new AutoWireEngine().Compute(page.Objects).Count();

    private static void AssertPinsOnGrid(IEnumerable<DrawingObject> objects, double step) =>
        Assert.All(AutoWireEngine.CollectPins(objects), pin =>
        {
            Assert.Equal(Math.Round(pin.Position.X / step), pin.Position.X / step, 6);
            Assert.Equal(Math.Round(pin.Position.Y / step), pin.Position.Y / step, 6);
        });

    [Fact]
    public void Placed_symbol_on_scaled_page_wires_to_existing_device()
    {
        var (session, page) = NewSession(0.8);
        var old = Lib.Find(SymbolIds.Fuse)!.CreateDevice(80, 40, "-F1");
        old.Scale = 0.8;
        page.Objects.Add(old);
        Assert.Equal(4, session.GridSpacing, 9);

        var placed = session.PlaceSymbol(Lib.Find(SymbolIds.Fuse)!, session.Snap(new(80.9, 80.9)));

        Assert.Equal(0.8, placed.Scale, 9);
        AssertPinsOnGrid(page.Objects, 4);
        Assert.True(WireCount(page) > 0);
    }

    [Theory]
    [InlineData(1.0, 0.8, 8.0)]
    [InlineData(1.0, 1.0, 10.0)]
    public void Paste_converts_to_target_scale_and_keeps_connections(double sourceScale, double targetScale, double offset)
    {
        var (session, source) = NewSession(sourceScale);
        source.Objects.Add(Lib.Find(SymbolIds.Fuse)!.CreateDevice(80, 40, "-F1"));
        source.Objects.Add(Lib.Find(SymbolIds.Fuse)!.CreateDevice(80, 80, "-F2"));
        var wires = WireCount(source);
        Assert.True(wires > 0);
        session.SelectAll();
        session.CopySelection();

        var target = session.AddPage(PageType.Schematic);
        target.DrawingScale = targetScale;
        session.Paste();

        Assert.Equal(wires, WireCount(target));
        AssertPinsOnGrid(target.Objects, 5 * targetScale);
        var first = target.Objects.OfType<DeviceObject>().OrderBy(d => d.Y).First();
        Assert.Equal(targetScale, first.Scale, 9);
        Assert.Equal(80 * targetScale + offset, first.X, 6);
        Assert.Equal(40 * targetScale + offset, first.Y, 6);
    }
}
