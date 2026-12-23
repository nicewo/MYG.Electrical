using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;

namespace MYG.Electrical.Core.Rendering;

/// <summary>Pano yerleşim sayfası çizimi: siyah-beyaz, EPLAN pano yerleşimi gibi.</summary>
public sealed partial class SceneComposer
{
    /// <summary>
    /// Sayfanın pano ölçeği paydası (1:5 → 5). Yalnızca ölçek yazısı için kullanılır; ölçek 0 ise pano nesnesinin
    /// kendi gerçek/kağıt oranından hesaplanır.
    /// </summary>
    public double PanelScale { get; set; }

    private const uint PanelInk = DrawingStyles.Black;
    private static readonly StrokeStyle PanelOutline = new(PanelInk, 0.5);
    private static readonly StrokeStyle PanelBody = new(PanelInk, 0.35);
    private static readonly StrokeStyle PanelThin = new(PanelInk, 0.18);
    private static readonly StrokeStyle PanelDash = new(PanelInk, 0.18, true);

    private static string FormatMm(double mm) => mm.ToString("0.##", CultureInfo.InvariantCulture);

    private static double TextWidth(string text, double height, bool bold = false) =>
        text.Length * height * GeometryConstants.AverageCharWidthRatio * (bold ? 1.08 : 1);

    private void ComposePanelEnclosure(PanelEnclosureObject e, ISceneSink sink)
    {
        var b = e.Bounds;
        sink.DrawRectangle(b, PanelOutline);
        if (e.PlateInsetMm > 0)
        {
            sink.DrawRectangle(e.PlateBounds, PanelDash);
        }
        DrawPanelDimension(sink, new Point2D(b.Left, b.Top), new Point2D(b.Right, b.Top), -8, FormatMm(e.RealWidthMm), 10);
        DrawPanelDimension(sink, new Point2D(b.Left, b.Top), new Point2D(b.Left, b.Bottom), -8, FormatMm(e.RealHeightMm), 10);
        var scale = PanelScale > 0 ? PanelScale : e.PaperPerMm > 0 ? 1 / e.PaperPerMm : 1;
        var label = $"{e.Name} {FormatMm(e.RealWidthMm)}x{FormatMm(e.RealHeightMm)}x{FormatMm(e.DepthMm)} mm   Montaj plakası {FormatMm(e.PlateWidthMm)}x{FormatMm(e.PlateHeightMm)} mm   Ölçek 1:{FormatMm(scale)}";
        sink.DrawText(label, new Point2D(b.Left, b.Bottom + 6), 3, PanelInk, TextAlign.Left, true);
    }

    private static void ComposePanelLink(PanelLinkObject k, ISceneSink sink)
    {
        sink.DrawLine(k.Start, k.End, PanelDash);
        if (k.Count > 1)
        {
            var mid = new Point2D((k.X1 + k.X2) / 2, (k.Y1 + k.Y2) / 2);
            sink.DrawText(k.Count.ToString(CultureInfo.InvariantCulture), new Point2D(mid.X, mid.Y - 0.8), 2, PanelInk, TextAlign.Center);
        }
    }

    private static void ComposePanelRail(PanelRailObject r, ISceneSink sink)
    {
        var b = r.Bounds;
        sink.DrawRectangle(b, PanelBody);
        if (r.IsHorizontal)
        {
            sink.DrawLine(new Point2D(b.Left, b.Center.Y), new Point2D(b.Right, b.Center.Y), PanelDash);
        }
        else
        {
            sink.DrawLine(new Point2D(b.Center.X, b.Top), new Point2D(b.Center.X, b.Bottom), PanelDash);
        }
    }

