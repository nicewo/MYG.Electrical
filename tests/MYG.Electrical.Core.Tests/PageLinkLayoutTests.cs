using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

public class PageLinkLayoutTests
{
    private static readonly string[] Refs = ["/5.9"];

    private static PageLinkObject Link(double rotation, PageLinkTextSide side = PageLinkTextSide.Auto) =>
        new() { X = 100, Y = 50, Rotation = rotation, Name = "L1-A", TextSide = side };

    private static Rect2D Block(PageLinkObject link, bool eplan)
    {
        var texts = PageLinkLayout.Texts(link, Refs, new TextSettings(), eplan);
        return Rect2D.FromPoints(
            new Point2D(texts.Min(t => t.Bounds.Left), texts.Min(t => t.Bounds.Top)),
            new Point2D(texts.Max(t => t.Bounds.Right), texts.Max(t => t.Bounds.Bottom)));
    }

    private static bool Overlaps(Rect2D a, Rect2D b) =>
        a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    /// <summary>Pinden kablo yönünde uzanan ince şerit.</summary>
    private static Rect2D Wire(PageLinkObject link)
    {
        var a = link.Anchor;
        var (dx, dy) = link.Direction switch
        {
            PinDirection.Left => (-40.0, 0.0),
            PinDirection.Right => (40.0, 0.0),
            PinDirection.Up => (0.0, -40.0),
            _ => (0.0, 40.0),
        };
        return Rect2D.FromPoints(
            new Point2D(Math.Min(a.X, a.X + dx) - 0.1, Math.Min(a.Y, a.Y + dy) - 0.1),
            new Point2D(Math.Max(a.X, a.X + dx) + 0.1, Math.Max(a.Y, a.Y + dy) + 0.1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Auto_TextIsOppositeTheWire(bool eplan)
    {
        var incoming = Link(0);
        Assert.Equal(PageLinkLayout.ArrowBounds(incoming, eplan).Right + 1.5, Block(incoming, eplan).Left, 6);

        var outgoing = Link(180);
        Assert.Equal(PageLinkLayout.ArrowBounds(outgoing, eplan).Left - 1.5, Block(outgoing, eplan).Right, 6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnySideAndRotation_TextClearsArrowAndWire(bool eplan)
    {
        foreach (var rotation in new double[] { 0, 90, 180, 270 })
        {
            foreach (var side in Enum.GetValues<PageLinkTextSide>())
            {
                // Dikey kabloda Auto bugünkü yerinde kalır (ayrı testte)
                if (side == PageLinkTextSide.Auto && rotation is 90 or 270)
                {
                    continue;
                }
                var link = Link(rotation, side);
                var block = Block(link, eplan);
                Assert.False(Overlaps(block, PageLinkLayout.ArrowBounds(link, eplan)), $"ok: {rotation} {side}");
                Assert.False(Overlaps(block, Wire(link)), $"kablo: {rotation} {side}");
            }
        }
    }

    [Fact]
    public void ManualSides_PlaceTextOnThatSide()
    {
        var arrow = PageLinkLayout.ArrowBounds(Link(0), true);
        Assert.True(Block(Link(0, PageLinkTextSide.Right), true).Left > arrow.Right);
        Assert.True(Block(Link(0, PageLinkTextSide.Left), true).Right < arrow.Left);
        Assert.True(Block(Link(0, PageLinkTextSide.Above), true).Bottom < arrow.Top);
        Assert.True(Block(Link(0, PageLinkTextSide.Below), true).Top > arrow.Bottom);
    }

    [Theory]
    [InlineData(90, 55.5)]
    [InlineData(270, 44.5)]
    public void Auto_VerticalWireKeepsPreviousPosition(double rotation, double y)
    {
        var name = PageLinkLayout.Texts(Link(rotation), Refs, new TextSettings(), true)[0];
        Assert.Equal(101.5, name.Position.X, 6);
        Assert.Equal(y, name.Position.Y, 6);
    }

    [Theory]
    [InlineData(0, PageLinkTextSide.Auto)]
    [InlineData(180, PageLinkTextSide.Auto)]
    [InlineData(0, PageLinkTextSide.Right)]
    [InlineData(0, PageLinkTextSide.Left)]
    [InlineData(0, PageLinkTextSide.Above)]
    [InlineData(0, PageLinkTextSide.Below)]
    public void Bounds_CoverNameText(double rotation, PageLinkTextSide side)
    {
        var link = Link(rotation, side);
        var bounds = ObjectBounds.ConnectorBounds(link).Inflate(1e-6);
        foreach (var eplan in new[] { false, true })
        {
            var name = PageLinkLayout.Texts(link, [], new TextSettings(), eplan)[0].Bounds;
            Assert.True(bounds.Contains(name), $"{rotation} {side} {eplan}");
        }
    }

    [Fact]
    public void TextSideChange_IsUndone()
    {
        var doc = ProjectDocument.CreateNew("Test");
        var link = Link(0);
        doc.Pages[0].Objects.Add(link);
        var s = new EditorSession(doc, BuiltInSymbolLibrary.Instance);

        s.SetProperty(link, "Yazı yeri", () => link.TextSide, x => link.TextSide = x, PageLinkTextSide.Above);
        Assert.Equal(PageLinkTextSide.Above, link.TextSide);
        s.Undo();
        Assert.Equal(PageLinkTextSide.Auto, link.TextSide);
    }

    [Fact]
    public void Clone_KeepsTextSide()
    {
        var clone = (PageLinkObject)Link(0, PageLinkTextSide.Below).CloneWithNewId();
        Assert.Equal(PageLinkTextSide.Below, clone.TextSide);
    }
}
