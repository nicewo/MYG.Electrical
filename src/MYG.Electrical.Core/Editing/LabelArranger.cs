using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;

namespace MYG.Electrical.Core.Editing;

/// <summary>Otomatik etiket düzeninin bir cihaz için kararı.</summary>
public readonly record struct DeviceLabelChoice(DeviceObject Device, LabelPlacement Placement, Point2D Offset, bool PinLabelsFlipped);

/// <summary>Otomatik etiket düzeninin bir sayfa için sonucu.</summary>
public sealed record LabelPlan(IReadOnlyList<DeviceLabelChoice> Devices, List<WireData>? WireData)
{
    public bool IsEmpty => Devices.Count == 0 && WireData is null;
}

/// <summary>
/// Etiketleri çakışmadan yerleştirir: her cihaz için olası konumlar (sağ, sol, alt, üst) semboller, kablolar, diğer
/// etiketler, pin numaraları ve metinlerle çakışma alanına göre puanlanır, en az çakışan seçilir (eşitlikte
/// sembolün varsayılanı). Pin numaraları bağlantı ucunun boş yanına, kablo numaraları kablonun boş bir noktasına
/// alınır. Elle konumlanmış etiketlere dokunulmaz; onlar engel sayılır. Sonuç belirlenimcidir (aynı sayfa, aynı sonuç).
/// </summary>
public static class LabelArranger
{
    /// <summary>Çakışmadan sayılmayan çok küçük değmeler (mm²).</summary>
    private const double Epsilon = 0.05;

    /// <summary>Sayfa çizim alanı dışına taşan alan çok daha pahalıdır.</summary>
    private const double OutsideWeight = 4.0;

    /// <summary>Etiket metninin kablonun üzerinden geçmesi: kesişen kablo boyu × bu katsayı (mm²'ye denk).</summary>
    private const double WireWeight = 1.5;

    /// <summary>Varsayılandan ayrılmanın küçük bedeli: hiç çakışma yoksa varsayılan kalır.</summary>
    private const double MovePenalty = 0.01;

    private static readonly LabelPlacement[] Candidates =
        [LabelPlacement.Right, LabelPlacement.Left, LabelPlacement.Bottom, LabelPlacement.Top];

    /// <summary>Konumdan uzaklaşma adımları (mm): yakın kablo demetinin dışına çıkabilmek için.</summary>
    private static readonly double[] Shifts = [0, 2.5, 5, 7.5, 10, 15, 20, 25];

    /// <summary>Uzaklaştırmanın mm başına bedeli: aynı çakışmada yakın olan seçilir.</summary>
    private const double ShiftPenalty = 0.02;

    private static readonly double[] WireNumberSpots = [0.5, 0.3, 0.7, 0.15, 0.85];