    private static void ComposePanelDuct(PanelDuctObject d, ISceneSink sink)
    {
        var b = d.Bounds;
        sink.DrawRectangle(b, PanelBody);
        var shortSide = Math.Min(b.Width, b.Height);
        var longSide = Math.Max(b.Width, b.Height);
        var h = Math.Clamp(shortSide * 0.45, 1.2, 2.5);
        var text = d.SizeText;
        // Kanal yüzünde çapraz çizgi yerine iki ince çizgi (dişli kanal), yazı ortada
        if (d.IsHorizontal)
        {
            var q = shortSide / 4;
            sink.DrawLine(new Point2D(b.Left, b.Top + q), new Point2D(b.Right, b.Top + q), PanelThin);
            sink.DrawLine(new Point2D(b.Left, b.Bottom - q), new Point2D(b.Right, b.Bottom - q), PanelThin);
            if (TextWidth(text, h) + 2 < longSide)
            {
                sink.DrawText(text, b.Center, h, PanelInk, TextAlign.Center);
            }
        }
        else
        {
            var q = shortSide / 4;
            sink.DrawLine(new Point2D(b.Left + q, b.Top), new Point2D(b.Left + q, b.Bottom), PanelThin);
            sink.DrawLine(new Point2D(b.Right - q, b.Top), new Point2D(b.Right - q, b.Bottom), PanelThin);
            if (TextWidth(text, h) + 2 < longSide)
            {
                sink.DrawText(text, b.Center, h, PanelInk, TextAlign.Center, false, 270);
            }
        }
    }

    private static void ComposePanelDevice(PanelDeviceObject d, ISceneSink sink)
    {
        var b = d.Bounds;
        sink.DrawRectangle(b, PanelBody, DrawingStyles.White);
        var h1 = Math.Clamp(Math.Min(b.Width, b.Height) * 0.25, 1.4, 3);
        var reference = d.Reference;
        var fitsHorizontal = TextWidth(reference, h1, true) + 1 <= b.Width;
        if (fitsHorizontal)
        {
            sink.DrawText(reference, new Point2D(b.Center.X, b.Top + h1), h1, PanelInk, TextAlign.Center, true);
            var h2 = h1 * 0.7;
            if (d.Caption.Length > 0 && b.Height > h1 * 3.4)
            {
                var caption = Fit(d.Caption, h2, b.Width - 1);
                sink.DrawText(caption, new Point2D(b.Center.X, b.Top + h1 * 2.3), h2, PanelInk, TextAlign.Center);
            }
        }
        else if (TextWidth(reference, h1, true) + 1 <= b.Height)
        {
            sink.DrawText(reference, b.Center, h1, PanelInk, TextAlign.Center, true, 270);
        }
    }

    /// <summary>
    /// Kapak sayfasında cihazın deliği/kesimi: kesikli çizgi (gerçek ölçüde), merkez artısı, altında ölçü ("Ø22,3").
    /// Standart tahmin olan kesim gri, katalogdan girilen siyah.
    /// </summary>
    private void ComposeDoorCutout(PanelDeviceObject d, ISceneSink sink)
    {
        if (d.Mount != Devices.MountType.Door || Document is null)
        {
            return;
        }
        var page = Document.Pages.FirstOrDefault(p => p.Objects.Contains(d));
        if (page is null || !page.PanelFront)
        {
            return;
        }
        var cutout = Cabinet.DoorCutouts.OnPage(Document, page, out _).FirstOrDefault(c => c.Device == d);
        if (cutout is null)
        {
            return;
        }
        var k = cutout.Door.PaperPerMm;
        var center = d.Bounds.Center;
        var color = cutout.Standard ? DrawingStyles.MidGray : PanelInk;
        var stroke = new StrokeStyle(color, 0.18, Dashed: true);
        if (cutout.Shape == Devices.CutoutShape.Round)
        {
            sink.DrawEllipse(center, cutout.Width / 2 * k, cutout.Width / 2 * k, stroke);
        }
        else
        {
            sink.DrawRectangle(new Rect2D(center.X - cutout.Width / 2 * k, center.Y - cutout.Height / 2 * k, cutout.Width * k, cutout.Height * k), stroke);
        }
        var arm = Math.Min(d.Bounds.Width, d.Bounds.Height) * 0.12;
        var thin = new StrokeStyle(color, 0.13);
        sink.DrawLine(new(center.X - arm, center.Y), new(center.X + arm, center.Y), thin);
        sink.DrawLine(new(center.X, center.Y - arm), new(center.X, center.Y + arm), thin);
        var h = Math.Clamp(Math.Min(d.Bounds.Width, d.Bounds.Height) * 0.16, 1.1, 2.2);
        sink.DrawText(cutout.SizeText, new Point2D(center.X, d.Bounds.Bottom + h * 0.8), h, color, TextAlign.Center);
    }

