using System.Globalization;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Reports;

/// <summary>Rapor tablosu (CSV / ekran).</summary>
public sealed record ReportTable(string Title, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows);

public enum ReportKind
{
    DeviceList,
    BillOfMaterials,
    TerminalPlan,
    CableList,
    PlcIoList,
    WireMarkers,
    CablePlan,
    PanelBom,
    PanelCutList,
    PanelWires,
    PanelDuctFill,
    PanelDeviceLabels,
    PanelTerminalLabels,
    PanelCutouts,
    PanelPlateHoles,
    PanelWiringList,
}

/// <summary>Proje raporları: cihaz listesi, malzeme listesi (BOM), klemens planı, kablo listesi, PLC G/Ç listesi.</summary>
public static class ProjectReports
{
    public static string FileName(ReportKind kind) => kind switch
    {
        ReportKind.DeviceList => "Cihaz listesi",
        ReportKind.BillOfMaterials => "Malzeme listesi",
        ReportKind.TerminalPlan => "Klemens plani",
        ReportKind.CableList => "Kablo listesi",
        ReportKind.WireMarkers => "Kablo etiketleri",
        ReportKind.CablePlan => "Kablo plani",
        ReportKind.PanelBom => "Pano malzeme listesi",
        ReportKind.PanelCutList => "Ray ve kanal kesim listesi",
        ReportKind.PanelWires => "Pano kablo listesi",
        ReportKind.PanelDuctFill => "Kanal doluluk",
        ReportKind.PanelDeviceLabels => "Cihaz etiketleri",
        ReportKind.PanelTerminalLabels => "Klemens etiketleri",
        ReportKind.PanelCutouts => "Kapak delik plani",
        ReportKind.PanelPlateHoles => "Plaka delik plani",
        ReportKind.PanelWiringList => "Kablolama listesi",
        _ => "PLC GC listesi",
    };

    public static ReportTable Create(ReportKind kind, ProjectDocument doc, ProjectNetwork network, ISymbolCatalog catalog) => kind switch
    {
        ReportKind.DeviceList => DeviceList(doc, network, catalog),
        ReportKind.BillOfMaterials => BillOfMaterials(doc),
        ReportKind.TerminalPlan => TerminalPlan(doc, network, catalog),
        ReportKind.CableList => CableList(doc, network),
        ReportKind.WireMarkers => WireMarkers(doc, network),
        ReportKind.CablePlan => CablePlan(doc, network),
        ReportKind.PanelBom => Cabinet.PanelReports.Bom(doc),
        ReportKind.PanelCutList => Cabinet.PanelReports.CutList(doc),
        ReportKind.PanelWires => Cabinet.PanelReports.Wires(doc, network),
        ReportKind.PanelDuctFill => Cabinet.PanelReports.DuctFill(doc, network),
        ReportKind.PanelDeviceLabels => Cabinet.PanelReports.DeviceLabels(doc),
        ReportKind.PanelTerminalLabels => Cabinet.PanelReports.TerminalLabels(doc),
        ReportKind.PanelCutouts => Cabinet.PanelReports.Cutouts(doc),
        ReportKind.PanelPlateHoles => Cabinet.PanelReports.PlateHoles(doc),
        ReportKind.PanelWiringList => Cabinet.WiringList.Table(doc, network),
        _ => PlcIoList(doc, network, catalog),
    };

    /// <summary>Şemada yerleşimi olan cihazlar, etikete göre doğal sırayla (-K2, -K10).</summary>
    private static IEnumerable<DeviceRecord> PlacedDevices(ProjectDocument doc) =>
        doc.Devices.Where(r => DeviceRegistry.Placements(doc, r.Reference).Any()).OrderBy(r => r.Reference, NaturalComparer.Instance);

