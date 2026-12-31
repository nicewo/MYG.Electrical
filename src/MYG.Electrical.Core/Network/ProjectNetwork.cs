using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Network;

/// <summary>Bir potansiyel grubunun (anahtarlanan kontaklardan geçerek ulaşılan iletkenler) bilgisi.</summary>
public sealed record PotentialInfo(string Name, PotentialKind Kind, string Voltage);

/// <summary>Sayfadaki konum: sayfa sırası (1 tabanlı) ve kolon (çerçevedeki 0–9 şeridi).</summary>
public readonly record struct PageLocation(int PageNumber, int Column)
{
    public override string ToString() => $"/{PageNumber}.{Column}";
}

/// <summary>
/// Proje genelinde elektriksel bağlantı analizi (union-find).
/// <list type="bullet">
/// <item><b>Net</b>: kablolar, junction kolları, sayfa bağlantıları (aynı ad) ve sembollerin <i>kalıcı</i> iç
/// bağlantılarıyla birleşen pinler. Gerçek iletken; kablo numarası net başına verilir.</item>
/// <item><b>Potansiyel grubu</b>: net + <i>anahtarlanan</i> iç bağlantılar (kontak, kesici). Potansiyel adı
/// ve rengi bu grup boyunca geçer (+24V butondan sonra da +24V'tur).</item>
/// </list>
/// </summary>
public sealed class ProjectNetwork
{
    private readonly Dictionary<PinRef, int> _index = [];
    private readonly List<PinRef> _nodes = [];
    private int[] _net = [];
    private int[] _group = [];
    private readonly Dictionary<int, List<PotentialObject>> _groupSources = [];
    private readonly Dictionary<int, List<PotentialObject>> _netSources = [];

    private ProjectNetwork(ProjectDocument document, IReadOnlyDictionary<Page, IReadOnlyList<WireConnection>> wires)
    {
        Document = document;
        Wires = wires;
    }

    public ProjectDocument Document { get; }

    /// <summary>Sayfa başına hesaplanmış kablolar.</summary>
    public IReadOnlyDictionary<Page, IReadOnlyList<WireConnection>> Wires { get; }

    /// <summary>Konumu bilinen her nesnenin sayfası.</summary>
    public IReadOnlyDictionary<Guid, Page> PageOf => _pageOf;
    private readonly Dictionary<Guid, Page> _pageOf = [];

    public static ProjectNetwork Build(ProjectDocument document, ISymbolCatalog catalog,
        IReadOnlyDictionary<Page, IReadOnlyList<WireConnection>> wires)
    {
        var n = new ProjectNetwork(document, wires);
        n.Analyze(catalog);
        return n;
    }

    /// <summary>Tüm sayfalar için kabloları hesaplayıp ağı kurar.</summary>
    public static ProjectNetwork Build(ProjectDocument document, ISymbolCatalog catalog, AutoWireEngine? engine = null)
    {
        engine ??= new AutoWireEngine();
        var wires = document.Pages.ToDictionary(p => p, p => engine.Compute(p.Objects));
        return Build(document, catalog, wires);
    }

    private int Node(PinRef pin)
    {
        if (!_index.TryGetValue(pin, out var i))
        {
            i = _nodes.Count;
            _index[pin] = i;
            _nodes.Add(pin);
        }
        return i;
    }

