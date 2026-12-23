using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Rendering;
using PdfSharp.Drawing;
using Serilog;

namespace MYG.Electrical.Infrastructure.Pdf;

/// <summary>Sahne şekillerini PDFsharp XGraphics üzerine vektörel olarak çizer. Koordinatlar mm.</summary>
internal sealed partial class PdfSceneSink(XGraphics gfx, ILogger logger, string? fontFamily = null) : ISceneSink
{
    /// <summary>Çapraz referans yazısı: "/12.4" → sayfa 12 (proje sırası).</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"/(\d{1,4})\.\d{1,2}")]
    private static partial System.Text.RegularExpressions.Regex CrossReference();

    /// <summary>
    /// Çizilen çapraz referans yazılarının sayfa üzerindeki yeri (punto, sol üst köken) ve hedef sayfa numarası.
    /// PDF'te tıklanabilir bağlantı olur: sahada tablette /5.3'e dokununca 5. sayfa açılır.
    /// </summary>
    public List<(XRect Rect, int TargetPage)> Links { get; } = [];

    private static readonly double[] DashPattern = [4, 3];
    private readonly Dictionary<(double Size, bool Bold), XFont> _fonts = [];
    private readonly Dictionary<string, XImage> _images = [];

    public void DrawLine(Point2D a, Point2D b, StrokeStyle stroke) =>
        gfx.DrawLine(Pen(stroke), a.X, a.Y, b.X, b.Y);

    public void DrawRectangle(Rect2D rect, StrokeStyle? stroke, uint? fill = null)
    {
        var pen = stroke is { } s ? Pen(s) : null;
        var brush = fill is { } f ? new XSolidBrush(Color(f)) : null;
        if (pen is null && brush is null)
        {
            return;
        }
        gfx.DrawRectangle(pen, brush, rect.X, rect.Y, rect.Width, rect.Height);
    }

    public void DrawEllipse(Point2D center, double radiusX, double radiusY, StrokeStyle? stroke, uint? fill = null)
    {
        var pen = stroke is { } s ? Pen(s) : null;
        var brush = fill is { } f ? new XSolidBrush(Color(f)) : null;
        if (pen is null && brush is null)
        {
            return;
        }
        gfx.DrawEllipse(pen, brush, center.X - radiusX, center.Y - radiusY, 2 * radiusX, 2 * radiusY);
    }

    public void DrawArc(Point2D center, double radius, double startAngle, double sweepAngle, StrokeStyle stroke) =>
        gfx.DrawArc(Pen(stroke), center.X - radius, center.Y - radius, 2 * radius, 2 * radius, startAngle, sweepAngle);

    public void DrawPolygon(IReadOnlyList<Point2D> points, bool closed, StrokeStyle? stroke, uint? fill = null)
    {
        if (points.Count < 2)
        {
            return;
        }
        var pts = points.Select(p => new XPoint(p.X, p.Y)).ToArray();
        var pen = stroke is { } s ? Pen(s) : null;
        if (closed || fill is not null)
        {
            var brush = fill is { } f ? new XSolidBrush(Color(f)) : null;
            if (pen is null && brush is null)
            {
                return;
            }
            gfx.DrawPolygon(pen, brush, pts, XFillMode.Winding);
        }
        else if (pen is not null)
        {
            gfx.DrawLines(pen, pts);
        }
    }

    public void DrawText(string text, Point2D position, double height, uint color, TextAlign align = TextAlign.Left, bool bold = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        if (text.Contains('\n', StringComparison.Ordinal))
        {
            var lines = text.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n');
            var top = position.Y - (lines.Length - 1) * height * TextLines.Spacing / 2;
            for (var i = 0; i < lines.Length; i++)
            {
                DrawText(lines[i], new Point2D(position.X, top + i * height * TextLines.Spacing), height, color, align, bold);
            }
            return;
        }
        var format = align switch
        {
            TextAlign.Center => XStringFormats.Center,
            TextAlign.Right => XStringFormats.CenterRight,
            _ => XStringFormats.CenterLeft,
        };
        var font = Font(height, bold);
        gfx.DrawString(text, font, new XSolidBrush(Color(color)), new XPoint(position.X, position.Y), format);
        if (text.Contains('/', StringComparison.Ordinal))
        {
            CollectLinks(text, font, position, height, align);
        }
    }