    public static ReportTable DeviceList(ProjectDocument doc, ProjectNetwork network, ISymbolCatalog catalog)
    {
        var rows = PlacedDevices(doc).Select(r =>
        {
            var parts = CrossReferences.Parts(network, catalog, r.Reference);
            return (IReadOnlyList<string>)
            [
                r.Reference, r.Description, r.Category, r.Manufacturer, r.Model, r.OrderNumber, r.Location,
                string.Join("; ", r.Properties.Select(p => $"{p.Key}={p.Value}")),
                string.Join(" ", parts.Select(p => p.Location.ToString())),
            ];
        }).ToList();
        return new("Cihaz listesi", ["Etiket", "Açıklama", "Kategori", "Üretici", "Model", "Sipariş no", "Yer", "Teknik veri", "Konumlar"], rows);
    }

    /// <summary>Adet: klemens bloğunda klemens sayısı, diğer cihazlarda 1.</summary>
    private static int Quantity(ProjectDocument doc, DeviceRecord r) =>
        TerminalStrips.Terminals(doc, r.Reference).Count() is > 0 and var n ? n : 1;

    /// <summary>
    /// Sipariş listesi (MyG Sipariş Form'a aktarım): malzeme listesiyle aynı gruplama, yapılandırılmış alanlarla. Kablolar
    /// metre (uzunlukları girilmişse) ya da adet. Üretici/model/sipariş no/açıklaması olmayan cihazlar "Bilgisi eksik"
    /// kategorisinde etiketleriyle gelir (atlanmaz, siparişte unutulmasın).
    /// </summary>
    public static IReadOnlyList<OrderItem> OrderItems(ProjectDocument doc)
    {
        var items = new List<OrderItem>();
        static bool NoInfo(DeviceRecord r) => r.Manufacturer.Trim().Length == 0 && r.Model.Trim().Length == 0 && r.OrderNumber.Trim().Length == 0;
        // Bilgisi eksik cihazlar tek satırda toplanmasın: kategori + açıklama + etiket harfi (-B, -S, -X…) ile ayrılır
        static string Prefix(string reference) => new(reference.TakeWhile(c => !char.IsDigit(c)).ToArray());
        foreach (var g in PlacedDevices(doc)
                     .GroupBy(r => NoInfo(r)
                         ? ("", r.Category.Trim().ToUpperInvariant() + "|" + Prefix(r.Reference), r.Description.Trim().ToUpperInvariant())
                         : (r.Manufacturer.Trim().ToUpperInvariant(), (r.OrderNumber.Length > 0 ? r.OrderNumber : r.Model).Trim().ToUpperInvariant(), r.Description.Trim().ToUpperInvariant()))
                     .OrderBy(g => g.First().Category, StringComparer.CurrentCultureIgnoreCase)
                     .ThenBy(g => g.First().Manufacturer, StringComparer.CurrentCultureIgnoreCase))
        {
            var r = g.First();
            var refs = g.Select(x => x.Reference).Order(NaturalComparer.Instance).ToList();
            var missing = NoInfo(r);
            var description = missing
                ? string.Join(" ", new[] { r.Category.Trim(), g.Select(x => x.Description.Trim()).Distinct().Count() == 1 ? r.Description.Trim() : "" }.Where(x => x.Length > 0))
                : r.Description.Trim();
            if (missing && description.Length == 0)
            {
                description = $"{Prefix(r.Reference)} etiketli cihaz";
            }
            items.Add(new OrderItem(missing ? OrderItem.MissingCategory : r.Category.Trim(), r.Manufacturer.Trim(), r.Model.Trim(), r.OrderNumber.Trim(),
                description, g.Sum(x => Quantity(doc, x)), "Adet", refs));
        }
        foreach (var g in doc.Pages.SelectMany(p => p.Objects.OfType<CableObject>())
                     .GroupBy(c => (c.CableType.Trim().ToUpperInvariant(), c.Specification.ToUpperInvariant())))
        {
            var c = g.First();
            var meters = g.Select(x => double.TryParse(x.Length.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var m) ? m : (double?)null).ToList();
            var known = meters.All(m => m is not null);
            items.Add(new OrderItem("Kablo", "", c.CableType.Trim(), "", $"Kablo {c.Specification}",
                known ? meters.Sum()!.Value : g.Count(), known ? "Metre" : "Adet", g.Select(x => x.Reference).Order(NaturalComparer.Instance).ToList()));
        }
        return items;
    }

