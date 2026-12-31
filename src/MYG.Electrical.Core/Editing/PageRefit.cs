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

    /// <summary><see cref="MinGapMm"/> yetmezse şemada inilebilen boşluk (mm).</summary>
    public const double TightGapMm = 5.0;

    private const int MinScaleTenths = 3;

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

        if (page.Type == PageType.Schematic)
        {
            return RefitSchematic(page, area, catalog, grid);
        }

        var moved = Clone(page.Objects);
        if (TryMoveInside(moved, area, catalog, grid))
        {
            return new(moved, 1, true);
        }

        var bounds = Bounds(page.Objects, catalog);
        var k = Math.Min(1, Math.Min(area.Width / bounds.Width, area.Height / bounds.Height));
        return Scaled(page.Objects, k, null, area, catalog);
    }

    /// <summary>
    /// Bir nesne grubunu (ör. yapıştırılan) <paramref name="ratio"/> oranıyla ölçekleyip <paramref name="step"/>
    /// ızgarasına oturtur; aradaki bağlantılar korunur.
    /// </summary>
    public static List<DrawingObject> Rescale(List<DrawingObject> objects, double ratio, double step)
    {
        foreach (var o in objects)
        {
            ScaleAboutOrigin(o, ratio);
        }
        return Align(objects, step);
    }

    /// <summary>
    /// Şema: (önce ölçek 1'e açılır) taşı → boşlukları 10 mm'ye → 5 mm'ye daralt → 0.9 ... 0.3 oranlarından sığan
    /// en büyüğüyle küçült. Küçültülen nesneler <c>grid * oran</c> katlarına oturur.
    /// </summary>
    private static PageRefitResult RefitSchematic(Page page, Rect2D area, ISymbolCatalog catalog, double grid)
    {
        IReadOnlyList<DrawingObject> source = page.Objects;
        var current = CurrentScale(page);
        if (current < 1 - Epsilon)
        {
            var restored = Clone(page.Objects);
            foreach (var o in restored)
            {
                ScaleAboutOrigin(o, 1 / current);
            }
            source = Align(restored, grid);
        }

        var moved = Clone(source);
        if (TryMoveInside(moved, area, catalog, grid))
        {
            return new(moved, 1, true);
        }

        var basis = source;
        var connections = Connections(source);
        foreach (var minGap in (double[])[MinGapMm, TightGapMm])
        {
            var compressed = Clone(source);
            Compress(compressed, area, catalog, grid, minGap);
            if (!Connections(compressed).SetEquals(connections))
            {
                continue;
            }
            basis = compressed;
            var placed = Clone(compressed);
            if (TryMoveInside(placed, area, catalog, grid))
            {
                return new(placed, 1, true);
            }
        }

        for (var tenths = 9; ; tenths--)
        {
            var k = tenths / 10.0;
            var step = grid * k;
            var objects = Clone(basis);
            foreach (var o in objects)
            {
                ScaleAboutOrigin(o, k);
            }
            objects = Align(objects, step);
            var b = Bounds(objects, catalog);
            var dx = Math.Round(((area.Left + area.Right) - (b.Left + b.Right)) / 2 / step) * step;
            var dy = Math.Round(((area.Top + area.Bottom) - (b.Top + b.Bottom)) / 2 / step) * step;
            foreach (var o in objects)
            {
                o.Move(dx, dy);
            }
            var fits = TryMoveInside(objects, area, catalog, step);
            if (fits || tenths <= MinScaleTenths)
            {
                // Taşımadan kalan kayan nokta artığı temizlenir.
                objects.ForEach(o => Snap(o, step, residueOnly: true));
                return new(objects, k, fits);
            }
        }
    }

    /// <summary>Sayfanın çizim oranı. Alanı olmayan eski dosyada bütün cihazların ortak küçük ölçeğidir.</summary>
    private static double CurrentScale(Page page)
    {
        if (page.DrawingScale < 1 - Epsilon)
        {
            return page.DrawingScale;
        }
        var scales = page.Objects.OfType<DeviceObject>().Select(d => d.Scale).ToList();
        return scales.Count > 0 && scales[0] > 0 && scales[0] < 1 - Epsilon && scales.All(s => Math.Abs(s - scales[0]) < Epsilon)
            ? scales[0]
            : 1;
    }

    /// <summary>
    /// Nesneleri <paramref name="step"/> ızgarasına oturtur. Önce hepsi birlikte, sembollerin çoğu ızgaraya gelecek
    /// kadar kaydırılır; sonra her nesne tek tek oturtulur. Tek tek oturtma bağlantıları değiştirecekse (ör. ızgara
    /// dışı pinli sembol) yalnız ortak kaydırma uygulanır.
    /// </summary>
    private static List<DrawingObject> Align(List<DrawingObject> objects, double step)
    {
        double Offset(double v) => Math.Round(v - Math.Round(v / step) * step, 6);
        var common = objects.OfType<SymbolObject>()
            .GroupBy(s => (X: Offset(s.X), Y: Offset(s.Y)))
            .OrderByDescending(g => g.Count())
            .FirstOrDefault()?.Key ?? default;
        foreach (var o in objects)
        {
            o.Move(-common.X, -common.Y);
            Snap(o, step, residueOnly: true);
        }

        var snapped = Clone(objects);
        snapped.ForEach(o => Snap(o, step));
        return Connections(snapped).SetEquals(Connections(objects)) ? snapped : objects;
    }

    /// <summary>
    /// Konum koordinatlarını <paramref name="step"/> katına oturtur (<paramref name="residueOnly"/>: yalnız zaten
    /// katında olanların kayan nokta artığını temizler); boyutlar yalnız yuvarlanır.
    /// </summary>
    private static void Snap(DrawingObject obj, double step, bool residueOnly = false)
    {
        static double Clean(double v) => Math.Round(v, 6);
        double P(double v)
        {
            var n = Math.Round(v / step, 6);
            var whole = Math.Round(n, MidpointRounding.AwayFromZero);
            return Clean(residueOnly && Math.Abs(n - whole) > 1e-4 ? v : whole * step);
        }

        switch (obj)
        {
            case SymbolObject s:
                (s.X, s.Y, s.Scale) = (P(s.X), P(s.Y), Clean(s.Scale));
                break;
            case LineObject l:
                (l.X1, l.Y1, l.X2, l.Y2) = (P(l.X1), P(l.Y1), P(l.X2), P(l.Y2));
                break;
            case CableObject c:
                (c.X1, c.Y1, c.X2, c.Y2) = (P(c.X1), P(c.Y1), P(c.X2), P(c.Y2));
                break;
            case RectangleObject r:
                (r.X, r.Y, r.Width, r.Height) = (P(r.X), P(r.Y), Clean(r.Width), Clean(r.Height));
                break;
            case ImageObject i:
                (i.X, i.Y) = (P(i.X), P(i.Y));
                break;
            case TextObject t:
                (t.X, t.Y) = (P(t.X), P(t.Y));
                break;
            case FieldObject f:
                (f.X, f.Y) = (P(f.X), P(f.Y));
                break;
            case JunctionObject j:
                (j.X, j.Y) = (P(j.X), P(j.Y));
                break;
            case SinglePinObject p:
                (p.X, p.Y) = (P(p.X), P(p.Y));
                break;
        }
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
    private static void Compress(List<DrawingObject> objects, Rect2D area, ISymbolCatalog catalog, double grid, double minGap)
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
        var shiftX = Shift(xs, all.Width - (area.Width - grid), grid, minGap);
        var shiftY = Shift(ys, all.Height - (area.Height - grid), grid, minGap);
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
    private static Func<double, double> Shift(List<(double Low, double High)> intervals, double excess, double grid, double minGap)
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
            var bestLength = minGap + grid - Epsilon;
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
