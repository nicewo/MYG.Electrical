using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;

namespace MYG.Electrical.Core.Tests;

public class EplanTitleBlockTests
{
    private const string Long = "2 KANAT YANA AÇILIR GARAJ KAPISI + AYDINLATMA, ESP32 KONTROL KARTI";

    [Theory]
    [InlineData(PageFormat.A3)]
    [InlineData(PageFormat.A4)]
    public void Long_description_wraps_inside_its_cell(PageFormat format)
    {
        var (lines, left, right) = Description(format, Long);

        Assert.True(lines.Count > 1);
        Assert.Equal(Long, string.Join(' ', lines.Select(l => l.Text)));
        Assert.All(lines, l => Assert.True(left + EplanFrame.TextWidth(l.Text, l.Height) <= right));
    }

    [Theory]
    [InlineData(PageFormat.A3)]
    [InlineData(PageFormat.A4)]
    public void Long_word_without_spaces_does_not_overflow(PageFormat format)
    {
        var (lines, left, right) = Description(format, new string('W', 300));

        Assert.EndsWith("…", lines[^1].Text);
        Assert.All(lines, l => Assert.True(left + EplanFrame.TextWidth(l.Text, l.Height) <= right));
    }

    [Fact]
    public void Short_description_stays_on_one_line_at_the_usual_place()
    {
        var (lines, _, _) = Description(PageFormat.A3, "GARAJ KAPISI");

        var line = Assert.Single(lines);
        Assert.Equal(2.5, line.Height);
        var page = Page.Create("S", PageType.Schematic);
        var tb = PageLayout.TitleBlock(page, FrameStyle.Eplan);
        Assert.Equal(tb.Top + tb.Height / 4 * 2.5, line.Position.Y, 6);
    }

    [Fact]
    public void A4_people_labels_are_not_truncated()
    {
        var doc = ProjectDocument.CreateNew("Proje");
        var sink = new Sink();

        PageFrameComposer.Compose(doc, doc.Pages[^1], sink);

        var texts = sink.Texts.Select(t => t.Text).ToList();
        Assert.All(new[] { "Tarih", "Düzenleyen", "Kontrol eden", "Orijin" }, label => Assert.Contains(label, texts));
    }

    // Açıklama hücresinin satırları ve hücrenin sol (yazı başlangıcı) / sağ sınırı
    private static (List<(string Text, Point2D Position, double Height)> Lines, double Left, double Right) Description(
        PageFormat format, string text)
    {
        var doc = ProjectDocument.CreateNew("Proje");
        doc.Project.Description = text;
        doc.Project.Company = "MYG";
        var page = Page.Create("S", PageType.Schematic, format);
        doc.Pages.Add(page);

        var sink = new Sink();
        PageFrameComposer.Compose(doc, page, sink);

        var tb = PageLayout.TitleBlock(page, FrameStyle.Eplan);
        var k = tb.Width / 297.0;
        var left = tb.Left + 70.6 * k + 0.8;
        var right = tb.Left + 130.2 * k;
        var lines = sink.Texts
            .Where(t => Math.Abs(t.Position.X - left) < 0.01 && t.Position.Y > tb.Top && t.Position.Y < tb.Top + tb.Height * 0.75)
            .ToList();
        return (lines, left, right);
    }

    private sealed class Sink : ISceneSink
    {
        public List<(string Text, Point2D Position, double Height)> Texts { get; } = [];
        public void DrawText(string text, Point2D position, double height, uint color, TextAlign align = TextAlign.Left, bool bold = false) =>
            Texts.Add((text, position, height));
        public void DrawLine(Point2D a, Point2D b, StrokeStyle stroke) { }
        public void DrawRectangle(Rect2D rect, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawEllipse(Point2D center, double radiusX, double radiusY, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawArc(Point2D center, double radius, double startAngle, double sweepAngle, StrokeStyle stroke) { }
        public void DrawPolygon(IReadOnlyList<Point2D> points, bool closed, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawImage(string path, Rect2D rect) { }
        public bool DrawImageData(string id, byte[] data, Rect2D rect) => true;
    }
}