    /// <summary>Malzeme listesi: aynı üretici + sipariş no/model + açıklama satırları adetle birleşir.</summary>
    public static ReportTable BillOfMaterials(ProjectDocument doc)
    {
        var rows = PlacedDevices(doc)
            .GroupBy(r => (r.Manufacturer.ToUpperInvariant(), (r.OrderNumber.Length > 0 ? r.OrderNumber : r.Model).ToUpperInvariant(), r.Description.ToUpperInvariant()))
            .OrderBy(g => g.First().Manufacturer, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(g => g.First().Description, StringComparer.CurrentCultureIgnoreCase)
            .Select((g, i) =>
            {
                var r = g.First();
                return (IReadOnlyList<string>)
                [
                    (i + 1).ToString(CultureInfo.InvariantCulture), g.Sum(x => Quantity(doc, x)).ToString(CultureInfo.InvariantCulture), r.Description,
                    r.Manufacturer, r.Model, r.OrderNumber, string.Join(", ", g.Select(x => x.Reference).Order(NaturalComparer.Instance)),
                ];
            }).ToList();
        // Kablolar: aynı tip ve kesit bir satır, adet = toplam metre (uzunluğu girilmemişse kablo sayısı)
        foreach (var g in doc.Pages.SelectMany(p => p.Objects.OfType<CableObject>())
                     .GroupBy(c => (c.CableType.Trim().ToUpperInvariant(), c.Specification.ToUpperInvariant()))
                     .OrderBy(g => g.Key.Item1, StringComparer.CurrentCultureIgnoreCase).ThenBy(g => g.Key.Item2, StringComparer.Ordinal))
        {
            var c = g.First();
            var meters = g.Select(x => double.TryParse(x.Length.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var m) ? m : (double?)null).ToList();
            var quantity = meters.All(m => m is not null)
                ? $"{meters.Sum()!.Value.ToString("0.#", CultureInfo.InvariantCulture)} m"
                : $"{g.Count()} kablo";
            rows.Add([(rows.Count + 1).ToString(CultureInfo.InvariantCulture), quantity,
                $"Kablo {c.Specification}".Trim(), "", c.CableType, "", string.Join(", ", g.Select(x => x.Reference).Order(NaturalComparer.Instance))]);
        }
        return new("Malzeme listesi", ["Sıra", "Adet", "Açıklama", "Üretici", "Model", "Sipariş no", "Etiketler"], rows);
    }

    /// <summary>
    /// Klemens planı: klemens sembollerinin (X) her ucu için bağlı olduğu hedefler (etiket:pin), potansiyel ve kablo numarası.
    /// </summary>
    public static ReportTable TerminalPlan(ProjectDocument doc, ProjectNetwork network, ISymbolCatalog catalog)
    {
        var rows = new List<IReadOnlyList<string>>();
        var terminals = doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>().Select(d => (Page: p, Device: d)))
            .Where(x => x.Device.SymbolId.StartsWith("iec.terminal", StringComparison.Ordinal))
            .OrderBy(x => x.Device.Reference, NaturalComparer.Instance)
            .ThenBy(x => x.Device.TerminalNumber, NaturalComparer.Instance)
            .ThenBy(x => doc.Pages.IndexOf(x.Page)).ThenBy(x => x.Device.X);
        foreach (var (page, d) in terminals)
        {
            var targets = d.ConnectionPoints.Select(cp => Targets(doc, network, new PinRef(d.Id, cp.Id))).ToList();
            var pinA = new PinRef(d.Id, d.ConnectionPoints.ElementAtOrDefault(0)?.Id ?? "");
            rows.Add(
            [
                TerminalStrips.Designation(d), string.Join("/", d.ConnectionPoints.Select(cp => d.PinLabel(cp.Id))),
                targets.ElementAtOrDefault(0) ?? "", targets.ElementAtOrDefault(1) ?? "",
                network.PotentialOf(pinA)?.Name ?? "", WireNumbers(page, network, d.Id),
                network.LocationOf(page, d.X).ToString(),
                string.Join(" ", TerminalStrips.BridgedWith(page, d).Select(TerminalStrips.Designation).Order(NaturalComparer.Instance)),
                d.Description,
            ]);
        }
        return new("Klemens planı", ["Klemens", "Uçlar", "Üst / iç hedef", "Alt / dış hedef", "Potansiyel", "Kablo no", "Konum", "Köprü", "Açıklama"], rows);
    }

