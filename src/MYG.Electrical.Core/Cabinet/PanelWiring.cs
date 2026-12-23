using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Reports;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>İki cihaz arasındaki şema bağlantısı (kablo sayısı).</summary>
public sealed record PanelLinkInfo(string A, string B, int Count);

/// <summary>Şemadaki bir kablonun pano içindeki tahmini yolu.</summary>
public sealed record PanelWire(string Number, string From, string To, string CrossSection, double DiameterMm, double LengthMm, string DuctFrom, string DuctTo);

/// <summary>Bir kablo kanalının tahmini doluluğu.</summary>
public sealed record PanelDuctFill(Page Page, PanelDuctObject Duct, int Wires, double UsedMm2, double CapacityMm2)
{
    public double Ratio => CapacityMm2 > 0 ? UsedMm2 / CapacityMm2 : 0;
    public string Name => $"{Duct.SizeText} (kanal, {Page.Name})";
}

/// <summary>
/// Pano kablolama tahmini. Şemadaki kablolar cihaz çiftlerine indirgenir; yerleştirilmiş iki cihaz arasındaki kablo
/// "cihaz → en yakın kanal → kanal ağında en kısa yol → cihaz" yoluyla boylanır (<see cref="Route"/>) ve geçtiği
/// bütün kanalların doluluğu hesaplanır. Sonuç tahmindir (uçlara 100 mm pay eklenir).
/// </summary>
public static class PanelWiring
{
    public const double EndSlackMm = 100;
    public const double MaxFill = 0.5;
    public const double DefaultCrossSectionMm2 = 1.5;

    private static readonly (double Area, double Diameter)[] Diameters =
    [
        (0.5, 2.3), (0.75, 2.6), (1, 2.8), (1.5, 3.2), (2.5, 3.8), (4, 4.4), (6, 5.2), (10, 6.8), (16, 8.2), (25, 10.5), (35, 12), (50, 14), (70, 16.5), (95, 19),
    ];

    /// <summary>Yalıtımlı iletken dış çapı (mm), kesite göre yaklaşık (H07V-K).</summary>
    public static double DiameterFor(double areaMm2)
    {
        foreach (var (area, d) in Diameters)
        {
            if (areaMm2 <= area + 1e-9)
            {
                return d;
            }
        }
        return Diameters[^1].Diameter + (areaMm2 - Diameters[^1].Area) * 0.15;
    }