    private void Analyze(ISymbolCatalog catalog)
    {
        var permanent = new List<(int, int)>();
        var switched = new List<(int, int)>();
        var links = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        var potentials = new List<(int Node, PotentialObject Source)>();
        var plcPins = new List<(int Node, PinFunction Function)>();

        foreach (var page in Document.Pages)
        {
            foreach (var obj in page.Objects)
            {
                _pageOf[obj.Id] = page;
                switch (obj)
                {
                    case DeviceObject d:
                        foreach (var cp in d.ConnectionPoints)
                        {
                            Node(new PinRef(d.Id, cp.Id));
                        }
                        if (catalog.Find(d.SymbolId) is { } def)
                        {
                            if (IsPlc(def))
                            {
                                _plcDevices.Add(d.Id);
                                foreach (var cp in d.ConnectionPoints.Where(c => c.Function is PinFunction.Input or PinFunction.Output))
                                {
                                    plcPins.Add((Node(new PinRef(d.Id, cp.Id)), cp.Function));
                                }
                            }
                            foreach (var c in def.InternalConnections)
                            {
                                var pair = (Node(new PinRef(d.Id, c.A)), Node(new PinRef(d.Id, c.B)));
                                (c.Kind == InternalConnectionKind.Permanent ? permanent : switched).Add(pair);
                            }
                        }
                        break;
                    case JunctionObject j:
                        var arms = j.GetGlobalPins().Select(p => Node(p.Ref)).ToList();
                        for (var i = 1; i < arms.Count; i++)
                        {
                            permanent.Add((arms[0], arms[i]));
                        }
                        break;
                    case PotentialObject pot:
                        potentials.Add((Node(pot.Pin.Ref), pot));
                        break;
                    case PageLinkObject link:
                        var node = Node(link.Pin.Ref);
                        if (!string.IsNullOrWhiteSpace(link.Name))
                        {
                            if (!links.TryGetValue(link.Name.Trim(), out var list))
                            {
                                links[link.Name.Trim()] = list = [];
                            }
                            list.Add(node);
                        }
                        break;
                }
            }
            // Klemens köprüleri: köprülenen klemensler aynı iletken
            foreach (var bridge in page.TerminalBridges)
            {
                if (page.Find(bridge.A) is DeviceObject { ConnectionPoints: [var pa, ..] } ta
                    && page.Find(bridge.B) is DeviceObject { ConnectionPoints: [var pb, ..] } tb)
                {
                    permanent.Add((Node(new PinRef(ta.Id, pa.Id)), Node(new PinRef(tb.Id, pb.Id))));
                }
            }
            if (Wires.TryGetValue(page, out var pageWires))
            {
                foreach (var w in pageWires)
                {
                    permanent.Add((Node(w.From), Node(w.To)));
                }
            }
        }
        foreach (var list in links.Values)
        {
            for (var i = 1; i < list.Count; i++)
            {
                permanent.Add((list[0], list[i]));
            }
        }

        var netUf = new UnionFind(_nodes.Count);
        foreach (var (a, b) in permanent)
        {
            netUf.Union(a, b);
        }
        var groupUf = new UnionFind(_nodes.Count);
        foreach (var (a, b) in permanent.Concat(switched))
        {
            groupUf.Union(a, b);
        }
        _net = Enumerable.Range(0, _nodes.Count).Select(netUf.Find).ToArray();
        _group = Enumerable.Range(0, _nodes.Count).Select(groupUf.Find).ToArray();

        foreach (var (node, function) in plcPins)
        {
            var net = _net[node];
            _plcSignal[net] = _plcSignal.TryGetValue(net, out var existing) && existing != function ? null : function;
        }

        foreach (var (node, source) in potentials)
        {
            Add(_groupSources, _group[node], source);
            Add(_netSources, _net[node], source);
        }

        static void Add(Dictionary<int, List<PotentialObject>> map, int key, PotentialObject p)
        {
            if (!map.TryGetValue(key, out var list))
            {
                map[key] = list = [];
            }
            list.Add(p);
        }
    }

    private readonly Dictionary<int, PinFunction?> _plcSignal = [];

    private readonly HashSet<Guid> _plcDevices = [];

    /// <summary>Yerleşim bir PLC cihazı mı (sembol kategorisine göre).</summary>
    public bool IsPlcDevice(DeviceObject d) => _plcDevices.Contains(d.Id);