    /// <param name="only">Verilirse yalnızca bu cihazlar düzenlenir (yeni yerleştirilenler); diğerleri engeldir.</param>
    /// <param name="includeWireNumbers">Kablo numaraları da düzenlensin mi.</param>
    public static LabelPlan Plan(Page page, IReadOnlyList<WireConnection> wires, AnnotationLayout layout,
        IReadOnlySet<Guid>? only = null, bool includeWireNumbers = true)
    {
        var catalog = layout.Catalog;
        var devices = page.Objects.OfType<DeviceObject>().ToList();
        bool Movable(DeviceObject d) => !d.LabelManual && (only is null || only.Contains(d.Id))
            && !string.IsNullOrWhiteSpace(d.Reference) && layout.DefaultPlacement(d) != LabelPlacement.Hidden
            && d.LabelPlacement != LabelPlacement.Hidden && layout.EffectivePlacement(d) != LabelPlacement.Corner;

        var area = PageLayout.DrawingArea(page, layout.Frame);
        var symbols = page.Objects.OfType<SymbolObject>().Select(s => (s.Id, Bounds: ObjectBounds.SymbolBounds(s, catalog))).ToList();
        var fixedRects = new List<Rect2D>();
        foreach (var o in page.Objects)
        {
            switch (o)
            {
                case TextObject t:
                    fixedRects.Add(ObjectBounds.TextBounds(t));
                    break;
                case SinglePinObject c:
                    fixedRects.Add(ObjectBounds.ConnectorBounds(c));
                    break;
                case ImageObject i:
                    fixedRects.Add(i.Bounds);
                    break;
            }
        }
        var segments = wires.Select(w => (w.Start, w.End)).ToList();
        foreach (var o in page.Objects)
        {
            switch (o)
            {
                case LineObject l:
                    segments.Add((l.Start, l.End));
                    break;
                case RectangleObject r:
                    var b = r.Bounds;
                    segments.Add((new(b.Left, b.Top), new(b.Right, b.Top)));
                    segments.Add((new(b.Right, b.Top), new(b.Right, b.Bottom)));
                    segments.Add((new(b.Left, b.Bottom), new(b.Right, b.Bottom)));
                    segments.Add((new(b.Left, b.Top), new(b.Left, b.Bottom)));
                    break;
            }
        }

        // 1) Pin numaraları: cihazın kendi sembolü hariç her şeye karşı iki yandan iyisi
        var flips = new Dictionary<Guid, bool>();
        foreach (var d in devices.OrderBy(d => d.X).ThenBy(d => d.Y))
        {
            var flip = d.PinLabelsFlipped;
            if (Movable(d) && d.PinLabelsVisible)
            {
                double Score(bool f)
                {
                    var own = layout.PinLabels(d, f).Select(t => t.Bounds).ToList();
                    var cost = own.Sum(r => RectCost(r, symbols.Where(s => s.Id != d.Id).Select(s => s.Bounds), fixedRects, segments, area));
                    // Aynı cihazın pin numaraları birbirinin üstüne binmesin (akım trafosu P1/S1 gibi)
                    for (var i = 0; i < own.Count; i++)
                    {
                        for (var j = i + 1; j < own.Count; j++)
                        {
                            cost += Overlap(own[i], own[j]);
                        }
                    }
                    return cost;
                }
                var normal = Score(false);
                var flipped = Score(true);
                flip = flipped + MovePenalty < normal;
            }
            flips[d.Id] = flip;
        }
        var pinRects = devices.SelectMany(d => layout.PinLabels(d, flips[d.Id]).Select(t => (Owner: d.Id, t.Bounds))).ToList();

        // 2) Etiket blokları: sabit olanlar önce engel olur, sonra düzenlenenler soldan sağa
        var labels = new List<Rect2D>();
        foreach (var d in devices.Where(d => !Movable(d)))
        {
            if (layout.DeviceLabel(d) is { } l)
            {
                labels.Add(l.Bounds);
            }
        }
        var choices = new List<DeviceLabelChoice>();
        foreach (var d in devices.Where(Movable).OrderBy(d => d.X).ThenBy(d => d.Y))
        {
            var preferred = layout.DefaultPlacement(d);
            var best = (Placement: preferred, Offset: Point2D.Zero, Cost: double.MaxValue, Bounds: Rect2D.Empty);
            var obstacles = fixedRects.Concat(labels).Concat(pinRects.Select(p => p.Bounds)).ToList();
            foreach (var candidate in Candidates.OrderBy(c => c == preferred ? 0 : 1))
            {
                if (layout.DeviceLabel(d, candidate) is not { } l)
                {
                    continue;
                }
                foreach (var shift in Shifts)
                {
                    // Sağ/sol: yatayda dışa; üst/alt: dikeyde dışa doğru uzaklaştır
                    var offset = candidate switch
                    {
                        LabelPlacement.Right => new Point2D(shift, 0),
                        LabelPlacement.Left => new Point2D(-shift, 0),
                        LabelPlacement.Top => new Point2D(0, -shift),
                        _ => new Point2D(0, shift),
                    };
                    var bounds = new Rect2D(l.Bounds.X + offset.X, l.Bounds.Y + offset.Y, l.Bounds.Width, l.Bounds.Height);
                    var cost = RectCost(bounds, symbols.Select(s => s.Bounds), obstacles, segments, area)
                        + (candidate == preferred ? 0 : MovePenalty) + shift * ShiftPenalty;
                    if (cost < best.Cost)
                    {
                        best = (candidate, offset, cost, bounds);
                    }
                    if (cost <= ShiftPenalty * shift + MovePenalty)
                    {
                        break; // çakışmasız: daha uzağa gitmeye gerek yok
                    }
                }
            }
            labels.Add(best.Bounds);
            var placement = best.Placement == preferred ? LabelPlacement.Auto : best.Placement;
            if (placement != d.LabelPlacement || best.Offset != d.LabelOffset || flips[d.Id] != d.PinLabelsFlipped)
            {
                choices.Add(new DeviceLabelChoice(d, placement, best.Offset, flips[d.Id]));
            }
        }

        return new LabelPlan(choices, includeWireNumbers ? PlanWireNumbers(page, wires, layout, symbols.Select(s => s.Bounds).ToList(),
            fixedRects.Concat(labels).Concat(pinRects.Select(p => p.Bounds)).ToList(), segments, area) : null);
    }

