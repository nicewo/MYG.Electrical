using System.Text.Json;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Editing;

/// <summary>
/// Yeniden yerleştirme sonucu. <see cref="Objects"/> kimlikleri korunmuş yeni nesne durumlarıdır (sayfadakiler
/// değişmez; geri alma eski listeye dönmektir).
/// </summary>
public sealed record PageRefitResult(IReadOnlyList<DrawingObject> Objects, double Scale, bool Fits);

/// <summary>
/// Bir sayfanın çizimini başka kağıt boyuna yerleştirir. Şema sayfası: taşı → boşlukları daralt → oranlı küçült.
/// Kapak: her şey tek oranla ölçeklenir. Pano sayfası: yalnız taşı veya oranlı küçült.
/// </summary>
public static class PageRefit
{
    /// <summary>Daraltmada bir boşluğun inebileceği en küçük değer (mm).</summary>
    public const double MinGapMm = 10.0;

    private const double Epsilon = 1e-6;

    public static PageRefitResult Refit(Page page, PageFormat format, PageOrientation orientation, FrameStyle frame,
        ISymbolCatalog catalog, double grid = GeometryConstants.DefaultGridSpacingMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(grid);
        var target = Page.Create(page.Name, page.Type, format, orientation);
        var area = PageLayout.DrawingArea(target, frame);
        if (page.Objects.Count == 0)
        {
            return new([], 1, true);
        }

        if (page.Type == PageType.Cover)
        {
            // Eski çizim alanı yeni alana eşlenir; alan dışına taşan içerik de hesaba katılır.
            var source = PageLayout.DrawingArea(page, frame).Union(Bounds(page.Objects, catalog));
            var ratio = Math.Min(area.Width / source.Width, area.Height / source.Height);
            var center = new Point2D((source.Left + source.Right) / 2, (source.Top + source.Bottom) / 2);
            return Scaled(page.Objects, ratio, center, area, catalog);
        }

        var moved = Clone(page.Objects);
        if (TryMoveInside(moved, area, catalog, grid))
        {
            return new(moved, 1, true);
        }

        IReadOnlyList<DrawingObject> basis = page.Objects;
        if (page.Type == PageType.Schematic)
        {
            var compressed = Clone(page.Objects);
            Compress(compressed, area, catalog, grid);
            if (Connections(compressed).SetEquals(Connections(page.Objects)))
            {
                basis = compressed;
                var placed = Clone(compressed);
                if (TryMoveInside(placed, area, catalog, grid))
                {
                    return new(placed, 1, true);
                }
            }
        }

        var bounds = Bounds(basis, catalog);
        var k = Math.Min(1, Math.Min(area.Width / bounds.Width, area.Height / bounds.Height));
        return Scaled(basis, k, null, area, catalog);
    }

    /// <summary>
    /// Tek oranla ölçekler (grid'e yuvarlamadan). <paramref name="sourceCenter"/> verilmezse ölçeklenen içerik
    /// alana ortalanır. Ölçeklenmeyen parçalar (bağlantı işareti, kablo etiketi) taşarsa oran biraz daha küçülür.
    /// </summary>
    private static PageRefitResult Scaled(IReadOnlyList<DrawingObject> source, double k, Point2D? sourceCenter, Rect2D area,
        ISymbolCatalog catalog)
    {
        for (var attempt = 0; ; attempt++)
        {
            var objects = Clone(source);
            foreach (var o in objects)
            {
                ScaleAboutOrigin(o, k);
            }
            var b = Bounds(objects, catalog);
            var from = sourceCenter is { } c
                ? new Point2D(c.X * k, c.Y * k)
                : new Point2D((b.Left + b.Right) / 2, (b.Top + b.Bottom) / 2);
            var dx = (area.Left + area.Right) / 2 - from.X;
            var dy = (area.Top + area.Bottom) / 2 - from.Y;
            foreach (var o in objects)
            {
                o.Move(dx, dy);
            }
            var fits = Inside(Bounds(objects, catalog), area);
            if (fits || attempt >= 30)
            {
                return new(objects, k, fits);
            }
            k *= Math.Min(0.99, Math.Min(area.Width / b.Width, area.Height / b.Height));
        }
    }

    private static List<DrawingObject> Clone(IReadOnlyList<DrawingObject> objects) =>
        objects.Select(o => JsonSerializer.Deserialize<DrawingObject>(JsonSerializer.Serialize(o))!).ToList();