    /// <summary>Kablo listesi: her kablo bir satır (numara, kaynak, hedef, potansiyel, renk, kesit, tip).</summary>
    public static ReportTable CableList(ProjectDocument doc, ProjectNetwork network)
    {
        var rows = new List<IReadOnlyList<string>>();
        var cores = CableCores.ByWire(doc, network);
        foreach (var page in doc.Pages)
        {
            if (!network.Wires.TryGetValue(page, out var wires))
            {
                continue;
            }
            foreach (var w in wires.OrderBy(w => PageLayoutColumn(page, w, doc.Settings.Frame)).ThenBy(w => Math.Min(w.Start.Y, w.End.Y)))
            {
                var data = page.FindWireData(w.From, w.To);
                var potential = network.PotentialOf(w);
                rows.Add(
                [
                    data?.Number ?? "", EndName(doc, w.From), EndName(doc, w.To), potential?.Name ?? "",
                    cores.TryGetValue(w, out var core) && (data?.Color ?? "").Length == 0 && data?.ColorHidden != true ? core.Name : network.WireColor(page, w),
                    data is { CrossSection.Length: > 0 } ? data.CrossSection : core is not null ? core.Cable.CrossSection : "",
                    core is not null ? $"{core.Cable.Reference} {core.Cable.Specification}" : data?.CableType ?? "", network.LocationOf(page, Math.Min(w.Start.X, w.End.X)).ToString(),
                    data?.Description ?? "",
                ]);
            }
        }
        return new("Kablo listesi", ["Kablo no", "Kaynak", "Hedef", "Potansiyel", "Renk", "Kesit", "Kablo tipi", "Konum", "Açıklama"], rows);
    }

    /// <summary>
    /// Kablo planı (çok damarlı kablolar): her damar bir satır — kablo, tip, damar/kesit, uzunluk, nereden-nereye, damar adı,
    /// iki ucun bağlandığı cihaz pini, potansiyel ve şemadaki yeri. Kullanılmayan damarlar "yedek" satırı.
    /// </summary>
    public static ReportTable CablePlan(ProjectDocument doc, ProjectNetwork network)
    {
        var rows = new List<IReadOnlyList<string>>();
        foreach (var (page, cable, cores) in CableCores.All(doc, network).OrderBy(x => x.Cable.Reference, NaturalComparer.Instance))
        {
            foreach (var c in cores)
            {
                rows.Add(
                [
                    cable.Reference, cable.CableType, cable.Specification, cable.Length, cable.FromText, cable.ToText, c.Name,
                    c.Wire is null ? "yedek" : EndName(doc, c.Wire.From), c.Wire is null ? "" : EndName(doc, c.Wire.To),
                    c.Wire is null ? "" : network.PotentialOf(c.Wire)?.Name ?? "",
                    network.LocationOf(page, c.At?.X ?? cable.X1).ToString(),
                ]);
            }
        }
        return new("Kablo planı", ["Kablo", "Tip", "Damar x kesit", "Uzunluk (m)", "Nereden", "Nereye", "Damar", "Kaynak", "Hedef", "Potansiyel", "Konum"], rows);
    }