    /// <summary>Montaj plakası sayfasında nesnenin vida/bağlantı delikleri: gerçek çapta küçük daire ve merkez artısı.</summary>
    private void ComposePlateHoles(DrawingObject owner, ISceneSink sink)
    {
        if (Document is null)
        {
            return;
        }
        var page = Document.Pages.FirstOrDefault(p => p.Objects.Contains(owner));
        if (page is null || page.PanelFront || !Cabinet.PanelGeometry.IsPanelPage(page))
        {
            return;
        }
        var holes = Cabinet.PlateDrilling.OnPage(Document, page, out _).Where(h => h.Owner == owner).ToList();
        if (holes.Count == 0)
        {
            return;
        }
        var k = holes[0].Enclosure.PaperPerMm;
        var plate = holes[0].Enclosure.PlateBounds;
        var stroke = new StrokeStyle(PanelInk, 0.15);
        foreach (var h in holes)
        {
            var c = new Point2D(plate.X + h.X * k, plate.Y + h.Y * k);
            var r = Math.Max(h.Diameter / 2 * k, 0.35);
            sink.DrawEllipse(c, r, r, stroke);
            sink.DrawLine(new(c.X - r * 1.6, c.Y), new(c.X + r * 1.6, c.Y), stroke);
            sink.DrawLine(new(c.X, c.Y - r * 1.6), new(c.X, c.Y + r * 1.6), stroke);
        }
    }

    /// <summary>Metin genişliğe sığmıyorsa sondan kırpar ve '…' ekler.</summary>
    private static string Fit(string text, double height, double width)
    {
        if (TextWidth(text, height) <= width)
        {
            return text;
        }
        var max = Math.Max(1, (int)(width / (height * GeometryConstants.AverageCharWidthRatio)) - 1);
        return text[..Math.Min(text.Length, max)] + "…";
    }

    /// <summary>
    /// Ölçü çizgisi: <paramref name="offset"/> ölçülen kenardan dik uzaklık (yatay ölçüde Y, düşeyde X; 0 = noktaların
    /// kendisi). Uzatma çizgileri yalnız kaydırılmışsa çizilir. Yazı yatayda üstte, düşeyde solda ve alttan yukarı okunur.
    /// </summary>
    private static void DrawPanelDimension(ISceneSink sink, Point2D a, Point2D b, double offset, string text, double extension = 0)
    {
        var horizontal = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
        Point2D p1, p2;
        if (horizontal)
        {
            p1 = new Point2D(a.X, a.Y + offset);
            p2 = new Point2D(b.X, a.Y + offset);
        }
        else
        {
            p1 = new Point2D(a.X + offset, a.Y);
            p2 = new Point2D(a.X + offset, b.Y);
        }
        if (offset != 0)
        {
            var sign = Math.Sign(offset);
            var reach = extension > 0 ? extension : Math.Abs(offset) + 2;
            if (horizontal)
            {
                sink.DrawLine(new Point2D(a.X, a.Y + sign * 1), new Point2D(a.X, a.Y + sign * reach), PanelThin);
                sink.DrawLine(new Point2D(b.X, b.Y + sign * 1), new Point2D(b.X, b.Y + sign * reach), PanelThin);
            }
            else
            {
                sink.DrawLine(new Point2D(a.X + sign * 1, a.Y), new Point2D(a.X + sign * reach, a.Y), PanelThin);
                sink.DrawLine(new Point2D(b.X + sign * 1, b.Y), new Point2D(b.X + sign * reach, b.Y), PanelThin);
            }
        }
        sink.DrawLine(p1, p2, PanelThin);
        const double tick = 1.2;
        foreach (var p in new[] { p1, p2 })
        {
            sink.DrawLine(new Point2D(p.X - tick, p.Y + tick), new Point2D(p.X + tick, p.Y - tick), PanelBody);
        }
        const double textHeight = 2.5;
        var mid = new Point2D((p1.X + p2.X) / 2, (p1.Y + p2.Y) / 2);
        if (horizontal)
        {
            sink.DrawText(text, new Point2D(mid.X, mid.Y - 1.8), textHeight, PanelInk, TextAlign.Center);
        }
        else
        {
            sink.DrawText(text, new Point2D(mid.X - 1.8, mid.Y), textHeight, PanelInk, TextAlign.Center, false, 270);
        }
    }
}