    private static Rect2D Bounds(IReadOnlyList<DrawingObject> objects, ISymbolCatalog catalog) =>
        objects.Select(o => ObjectBounds.Get(o, catalog)).Aggregate((a, b) => a.Union(b));

    private static bool Inside(Rect2D r, Rect2D area) =>
        r.Left >= area.Left - Epsilon && r.Top >= area.Top - Epsilon && r.Right <= area.Right + Epsilon && r.Bottom <= area.Bottom + Epsilon;

    private static bool TryMoveInside(List<DrawingObject> objects, Rect2D area, ISymbolCatalog catalog, double grid)
    {
        var b = Bounds(objects, catalog);
        var dx = Nudge(b.Left, b.Right, area.Left, area.Right, grid);
        var dy = Nudge(b.Top, b.Bottom, area.Top, area.Bottom, grid);
        if (!Inside(new Rect2D(b.Left + dx, b.Top + dy, b.Width, b.Height), area))
        {
            return false;
        }
        foreach (var o in objects)
        {
            o.Move(dx, dy);
        }
        return true;
    }

    private static double Nudge(double low, double high, double areaLow, double areaHigh, double grid)
    {
        if (low < areaLow - Epsilon)
        {
            return Math.Ceiling((areaLow - low) / grid - Epsilon) * grid;
        }
        return high > areaHigh + Epsilon ? -Math.Ceiling((high - areaHigh) / grid - Epsilon) * grid : 0;
    }

    private static HashSet<(PinRef, PinRef)> Connections(IReadOnlyList<DrawingObject> objects) =>
        new AutoWireEngine().Compute(objects).Select(w => (w.From, w.To)).ToHashSet();

    /// <summary>Dolu aralıklar katı kalır; aradaki boşluklar grid adımlarıyla, yalnız gerektiği kadar daraltılır.</summary>
    private static void Compress(List<DrawingObject> objects, Rect2D area, ISymbolCatalog catalog, double grid)
    {
        var xs = new List<(double Low, double High)>();
        var ys = new List<(double Low, double High)>();
        void Point(Point2D p)
        {
            xs.Add((p.X, p.X));
            ys.Add((p.Y, p.Y));
        }
        void Solid(Rect2D r)
        {
            xs.Add((r.Left, r.Right));
            ys.Add((r.Top, r.Bottom));
        }

        var rigid = new Dictionary<DrawingObject, Rect2D>();
        foreach (var o in objects)
        {
            var b = ObjectBounds.Get(o, catalog);
            switch (o)
            {
                case LineObject l:
                    Point(l.Start);
                    Point(l.End);
                    break;
                case PanelDimensionObject d:
                    Point(d.Start);
                    Point(d.End);
                    break;
                case PanelLinkObject k:
                    Point(k.Start);
                    Point(k.End);
                    break;
                case RectangleObject r:
                    Point(new(r.Bounds.Left, r.Bounds.Top));
                    Point(new(r.Bounds.Right, r.Bounds.Bottom));
                    break;
                case CableObject c:
                    // Bitiş ucu etiketiyle birlikte katıdır (etiket ölçüleri ObjectBounds ile aynı).
                    var right = c.End.X >= c.Start.X;
                    Point(c.Start);
                    Solid(new Rect2D(right ? c.End.X : c.End.X - 31, c.End.Y - 3, 31, 7));
                    break;
                default:
                    rigid[o] = b;
                    Solid(b);
                    break;
            }
        }

        var all = Bounds(objects, catalog);
        var shiftX = Shift(xs, all.Width - (area.Width - grid), grid);
        var shiftY = Shift(ys, all.Height - (area.Height - grid), grid);
        double X(double x) => x - shiftX(x);
        double Y(double y) => y - shiftY(y);

        foreach (var o in objects)
        {
            switch (o)
            {
                case LineObject l:
                    (l.X1, l.Y1, l.X2, l.Y2) = (X(l.X1), Y(l.Y1), X(l.X2), Y(l.Y2));
                    break;
                case CableObject c:
                    (c.X1, c.Y1, c.X2, c.Y2) = (X(c.X1), Y(c.Y1), X(c.X2), Y(c.Y2));
                    break;
                case PanelDimensionObject d:
                    (d.X1, d.Y1, d.X2, d.Y2) = (X(d.X1), Y(d.Y1), X(d.X2), Y(d.Y2));
                    break;
                case PanelLinkObject k:
                    (k.X1, k.Y1, k.X2, k.Y2) = (X(k.X1), Y(k.Y1), X(k.X2), Y(k.Y2));
                    break;
                case RectangleObject r:
                    var b = r.Bounds;
                    (r.X, r.Y, r.Width, r.Height) = (X(b.Left), Y(b.Top), X(b.Right) - X(b.Left), Y(b.Bottom) - Y(b.Top));
                    break;
                default:
                    o.Move(-shiftX(rigid[o].Left), -shiftY(rigid[o].Top));
                    break;
            }
        }
    }

