using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Network;

/// <summary>Kablonun bir damarı: hangi tel, damar adı (renk ya da numara), kesişme noktası. Tel yoksa yedek damar.</summary>
public sealed record CableCore(CableObject Cable, Page Page, string Name, WireConnection? Wire, Point2D? At)
{
    public bool IsSpare => Wire is null;
}

/// <summary>
/// Kablo damarları: kablo çizgisinin kestiği teller, çizgi boyunca sırayla damarlara atanır. PE teli (potansiyeli PE
/// ya da ucu koruma iletkeni pini) yeşil-sarı damara gider. Damar renkleri HD 308 S2 (IEC 60445) sırası:
/// G'li (yeşil-sarı damarlı) 3G: GNYE BN BU · 4G: GNYE BN BK GY · 5G: GNYE BN BK GY BU;
/// x'li (yeşil-sarısız) 2x: BU BN · 3x: BN BK GY · 4x: BU BN BK GY · 5x: BU BN BK GY BK.
/// 5'ten çok damarda ya da numaralı şemada 1, 2, 3… (+ GNYE).
/// </summary>
public static class CableCores
{
    public const string GreenYellow = "GNYE";

    /// <summary>Yeşil-sarı dışındaki damarların renk sırası.</summary>
    public static IReadOnlyList<string> ColorSequence(int cores, bool hasPe) => (hasPe ? cores - 1 : cores, hasPe) switch
    {
        (1, _) => ["BK"],
        (2, true) => ["BN", "BU"],
        (2, false) => ["BU", "BN"],
        (3, true) => ["BN", "BK", "GY"],
        (3, false) => ["BN", "BK", "GY"],
        (4, true) => ["BN", "BK", "GY", "BU"],
        (4, false) => ["BU", "BN", "BK", "GY"],
        (5, false) => ["BU", "BN", "BK", "GY", "BK"],
        _ => [],
    };

    /// <summary>Kablo çizgisinin kestiği teller, çizginin başlangıcından sona sıralı (kesişme noktasıyla).</summary>
    public static IReadOnlyList<(WireConnection Wire, Point2D At)> Crossed(CableObject cable, IEnumerable<WireConnection> wires)
    {
        var list = new List<(WireConnection, Point2D, double)>();
        foreach (var w in wires)
        {
            if (Intersect(cable.Start, cable.End, w.Start, w.End) is { } hit)
            {
                list.Add((w, hit.Point, hit.T));
            }
        }
        return list.OrderBy(x => x.Item3).Select(x => (x.Item1, x.Item2)).ToList();
    }

    /// <summary>İki doğru parçasının kesişmesi (uçlar dahil); t: birinci parça boyunca oran.</summary>
    private static (Point2D Point, double T)? Intersect(Point2D a, Point2D b, Point2D c, Point2D d)
    {
        var r = b - a;
        var s = d - c;
        var den = r.X * s.Y - r.Y * s.X;
        if (Math.Abs(den) < 1e-9)
        {
            return null; // paralel: kablo teli boydan boya örtmez
        }
        var q = c - a;
        var t = (q.X * s.Y - q.Y * s.X) / den;
        var u = (q.X * r.Y - q.Y * r.X) / den;
        const double eps = 1e-6;
        if (t < -eps || t > 1 + eps || u < -eps || u > 1 + eps)
        {
            return null;
        }
        return (new Point2D(a.X + r.X * t, a.Y + r.Y * t), t);
    }

    /// <summary>Tel koruma iletkeni mi: PE potansiyeli ya da ucu PE pini.</summary>
    public static bool IsPe(ProjectDocument doc, ProjectNetwork network, WireConnection w) =>
        network.PotentialOf(w)?.Kind == PotentialKind.PE || IsPePin(doc, w.From) || IsPePin(doc, w.To);

    private static bool IsPePin(ProjectDocument doc, PinRef pin)
    {
        foreach (var page in doc.Pages)
        {
            foreach (var o in page.Objects)
            {
                if (o.Id != pin.OwnerId)
                {
                    continue;
                }
                return o switch
                {
                    DeviceObject s => s.ConnectionPoints.Any(c => c.Id == pin.PinId && c.Function == PinFunction.ProtectiveEarth),
                    _ => false,
                };
            }
        }
        return false;
    }

    /// <summary>
    /// Kablonun damarları: kesilen teller sırayla, PE teli yeşil-sarıya; tel sayısı damardan azsa kalanlar yedek.
    /// Damar sayısından fazla tel kesilirse fazlalar "?" adını alır (DRC hatası).
    /// </summary>
    public static IReadOnlyList<CableCore> Of(ProjectDocument doc, ProjectNetwork network, Page page, CableObject cable)
    {
        var wires = network.Wires.TryGetValue(page, out var w) ? w : [];
        var free = CoreNames(cable).ToList(); // kalan damarlar (5x'te BK iki kez olabilir)
        var result = new List<CableCore>();
        foreach (var (wire, at) in Crossed(cable, wires))
        {
            var pe = cable.HasPe && free.Contains(GreenYellow) && IsPe(doc, network, wire);
            // Yeşil-sarı damar hiçbir zaman faz/sinyal teli olarak kullanılmaz
            var name = pe ? GreenYellow : free.FirstOrDefault(n => n != GreenYellow) ?? "?";
            free.Remove(name);
            result.Add(new CableCore(cable, page, name, wire, at));
        }
        result.AddRange(free.Select(n => new CableCore(cable, page, n, null, null)));
        return result;
    }

    /// <summary>Damar adları sırasıyla (renkli şemada GNYE başta, numaralıda sonda).</summary>
    public static IReadOnlyList<string> CoreNames(CableObject cable)
    {
        var cores = Math.Max(1, cable.Cores);
        var plain = cable.HasPe ? cores - 1 : cores;
        IReadOnlyList<string> seq = cable.CoreScheme == CableCoreScheme.Colors ? ColorSequence(cores, cable.HasPe) : [];
        if (seq.Count == 0)
        {
            seq = Enumerable.Range(1, plain).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        }
        return cable.HasPe ? [GreenYellow, .. seq] : seq;
    }

    /// <summary>Projedeki bütün kablolar ve damarları (sayfa sırasıyla).</summary>
    public static IReadOnlyList<(Page Page, CableObject Cable, IReadOnlyList<CableCore> Cores)> All(ProjectDocument doc, ProjectNetwork network) =>
        doc.Pages.SelectMany(p => p.Objects.OfType<CableObject>().Select(c => (p, c, Of(doc, network, p, c)))).ToList();

    /// <summary>Tel → hangi kablonun hangi damarı (kablo listesi ve tel rengi için).</summary>
    public static Dictionary<WireConnection, CableCore> ByWire(ProjectDocument doc, ProjectNetwork network)
    {
        var map = new Dictionary<WireConnection, CableCore>();
        foreach (var (_, _, cores) in All(doc, network))
        {
            foreach (var core in cores.Where(c => c.Wire is not null))
            {
                map.TryAdd(core.Wire!, core);
            }
        }
        return map;
    }
}