    public static double ParseCrossSection(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return DefaultCrossSectionMm2;
        }
        var t = new string(text.Where(c => char.IsDigit(c) || c is '.' or ',').ToArray()).Replace(',', '.');
        return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : DefaultCrossSectionMm2;
    }

    private sealed record Wire(string Number, string A, string B, string CrossSection);

    private static IEnumerable<Wire> SchematicWires(ProjectDocument doc, ProjectNetwork network)
    {
        var refs = doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>()).ToDictionary(d => d.Id, d => d.Reference);
        foreach (var page in doc.Pages)
        {
            if (!network.Wires.TryGetValue(page, out var wires))
            {
                continue;
            }
            foreach (var w in wires)
            {
                if (!refs.TryGetValue(w.From.OwnerId, out var a) || !refs.TryGetValue(w.To.OwnerId, out var b)
                    || string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var data = page.FindWireData(w.From, w.To);
                yield return new Wire(data?.Number ?? string.Empty, a, b, data?.CrossSection ?? string.Empty);
            }
        }
    }

    /// <summary>Cihaz çiftleri arasındaki kablo sayıları (sırasız çift).</summary>
    public static IReadOnlyList<PanelLinkInfo> Links(ProjectDocument doc, ProjectNetwork network) =>
        SchematicWires(doc, network)
            .Select(w => string.Compare(w.A, w.B, StringComparison.OrdinalIgnoreCase) <= 0 ? (w.A, w.B) : (A: w.B, B: w.A))
            .GroupBy(p => (p.A.ToUpperInvariant(), p.B.ToUpperInvariant()))
            .Select(g => new PanelLinkInfo(g.First().A, g.First().B, g.Count()))
            .OrderBy(l => l.A, NaturalComparer.Instance).ThenBy(l => l.B, NaturalComparer.Instance)
            .ToList();

    /// <summary>İki kanal bu kadar yakınsa (gerçek mm) birleşik sayılır: kablo birinden ötekine geçer.</summary>
    public const double JoinToleranceMm = 20;

    /// <summary>Kanal ağı üzerinden yol: uzunluk (kağıt mm), geçilen kanallar, kanallar birbirine bağlı mı.</summary>
    public sealed record DuctRoute(double Paper, IReadOnlyList<PanelDuctObject> Ducts, bool Connected);

    /// <summary>
    /// a noktasından b noktasına kablo yolu: en yakın kanala gir, kanal ağında (değen / <paramref name="tolerance"/>
    /// kadar yakın kanallar birleşik) en kısa yolu izle, en yakın kanaldan çık. Kanal yoksa dik açılı doğrudan yol;
    /// giriş ve çıkış kanalları birbirine bağlı değilse aradaki boşluk dik açılı geçilir (<c>Connected=false</c>).
    /// </summary>
    public static DuctRoute Route(IReadOnlyList<PanelDuctObject> ducts, Point2D a, Point2D b, double tolerance)
    {
        var box = (Point2D p) => new Rect2D(p.X, p.Y, 0, 0);
        if (NearestDuct(ducts, box(a)) is not { } da || NearestDuct(ducts, box(b)) is not { } db)
        {
            return new(Manhattan(a, b), [], true);
        }
        var pa = Nearest(da.Bounds, a);
        var pb = Nearest(db.Bounds, b);
        var ends = Manhattan(a, pa) + Manhattan(pb, b);
        if (ReferenceEquals(da, db))
        {
            return new(ends + Manhattan(pa, pb), [da], true);
        }
        // Düğümler: giriş, çıkış ve kanal kesişimleri; her düğüm üzerinde bulunduğu kanalları bilir
        var nodes = new List<(Point2D P, int[] Ducts)> { (pa, [IndexOf(ducts, da)]), (pb, [IndexOf(ducts, db)]) };
        for (var i = 0; i < ducts.Count; i++)
        {
            for (var j = i + 1; j < ducts.Count; j++)
            {
                var ri = ducts[i].Bounds.Inflate(tolerance);
                var rj = ducts[j].Bounds.Inflate(tolerance);
                if (!ri.IntersectsWith(rj))
                {
                    continue;
                }
                var x1 = Math.Max(ri.Left, rj.Left);
                var x2 = Math.Min(ri.Right, rj.Right);
                var y1 = Math.Max(ri.Top, rj.Top);
                var y2 = Math.Min(ri.Bottom, rj.Bottom);
                nodes.Add((new Point2D((x1 + x2) / 2, (y1 + y2) / 2), [i, j]));
            }
        }
        var dist = Enumerable.Repeat(double.MaxValue, nodes.Count).ToArray();
        var prev = Enumerable.Repeat(-1, nodes.Count).ToArray();
        var via = new int[nodes.Count];
        var done = new bool[nodes.Count];
        dist[0] = 0;
        while (true)
        {
            var u = -1;
            for (var k = 0; k < nodes.Count; k++)
            {
                if (!done[k] && dist[k] < double.MaxValue && (u < 0 || dist[k] < dist[u]))
                {
                    u = k;
                }
            }
            if (u < 0 || u == 1)
            {
                break;
            }
            done[u] = true;
            for (var v = 0; v < nodes.Count; v++)
            {
                if (done[v] || nodes[u].Ducts.Intersect(nodes[v].Ducts).FirstOrDefault(-1) is var shared && shared < 0)
                {
                    continue;
                }
                var d = dist[u] + Manhattan(nodes[u].P, nodes[v].P);
                if (d < dist[v])
                {
                    (dist[v], prev[v], via[v]) = (d, u, shared);
                }
            }
        }
        if (prev[1] < 0)
        {
            return new(ends + Manhattan(pa, pb), [da, db], false);
        }
        var path = new List<PanelDuctObject>();
        for (var k = 1; prev[k] >= 0; k = prev[k])
        {
            path.Insert(0, ducts[via[k]]);
        }
        return new(ends + dist[1], path.Distinct().ToList(), true);
    }

    private static int IndexOf(IReadOnlyList<PanelDuctObject> ducts, PanelDuctObject d)
    {
        for (var i = 0; i < ducts.Count; i++)
        {
            if (ReferenceEquals(ducts[i], d))
            {
                return i;
            }
        }
        return -1;
    }

    private static Point2D Nearest(Rect2D r, Point2D p) => new(Math.Clamp(p.X, r.Left, r.Right), Math.Clamp(p.Y, r.Top, r.Bottom));

    private static double Manhattan(Point2D a, Point2D b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private static PanelDuctObject? NearestDuct(IReadOnlyList<PanelDuctObject> ducts, Rect2D box)
    {
        PanelDuctObject? best = null;
        var bestDist = double.MaxValue;
        foreach (var d in ducts)
        {
            var dist = Manhattan(Nearest(d.Bounds, box.Center), box.Center);
            if (dist < bestDist)
            {
                (best, bestDist) = (d, dist);
            }
        }
        return best;
    }

    /// <summary>Yerleştirilmiş iki cihaz arasındaki kabloların tahmini yolu ve kanal doluluğu.</summary>
    public static (IReadOnlyList<PanelWire> Wires, IReadOnlyList<PanelDuctFill> Fill) Estimate(ProjectDocument doc, ProjectNetwork network)
    {
        var wires = new List<PanelWire>();
        var counts = new Dictionary<PanelDuctObject, (Page Page, int Count, double Used)>();
        foreach (var page in doc.Pages.Where(PanelGeometry.IsPanelPage))
        {
            var devices = page.Objects.OfType<PanelDeviceObject>().GroupBy(d => d.Reference, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var ducts = page.Objects.OfType<PanelDuctObject>().ToList();
            var scale = PanelGeometry.Scale(page);
            foreach (var w in SchematicWires(doc, network))
            {
                if (!devices.TryGetValue(w.A, out var da) || !devices.TryGetValue(w.B, out var db))
                {
                    continue;
                }
                var area = ParseCrossSection(w.CrossSection);
                var diameter = DiameterFor(area);
                var route = Route(ducts, da.Bounds.Center, db.Bounds.Center, PanelGeometry.ToPaper(page, JoinToleranceMm));
                var paper = route.Paper;
                var ductA = route.Ducts.FirstOrDefault();
                var ductB = route.Ducts.LastOrDefault();
                foreach (var duct in route.Ducts)
                {
                    var cur = counts.TryGetValue(duct, out var c) ? c : (page, 0, 0.0);
                    counts[duct] = (page, cur.Item2 + 1, cur.Item3 + Math.PI / 4 * diameter * diameter);
                }
                var length = Math.Round((paper * scale + 2 * EndSlackMm) / 10) * 10;
                wires.Add(new PanelWire(w.Number, w.A, w.B, w.CrossSection, diameter, length, ductA?.SizeText ?? "", ductB?.SizeText ?? ""));
            }
        }
        var fill = counts
            .Select(kv => new PanelDuctFill(kv.Value.Page, kv.Key, kv.Value.Count, kv.Value.Used, kv.Key.FaceMm * kv.Key.DepthMm))
            .OrderBy(f => f.Page.Name).ThenByDescending(f => f.Ratio).ToList();
        return (wires, fill);
    }

    /// <summary>Şema bağlantılarını pano sayfasında cihaz merkezleri arasında çizgi olarak üretir (iki ucu da yerleşik olanlar).</summary>
    public static IReadOnlyList<PanelLinkObject> BuildLinks(ProjectDocument doc, ProjectNetwork network, Page page)
    {
        var devices = page.Objects.OfType<PanelDeviceObject>().GroupBy(d => d.Reference, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var result = new List<PanelLinkObject>();
        foreach (var link in Links(doc, network))
        {
            if (devices.TryGetValue(link.A, out var a) && devices.TryGetValue(link.B, out var b))
            {
                var (p, q) = (a.Bounds.Center, b.Bounds.Center);
                result.Add(new PanelLinkObject { X1 = p.X, Y1 = p.Y, X2 = q.X, Y2 = q.Y, Count = link.Count, From = link.A, To = link.B });
            }
        }
        return result;
    }
}