    /// <summary>Bir eksende koordinat → geri kayma miktarı (grid katı) fonksiyonu.</summary>
    private static Func<double, double> Shift(List<(double Low, double High)> intervals, double excess, double grid)
    {
        // Birleşik aralıklar arasındaki boşluklar.
        var gaps = new List<(double End, double Length)>();
        var reach = double.NaN;
        foreach (var (low, high) in intervals.OrderBy(i => i.Low))
        {
            if (low > reach)
            {
                gaps.Add((low, low - reach));
            }
            reach = double.IsNaN(reach) ? high : Math.Max(reach, high);
        }

        // Her adımda kalan en büyük boşluktan bir grid alınır.
        var steps = new int[gaps.Count];
        for (; excess > Epsilon; excess -= grid)
        {
            var best = -1;
            var bestLength = MinGapMm + grid - Epsilon;
            for (var i = 0; i < gaps.Count; i++)
            {
                var length = gaps[i].Length - steps[i] * grid;
                if (length >= bestLength)
                {
                    (best, bestLength) = (i, length);
                }
            }
            if (best < 0)
            {
                break;
            }
            steps[best]++;
        }

        return v => gaps.Select((g, i) => g.End <= v + Epsilon ? steps[i] * grid : 0).Sum();
    }

    private static void ScaleAboutOrigin(DrawingObject obj, double k)
    {
        switch (obj)
        {
            case SymbolObject s:
                (s.X, s.Y, s.Scale) = (s.X * k, s.Y * k, s.Scale * k);
                if (s is DeviceObject d)
                {
                    (d.LabelOffsetX, d.LabelOffsetY) = (d.LabelOffsetX * k, d.LabelOffsetY * k);
                }
                break;
            case LineObject l:
                (l.X1, l.Y1, l.X2, l.Y2) = (l.X1 * k, l.Y1 * k, l.X2 * k, l.Y2 * k);
                break;
            case CableObject c:
                (c.X1, c.Y1, c.X2, c.Y2) = (c.X1 * k, c.Y1 * k, c.X2 * k, c.Y2 * k);
                break;
            case RectangleObject r:
                (r.X, r.Y, r.Width, r.Height) = (r.X * k, r.Y * k, r.Width * k, r.Height * k);
                break;
            case ImageObject i:
                (i.X, i.Y, i.Width, i.Height) = (i.X * k, i.Y * k, i.Width * k, i.Height * k);
                break;
            case TextObject t:
                (t.X, t.Y, t.Height) = (t.X * k, t.Y * k, t.Height * k);
                break;
            case FieldObject f:
                (f.X, f.Y, f.Height) = (f.X * k, f.Y * k, f.Height * k);
                break;
            case JunctionObject j:
                (j.X, j.Y, j.Size) = (j.X * k, j.Y * k, j.Size * k);
                break;
            case SinglePinObject p:
                (p.X, p.Y) = (p.X * k, p.Y * k);
                if (p is DevicePinObject pin)
                {
                    (pin.NameHeight, pin.NameOffsetX, pin.NameOffsetY) = (pin.NameHeight * k, pin.NameOffsetX * k, pin.NameOffsetY * k);
                    (pin.DescriptionHeight, pin.DescriptionOffsetX, pin.DescriptionOffsetY) =
                        (pin.DescriptionHeight * k, pin.DescriptionOffsetX * k, pin.DescriptionOffsetY * k);
                }
                break;
            case PanelBox b:
                (b.X, b.Y, b.Width, b.Height) = (b.X * k, b.Y * k, b.Width * k, b.Height * k);
                break;
            case PanelDimensionObject m:
                (m.X1, m.Y1, m.X2, m.Y2) = (m.X1 * k, m.Y1 * k, m.X2 * k, m.Y2 * k);
                break;
            case PanelLinkObject n:
                (n.X1, n.Y1, n.X2, n.Y2) = (n.X1 * k, n.Y1 * k, n.X2 * k, n.Y2 * k);
                break;
        }
    }
}