    /// <summary>PLC cihazı: sembol kategorisi "PLC" ile başlar (PLC ve Otomasyon, PLC CPU, G/Ç modülü...).</summary>
    public static bool IsPlc(SymbolDefinition def) =>
        def.Category.StartsWith("PLC", StringComparison.OrdinalIgnoreCase)
        || def.Id.Contains(".plc", StringComparison.OrdinalIgnoreCase) || def.Id.Contains("-plc", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// İletkenin bağlı olduğu PLC ucu türü: PLC girişine giden (klemenslerden geçse de) iletken Input, çıkışından
    /// gelen Output; PLC'ye bağlı değilse ya da ikisi birden ise null.
    /// </summary>
    public PinFunction? PlcSignalOf(WireConnection wire) =>
        NetOf(wire.From) is { } net && _plcSignal.TryGetValue(net, out var f) ? f : null;

    /// <summary>
    /// Kablonun rengi: elle verilen renk, yoksa proje kuralı (PLC giriş / çıkış kablosu rengi). Renk gizlenmişse
    /// ya da kural yoksa boş.
    /// </summary>
    public string WireColor(Page page, WireConnection wire)
    {
        var data = page.FindWireData(wire.From, wire.To);
        if (data?.ColorHidden == true)
        {
            return string.Empty;
        }
        if (!string.IsNullOrWhiteSpace(data?.Color))
        {
            return data.Color.Trim();
        }
        return AutoWireColor(wire);
    }

    /// <summary>Proje kuralının verdiği renk (elle verilenden bağımsız); kural yoksa boş.</summary>
    public string AutoWireColor(WireConnection wire)
    {
        var settings = Document.Settings;
        return PlcSignalOf(wire) switch
        {
            PinFunction.Input => settings.PlcInputWireColor,
            PinFunction.Output => settings.PlcOutputWireColor,
            _ => string.Empty,
        };
    }

    /// <summary>Pinin net kimliği; bilinmeyen pin için null.</summary>
    public int? NetOf(PinRef pin) => _index.TryGetValue(pin, out var i) ? _net[i] : null;

    public int? GroupOf(PinRef pin) => _index.TryGetValue(pin, out var i) ? _group[i] : null;

    /// <summary>Pinin bağlı olduğu potansiyel (grupta tek bir ad varsa). Çakışmada ilk kaynak döner.</summary>
    public PotentialInfo? PotentialOf(PinRef pin)
    {
        if (GroupOf(pin) is not { } g || !_groupSources.TryGetValue(g, out var sources) || sources.Count == 0)
        {
            return null;
        }
        var s = sources[0];
        return new PotentialInfo(s.Name, s.PotentialKind, s.Voltage);
    }

    public PotentialInfo? PotentialOf(WireConnection wire) => PotentialOf(wire.From) ?? PotentialOf(wire.To);

    /// <summary>Doğrudan bu nete bağlı potansiyel kaynakları (kontak üzerinden gelenler hariç).</summary>
    public IReadOnlyList<PotentialObject> NetSources(int net) =>
        _netSources.TryGetValue(net, out var list) ? list : [];

    /// <summary>Aynı nette bulunan pinler (aynı iletken).</summary>
    public IEnumerable<PinRef> PinsInNet(int net) =>
        _nodes.Where((_, i) => _net[i] == net);

    /// <summary>
    /// Farklı adlı potansiyellerin buluştuğu yerler. <c>Direct</c> = aynı nette (kesin kısa devre);
    /// aksi halde yalnızca bir kontak kapanınca birleşirler (olası kısa devre).
    /// </summary>
    public IEnumerable<(IReadOnlyList<PotentialObject> Sources, bool Direct)> PotentialConflicts()
    {
        var directGroups = new HashSet<int>();
        foreach (var sources in _netSources.Values.Where(s => DistinctNames(s) > 1))
        {
            directGroups.Add(_group[_index[sources[0].Pin.Ref]]);
            yield return (sources, true);
        }
        foreach (var (group, sources) in _groupSources)
        {
            if (!directGroups.Contains(group) && DistinctNames(sources) > 1)
            {
                yield return (sources, false);
            }
        }

        static int DistinctNames(List<PotentialObject> s) =>
            s.Select(p => p.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count();
    }

    /// <summary>Sayfa bağlantısının karşı uçları (aynı adlı diğer bağlantıların sayfa/kolon konumu).</summary>
    public IReadOnlyList<PageLocation> LinkTargets(PageLinkObject link)
    {
        if (string.IsNullOrWhiteSpace(link.Name))
        {
            return [];
        }
        return Document.Pages
            .SelectMany(p => p.Objects.OfType<PageLinkObject>().Select(l => (Page: p, Link: l)))
            .Where(x => x.Link.Id != link.Id && string.Equals(x.Link.Name.Trim(), link.Name.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(x => LocationOf(x.Page, x.Link.X))
            .ToList();
    }

    /// <summary>
    /// Sayfa bağlantısının yanında gösterilecek karşı uç (EPLAN kesme noktası mantığı). Aynı adlı bağlantı ikiden
    /// fazlaysa (ör. N hattı birçok sayfadan geçer) hepsini yazmak yerine akış yönündeki komşu gösterilir: kablo
    /// soldan/üstten gelen (ok ileri bakan) bağlantı için sonraki, diğerleri için önceki konum.
    /// </summary>
    public IReadOnlyList<PageLocation> LinkDisplayTargets(PageLinkObject link)
    {
        var all = LinkTargets(link);
        if (all.Count <= 1 || LocationOf(link) is not { } here)
        {
            return all;
        }
        var forward = IsForward(link);
        // Önce karşı yöndeki (giden ↔ gelen) bağlantılar; yoksa hepsi
        var others = Document.Pages
            .SelectMany(p => p.Objects.OfType<PageLinkObject>().Select(l => (Page: p, Link: l)))
            .Where(x => x.Link.Id != link.Id && string.Equals(x.Link.Name.Trim(), link.Name.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
        var opposite = others.Where(x => IsForward(x.Link) != forward).ToList();
        var ordered = (opposite.Count > 0 ? opposite : others)
            .Select(x => LocationOf(x.Page, x.Link.X))
            .Order(LocationComparer)
            .ToList();
        PageLocation? pick = forward
            ? ordered.Where(t => LocationComparer.Compare(t, here) > 0).Select(t => (PageLocation?)t).FirstOrDefault()
            : ordered.Where(t => LocationComparer.Compare(t, here) < 0).Select(t => (PageLocation?)t).LastOrDefault();
        pick ??= forward ? ordered[^1] : ordered[0];
        return [pick.Value];

        // Kablo soldan/üstten geliyorsa ok ileri bakar: giden bağlantı
        static bool IsForward(PageLinkObject l) => l.Direction is PinDirection.Left or PinDirection.Up;
    }

    private static readonly Comparer<PageLocation> LocationComparer =
        Comparer<PageLocation>.Create((a, b) => a.PageNumber != b.PageNumber ? a.PageNumber.CompareTo(b.PageNumber) : a.Column.CompareTo(b.Column));

    /// <summary>Nesnenin sayfa.kolon konumu.</summary>
    public PageLocation LocationOf(Page page, double x) =>
        new(Document.Pages.IndexOf(page) + 1, Rendering.PageLayout.ColumnAt(page, x, Document.Settings.Frame));

    public PageLocation? LocationOf(DrawingObject obj) =>
        _pageOf.TryGetValue(obj.Id, out var page) ? LocationOf(page, obj.Anchor.X) : null;

    private sealed class UnionFind
    {
        private readonly int[] _parent;
        private readonly byte[] _rank;

        public UnionFind(int n)
        {
            _parent = new int[n];
            _rank = new byte[n];
            for (var i = 0; i < n; i++)
            {
                _parent[i] = i;
            }
        }

        public int Find(int x)
        {
            while (_parent[x] != x)
            {
                _parent[x] = _parent[_parent[x]];
                x = _parent[x];
            }
            return x;
        }

        public void Union(int a, int b)
        {
            a = Find(a);
            b = Find(b);
            if (a == b)
            {
                return;
            }
            if (_rank[a] < _rank[b])
            {
                (a, b) = (b, a);
            }
            _parent[b] = a;
            if (_rank[a] == _rank[b])
            {
                _rank[a]++;
            }
        }
    }
}