    /// <summary>
    /// Kablo etiketleri (etiket yazıcısı için): her kablo parçasının iki ucu için bir satır; etiket metni proje
    /// ayarındaki formatla, o parçanın kendi kaynak ve hedefinden üretilir. Etiketi boş kablolar atlanır.
    /// </summary>
    public static ReportTable WireMarkers(ProjectDocument doc, ProjectNetwork network)
    {
        var parts = doc.Settings.WireLabel.Parts;
        var rows = new List<IReadOnlyList<string>>();
        foreach (var page in doc.Pages)
        {
            if (!network.Wires.TryGetValue(page, out var wires))
            {
                continue;
            }
            foreach (var w in wires.OrderBy(w => PageLayoutColumn(page, w, doc.Settings.Frame)).ThenBy(w => Math.Min(w.Start.Y, w.End.Y)))
            {
                var context = WireLabelContext.Create(doc, network, page, w);
                var label = WireLabelFormatter.Format(parts, context).Text;
                if (label.Length == 0)
                {
                    continue;
                }
                var number = context.Data?.Number ?? string.Empty;
                var location = context.Location?.ToString() ?? string.Empty;
                foreach (var (side, end) in new[] { ("Kaynak", context.From), ("Hedef", context.To) })
                {
                    rows.Add([label, number, side, end.Name, context.Potential?.Name ?? string.Empty,
                        context.Data?.CrossSection ?? string.Empty, network.WireColor(page, w), location]);
                }
            }
        }
        return new("Kablo etiketleri", ["Etiket", "Kablo no", "Uç", "Bağlı uç", "Potansiyel", "Kesit", "Renk", "Konum"], rows);
    }