    private void CollectLinks(string text, XFont font, Point2D position, double height, TextAlign align)
    {
        var matches = CrossReference().Matches(text);
        if (matches.Count == 0)
        {
            return;
        }
        var total = gfx.MeasureString(text, font).Width;
        var left = align switch
        {
            TextAlign.Center => position.X - total / 2,
            TextAlign.Right => position.X - total,
            _ => position.X,
        };
        var m = gfx.Transform;
        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            var x0 = left + gfx.MeasureString(text[..match.Index], font).Width;
            var x1 = x0 + gfx.MeasureString(match.Value, font).Width;
            var y0 = position.Y - height * 0.6;
            var y1 = position.Y + height * 0.6;
            // Dönmüş yazıda da doğru olsun: dört köşeyi dönüştürüp kapsayan dikdörtgen
            var corners = new[] { new XPoint(x0, y0), new XPoint(x1, y0), new XPoint(x0, y1), new XPoint(x1, y1) }.Select(m.Transform).ToList();
            var rect = new XRect(new XPoint(corners.Min(c => c.X), corners.Min(c => c.Y)), new XPoint(corners.Max(c => c.X), corners.Max(c => c.Y)));
            Links.Add((rect, int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)));
        }
    }

    public void DrawText(string text, Point2D position, double height, uint color, TextAlign align, bool bold, double rotation)
    {
        var angle = TextRotation.Normalize(rotation);
        if (angle == 0)
        {
            DrawText(text, position, height, color, align, bold);
            return;
        }
        var state = gfx.Save();
        gfx.RotateAtTransform(angle, new XPoint(position.X, position.Y));
        DrawText(text, position, height, color, align, bold);
        gfx.Restore(state);
    }

    public void DrawImage(string path, Rect2D rect)
    {
        if (!File.Exists(path))
        {
            logger.Warning("Logo dosyası bulunamadı: {Path}", path);
            return;
        }
        try
        {
            using var image = XImage.FromFile(path);
            // En-boy oranını koruyarak dikdörtgene sığdır
            var ratio = Math.Min(rect.Width / image.PointWidth, rect.Height / image.PointHeight);
            var w = image.PointWidth * ratio;
            var h = image.PointHeight * ratio;
            gfx.DrawImage(image, rect.X + (rect.Width - w) / 2, rect.Y + (rect.Height - h) / 2, w, h);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or NotSupportedException or ArgumentException)
        {
            logger.Warning(ex, "Logo PDF'e eklenemedi: {Path}", path);
        }
    }

    public bool DrawImageData(string cacheKey, byte[] data, Rect2D rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return true;
        }
        try
        {
            if (!_images.TryGetValue(cacheKey, out var image))
            {
                // PDFsharp akışı belge kaydedilene kadar okuyabilir: akış açık bırakılır, belge ile birlikte atılır.
                image = XImage.FromStream(new MemoryStream(data, writable: false));
                _images[cacheKey] = image;
            }
            gfx.DrawImage(image, rect.X, rect.Y, rect.Width, rect.Height);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or NotSupportedException or ArgumentException)
        {
            logger.Warning(ex, "Resim PDF'e eklenemedi: {Resource}", cacheKey);
            return false;
        }
    }

    private XFont Font(double height, bool bold)
    {
        var key = (Math.Round(height, 3), bold);
        if (!_fonts.TryGetValue(key, out var font))
        {
            font = new XFont(PdfFontResolver.FamilyFor(fontFamily), height, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
            _fonts[key] = font;
        }
        return font;
    }

    private static XPen Pen(StrokeStyle s)
    {
        var pen = new XPen(Color(s.Color), s.Thickness)
        {
            // Kalın çizgi (kapaktaki bantlar) EPLAN'daki gibi düz uçlu; ince çizgiler yuvarlak uçlu birleşir
            LineCap = s.Thickness >= 1 ? XLineCap.Flat : XLineCap.Round,
            LineJoin = XLineJoin.Round,
        };
        if (s.Dashed)
        {
            // Ekranla aynı desen: çizgi kalınlığının 4 katı dolu, 3 katı boş
            pen.DashPattern = DashPattern;
        }
        return pen;
    }

    private static XColor Color(uint argb) =>
        XColor.FromArgb((int)(argb >> 24), (int)((argb >> 16) & 0xFF), (int)((argb >> 8) & 0xFF), (int)(argb & 0xFF));
}