    /// <summary>Kablo numaraları: kablo boyunca birkaç nokta ve iki yan denenir; kendi kablosu engel sayılmaz.</summary>
    private static List<WireData>? PlanWireNumbers(Page page, IReadOnlyList<WireConnection> wires, AnnotationLayout layout,
        List<Rect2D> symbols, List<Rect2D> rects, List<(Point2D Start, Point2D End)> segments, Rect2D area)
    {
        var list = page.WireData.Select(w => w.Clone()).ToList();
        var changed = false;
        var placed = new List<Rect2D>();
        var numbered = wires.Select(w => (Wire: w, Data: list.FirstOrDefault(d => d.Connects(w.From, w.To))))
            .Where(x => x.Data is not null)
            .Select(x => (x.Wire, x.Data, Text: layout.WireText(page, x.Wire, x.Data)))
            .Where(x => x.Text.Length > 0)
            .ToList();
        foreach (var (w, data, text) in numbered.Where(x => x.Data!.NumberPlacementManual))
        {
            placed.Add(layout.WireNumber(w, data!, text: text).Bounds);
        }
        foreach (var (w, data, text) in numbered.Where(x => !x.Data!.NumberPlacementManual)
                     .OrderBy(x => Math.Min(x.Wire.Start.X, x.Wire.End.X)).ThenBy(x => Math.Min(x.Wire.Start.Y, x.Wire.End.Y)))
        {
            var own = (w.Start, w.End);
            var others = segments.Where(s => s != own && s != (w.End, w.Start)).ToList();
            var best = (At: 0.5, Flip: false, Cost: double.MaxValue, Bounds: Rect2D.Empty);
            foreach (var flip in new[] { false, true })
            {
                foreach (var at in WireNumberSpots)
                {
                    var t = layout.WireNumber(w, data!, at, flip, text);
                    var cost = RectCost(t.Bounds, symbols, rects.Concat(placed), others, area)
                        + (at == 0.5 ? 0 : MovePenalty * Math.Abs(at - 0.5)) + (flip ? MovePenalty : 0);
                    if (cost < best.Cost)
                    {
                        best = (at, flip, cost, t.Bounds);
                    }
                }
            }
            placed.Add(best.Bounds);
            if (data!.NumberAt != best.At || data.NumberFlipped != best.Flip)
            {
                data.NumberAt = best.At;
                data.NumberFlipped = best.Flip;
                changed = true;
            }
        }
        return changed ? list : null;
    }

    /// <summary>Dikdörtgenin çakışma bedeli: kapladığı engel alanı + üzerinden geçen çizgi boyu + alan dışı kısmı.</summary>
    private static double RectCost(Rect2D r, IEnumerable<Rect2D> solids, IEnumerable<Rect2D> rects,
        IEnumerable<(Point2D Start, Point2D End)> segments, Rect2D area)
    {
        var cost = 0.0;
        foreach (var s in solids)
        {
            cost += Overlap(r, s);
        }
        foreach (var o in rects)
        {
            cost += Overlap(r, o);
        }
        var grown = r.Inflate(0.3);
        foreach (var (a, b) in segments)
        {
            cost += ClippedLength(grown, a, b) * WireWeight;
        }
        var inside = Overlap(r, area);
        cost += (r.Width * r.Height - inside) * OutsideWeight;
        return cost < Epsilon ? 0 : cost;
    }

    private static double Overlap(Rect2D a, Rect2D b)
    {
        var w = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
        var h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
        return w > 0 && h > 0 ? w * h : 0;
    }

    /// <summary>Yatay/dikey (ya da eğik) doğru parçasının dikdörtgen içinde kalan boyu (Liang–Barsky).</summary>
    public static double ClippedLength(Rect2D r, Point2D a, Point2D b)
    {
        double t0 = 0, t1 = 1;
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        bool Clip(double p, double q)
        {
            if (Math.Abs(p) < 1e-12)
            {
                return q >= 0;
            }
            var t = q / p;
            if (p < 0)
            {
                if (t > t1)
                {
                    return false;
                }
                t0 = Math.Max(t0, t);
            }
            else
            {
                if (t < t0)
                {
                    return false;
                }
                t1 = Math.Min(t1, t);
            }
            return true;
        }
        if (Clip(-dx, a.X - r.Left) && Clip(dx, r.Right - a.X) && Clip(-dy, a.Y - r.Top) && Clip(dy, r.Bottom - a.Y))
        {
            return Math.Sqrt(dx * dx + dy * dy) * Math.Max(0, t1 - t0);
        }
        return 0;
    }
}