    /// <summary>PLC G/Ç listesi: PLC, modül ve sürücü kutularının giriş/çıkış pinleri, adres, işlev metni ve bağlı saha cihazı.</summary>
    public static ReportTable PlcIoList(ProjectDocument doc, ProjectNetwork network, ISymbolCatalog catalog)
    {
        var rows = new List<IReadOnlyList<string>>();
        var plcParts = doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>().Select(d => (Page: p, Device: d)))
            .Where(x => Plc.PlcChannels.HasChannels(x.Device))
            .OrderBy(x => x.Device.Reference, NaturalComparer.Instance).ThenBy(x => doc.Pages.IndexOf(x.Page)).ThenBy(x => x.Device.X);
        foreach (var (page, d) in plcParts)
        {
            foreach (var cp in d.ConnectionPoints.Where(c => c.Function is PinFunction.Input or PinFunction.Output))
            {
                var pin = new PinRef(d.Id, cp.Id);
                var connected = network.NetOf(pin) is not null && network.Wires.Values.SelectMany(x => x).Any(w => w.From == pin || w.To == pin);
                rows.Add(
                [
                    d.Reference, d.PinLabel(cp.Id), cp.Function == PinFunction.Input ? "Giriş" : "Çıkış", IoFunction(d, cp.Id),
                    connected ? Targets(doc, network, pin) : "", network.PotentialOf(pin)?.Name ?? "",
                    network.LocationOf(page, d.X).ToString(),
                ]);
            }
        }
        return new("PLC G/Ç listesi", ["PLC", "Adres / uç", "Tür", "İşlev", "Saha cihazı", "Potansiyel", "Konum"], rows);
    }

    /// <summary>Kanalın işlevi: pin işlev yazısı; tek kanallı PLC parçasında (yazı yoksa) parçanın açıklaması.</summary>
    private static string IoFunction(DeviceObject d, string pinId)
    {
        var text = d.PinText(pinId);
        if (text.Length > 0)
        {
            return Plc.PlcChannels.OneLine(text);
        }
        return d.ConnectionPoints.Count(c => c.Function is PinFunction.Input or PinFunction.Output) == 1 ? d.Description : string.Empty;
    }

    /// <summary>Bir pinin bağlı olduğu diğer cihaz uçları (aynı net, klemensler dahil): "-K1:A1, -S2:14".</summary>
    public static string ConnectedTo(ProjectDocument doc, ProjectNetwork network, PinRef pin) => Targets(doc, network, pin);

    private static int PageLayoutColumn(Page page, WireConnection w, FrameStyle frame) => Rendering.PageLayout.ColumnAt(page, Math.Min(w.Start.X, w.End.X), frame);

    /// <summary>Bir pinin bağlı olduğu diğer cihaz pinleri (aynı net, klemensler dahil): "-K1:A1, -S2:14".</summary>
    private static string Targets(ProjectDocument doc, ProjectNetwork network, PinRef pin)
    {
        if (network.NetOf(pin) is not { } net)
        {
            return string.Empty;
        }
        var names = network.PinsInNet(net)
            .Where(p => p.OwnerId != pin.OwnerId)
            .Select(p => (Pin: p, Obj: network.PageOf.TryGetValue(p.OwnerId, out var pg) ? pg.Find(p.OwnerId) : null))
            .Where(x => x.Obj is DeviceObject)
            .Select(x => EndName(doc, x.Pin))
            .Distinct()
            .Order(NaturalComparer.Instance)
            .ToList();
        return string.Join(", ", names);
    }

    private static string WireNumbers(Page page, ProjectNetwork network, Guid owner) =>
        string.Join(" ", (network.Wires.TryGetValue(page, out var ws) ? ws : [])
            .Where(w => w.Involves(owner))
            .Select(w => page.FindWireData(w.From, w.To)?.Number)
            .Where(n => !string.IsNullOrEmpty(n))
            .Distinct());

    public static string EndName(ProjectDocument doc, PinRef pin)
    {
        var obj = doc.Pages.Select(p => p.Find(pin.OwnerId)).FirstOrDefault(o => o is not null);
        return obj switch
        {
            DeviceObject d => $"{d.Reference}:{d.PinLabel(pin.PinId)}",
            PotentialObject p => p.Name,
            PageLinkObject l => $"→{l.Name}",
            JunctionObject => "düğüm",
            _ => pin.PinId,
        };
    }
}

/// <summary>"-K2" &lt; "-K10" sıralaması (sayılar sayı olarak karşılaştırılır).</summary>
public sealed class NaturalComparer : IComparer<string>
{
    public static NaturalComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        if (x is null || y is null)
        {
            return string.Compare(x, y, StringComparison.Ordinal);
        }
        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
            {
                var si = i;
                var sj = j;
                while (i < x.Length && char.IsDigit(x[i])) { i++; }
                while (j < y.Length && char.IsDigit(y[j])) { j++; }
                var a = x.AsSpan(si, i - si).TrimStart('0');
                var b = y.AsSpan(sj, j - sj).TrimStart('0');
                var c = a.Length != b.Length ? a.Length.CompareTo(b.Length) : a.SequenceCompareTo(b);
                if (c != 0)
                {
                    return c;
                }
            }
            else
            {
                var c = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                if (c != 0)
                {
                    return c;
                }
                i++;
                j++;
            }
        }
        return (x.Length - i).CompareTo(y.Length - j);
    }
}

/// <summary>Sipariş listesi kalemi (myg-siparis/1).</summary>
public sealed record OrderItem(string Category, string Brand, string Model, string OrderNumber, string Description, double Quantity, string Unit, IReadOnlyList<string> References)
{
    public const string MissingCategory = "Bilgisi eksik";

    /// <summary>Siparişte kullanılacak ürün kodu: sipariş no, yoksa model.</summary>
    public string Code => OrderNumber.Length > 0 ? OrderNumber : Model;
}
