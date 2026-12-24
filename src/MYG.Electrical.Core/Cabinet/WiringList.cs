using System.Globalization;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>Kablolama listesinde bir kablonun nerede döşendiği.</summary>
public enum WiringBundle
{
    /// <summary>İki uç aynı montaj plakasında.</summary>
    Plate,

    /// <summary>İki uç kapakta.</summary>
    Door,

    /// <summary>Kapak ile plaka arası (menteşe demeti).</summary>
    DoorToPlate,

    /// <summary>Uçlardan biri pano yerleşiminde değil (boy hesaplanamaz).</summary>
    NotPlaced,

    /// <summary>Uçlar ayrı pano sayfalarında (ayrı panolar).</summary>
    SeparatePages,
}

/// <summary>Bir kablonun teknisyen için bağlantı satırı.</summary>
/// <param name="FromCount">Nereden klemensine giren kablo sayısı (2: ikiz yüksük, 3+: klemens kataloğundan kontrol).</param>
/// <param name="ColorSuggested">Renk şemada yok, IEC 60204-1 önerisi.</param>
/// <param name="LengthMm">Kesilecek boy (uç payları dahil, 10 mm'ye yuvarlı); hesaplanamazsa null.</param>
/// <param name="DuctsConnected">Kanal ağı uçtan uca bağlı mı (değilse boyun bir kısmı kanal dışı tahmindir).</param>
public sealed record WiringRow(
    string Number, string FromDevice, string FromPin, int FromCount, string ToDevice, string ToPin, int ToCount,
    string CrossSection, string Color, bool ColorSuggested, double? LengthMm, WiringBundle Bundle, bool DuctsConnected)
{
    public string From => $"{FromDevice}:{FromPin}";

    public string To => $"{ToDevice}:{ToPin}";
}

/// <summary>
/// Kablolama listesi: şemadaki her cihazdan cihaza kablo için klemens düzeyinde uçlar, kesit, renk, kanal ağı üzerinden
/// kesim boyu, yüksük ve demet. Cihaza göre sıralıdır: teknisyen bir cihazın bütün kablolarını tek seferde bağlar.
/// </summary>
public static class WiringList
{
    /// <summary>Kapak–plaka kablolarında menteşe döngüsü payı (mm). Atölye pratiği; doğrulanmış standart değer değil.</summary>
    public const double HingeLoopMm = 300;

    public static IReadOnlyList<WiringRow> Build(ProjectDocument doc, ProjectNetwork network)
    {
        var devices = new Dictionary<Guid, DeviceObject>();
        foreach (var d in doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>()))
        {
            devices.TryAdd(d.Id, d);
        }
        var placed = PlacedDevices(doc);
        var wires = new List<(Page Page, WireConnection Wire, DeviceObject A, DeviceObject B)>();
        foreach (var page in doc.Pages)
        {
            if (!network.Wires.TryGetValue(page, out var list))
            {
                continue;
            }
            foreach (var w in list)
            {
                if (devices.TryGetValue(w.From.OwnerId, out var a) && devices.TryGetValue(w.To.OwnerId, out var b)
                    && !string.IsNullOrWhiteSpace(a.Reference) && !string.IsNullOrWhiteSpace(b.Reference)
                    && !string.Equals(a.Reference, b.Reference, StringComparison.OrdinalIgnoreCase))
                {
                    wires.Add((page, w, a, b));
                }
            }
        }
        // Aynı klemense giren kablo sayısı (2 ve üstü ikiz yüksük ister)
        // (çok parçalı cihazlarda parçalar ayrı nesnedir: klemens adı + etiketle sayılır)
        var perPin = wires.SelectMany(x => new[] { Key(x.A, x.Wire.From), Key(x.B, x.Wire.To) })
            .GroupBy(k => k, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        var rows = new List<WiringRow>();
        foreach (var (page, w, a0, b0) in wires)
        {
            var data = page.FindWireData(w.From, w.To);
            // Satır cihaz sırasına göre: küçük etiket "Nereden"
            var swap = NaturalComparer.Instance.Compare(a0.Reference, b0.Reference) > 0;
            var (a, pa, b, pb) = swap ? (b0, w.To, a0, w.From) : (a0, w.From, b0, w.To);
            var section = data?.CrossSection?.Trim() ?? string.Empty;
            var area = PanelWiring.ParseCrossSection(section);
            var (color, suggested) = ColorOf(network, page, w, area);
            var (length, bundle, connected) = Length(placed, a.Reference, b.Reference);
            rows.Add(new WiringRow(data?.Number ?? string.Empty, a.Reference, a.PinLabel(pa.PinId), perPin[Key(a, pa)],
                b.Reference, b.PinLabel(pb.PinId), perPin[Key(b, pb)], section, color, suggested, length, bundle, connected));
        }
        return rows
            .OrderBy(r => r.FromDevice, NaturalComparer.Instance).ThenBy(r => r.FromPin, NaturalComparer.Instance)
            .ThenBy(r => r.ToDevice, NaturalComparer.Instance).ThenBy(r => r.ToPin, NaturalComparer.Instance).ToList();
    }

    private static string Key(DeviceObject d, PinRef pin) => d.Reference + ":" + d.PinLabel(pin.PinId);

    /// <summary>
    /// Damar rengi: şemada / proje ayarında (PLC giriş-çıkış rengi) verilmişse o; yoksa IEC 60204-1 13.2.4 önerisi
    /// potansiyele göre: PE yeşil-sarı, N açık mavi, AC güç siyah (kesit ≥ 1,5), AC kumanda kırmızı, DC kumanda mavi.
    /// Potansiyeli bilinmeyen kabloya renk önerilmez.
    /// </summary>
    public static (string Color, bool Suggested) ColorOf(ProjectNetwork network, Page page, WireConnection wire, double areaMm2)
    {
        var given = network.WireColor(page, wire);
        if (given.Length > 0)
        {
            return (given, false);
        }
        if (network.PotentialOf(wire) is not { } pot)
        {
            return (string.Empty, false);
        }
        var voltage = pot.Voltage?.ToUpperInvariant() ?? string.Empty;
        var suggestion = pot.Kind switch
        {
            PotentialKind.PE => "GNYE",
            PotentialKind.N => "BU",
            PotentialKind.L1 or PotentialKind.L2 or PotentialKind.L3 => areaMm2 >= 1.5 ? "BK" : "RD",
            PotentialKind.DcPositive or PotentialKind.DcNegative => "BU",
            PotentialKind.Communication => string.Empty,
            _ when voltage.Contains("DC", StringComparison.Ordinal) || voltage.Contains("V=", StringComparison.Ordinal) => "BU",
            _ when voltage.Contains("AC", StringComparison.Ordinal) || voltage.Contains('~') => "RD",
            _ => string.Empty,
        };
        return (suggestion, suggestion.Length > 0);
    }

    /// <summary>DIN 46228-4 yüksük renk kodu (IEC 60757 kısaltması); bilinmeyen kesitte boş.</summary>
    public static string FerruleColor(double areaMm2) => areaMm2 switch
    {
        0.5 => "WH",
        0.75 => "GY",
        1 => "RD",
        1.5 => "BK",
        2.5 => "BU",
        4 => "GY",
        6 => "YE",
        10 => "RD",
        16 => "BU",
        25 => "YE",
        35 => "RD",
        50 => "BU",
        _ => string.Empty,
    };

    /// <summary>Yüksük metni, ör. "1,5 BK" (kesit mm² ve DIN 46228-4 rengi).</summary>
    public static string Ferrule(double areaMm2)
    {
        var color = FerruleColor(areaMm2);
        var size = areaMm2.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR"));
        return color.Length > 0 ? $"{size} {color}" : size;
    }

    private sealed record Placed(Page Page, PanelDeviceObject Device);

    private static Dictionary<string, Placed> PlacedDevices(ProjectDocument doc)
    {
        var map = new Dictionary<string, Placed>(StringComparer.OrdinalIgnoreCase);
        foreach (var page in doc.Pages.Where(PanelGeometry.IsPanelPage))
        {
            foreach (var d in page.Objects.OfType<PanelDeviceObject>().Where(d => d.Reference.Length > 0))
            {
                map.TryAdd(d.Reference, new Placed(page, d));
            }
        }
        return map;
    }

    private static (double? Length, WiringBundle Bundle, bool Connected) Length(Dictionary<string, Placed> placed, string a, string b)
    {
        if (!placed.TryGetValue(a, out var pa) || !placed.TryGetValue(b, out var pb))
        {
            return (null, WiringBundle.NotPlaced, true);
        }
        if (ReferenceEquals(pa.Page, pb.Page))
        {
            var page = pa.Page;
            var route = PanelWiring.Route(Ducts(page), pa.Device.Bounds.Center, pb.Device.Bounds.Center, Tolerance(page));
            var bundle = page.PanelFront ? WiringBundle.Door : WiringBundle.Plate;
            return (Round(PanelGeometry.ToReal(page, route.Paper) + 2 * PanelWiring.EndSlackMm), bundle, route.Connected);
        }
        if (pa.Page.PanelFront == pb.Page.PanelFront)
        {
            return (null, WiringBundle.SeparatePages, true);
        }
        // Kapak–plaka: plakada kanal ağıyla menteşe tarafına (sol kenar, orta yükseklik), menteşe döngüsü, kapakta cihaza
        var (door, plate) = pa.Page.PanelFront ? (pa, pb) : (pb, pa);
        var plateLength = 0.0;
        var connected = true;
        var exitY = 0.0;
        if (PanelGeometry.Enclosure(plate.Page) is { } pe)
        {
            var bounds = pe.PlateBounds;
            var exit = new Point2D(bounds.Left, bounds.Center.Y);
            var route = PanelWiring.Route(Ducts(plate.Page), plate.Device.Bounds.Center, exit, Tolerance(plate.Page));
            plateLength = PanelGeometry.ToReal(plate.Page, route.Paper);
            connected = route.Connected;
            exitY = PanelGeometry.ToReal(plate.Page, exit.Y - pe.Y);
        }
        var doorLength = 0.0;
        if (PanelGeometry.Enclosure(door.Page) is { } de)
        {
            var c = door.Device.Bounds.Center;
            var x = PanelGeometry.ToReal(door.Page, c.X - de.X);
            var y = PanelGeometry.ToReal(door.Page, c.Y - de.Y);
            doorLength = x + Math.Abs(y - exitY);
        }
        return (Round(plateLength + HingeLoopMm + doorLength + 2 * PanelWiring.EndSlackMm), WiringBundle.DoorToPlate, connected);
    }

    private static IReadOnlyList<PanelDuctObject> Ducts(Page page) => page.Objects.OfType<PanelDuctObject>().ToList();

    private static double Tolerance(Page page) => PanelGeometry.ToPaper(page, PanelWiring.JoinToleranceMm);

    private static double Round(double mm) => Math.Round(mm / 10) * 10;

    public static string BundleText(WiringBundle bundle) => bundle switch
    {
        WiringBundle.Plate => "Plaka",
        WiringBundle.Door => "Kapak",
        WiringBundle.DoorToPlate => "Kapak–plaka",
        WiringBundle.SeparatePages => "Ayrı panolar",
        _ => "Yerleşmemiş",
    };

    /// <summary>Rapor tablosu. "2×" ikiz yüksük (aynı klemense iki kablo; 3× ve üstü klemens kataloğundan kontrol edilmeli), "*" renk önerisi, "~" kanallar bağlı değil.</summary>
    public static ReportTable Table(ProjectDocument doc, ProjectNetwork network)
    {
        static string End(string text, int count) => count > 1 ? $"{text} ({count}×)" : text;
        var rows = Build(doc, network).Select(r => (IReadOnlyList<string>)
        [
            r.Number, End(r.From, r.FromCount), End(r.To, r.ToCount),
            r.CrossSection.Length > 0 ? r.CrossSection : PanelWiring.DefaultCrossSectionMm2.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR")) + "*",
            r.ColorSuggested ? r.Color + "*" : r.Color,
            r.LengthMm is { } l ? (r.DuctsConnected ? "" : "~") + l.ToString("0", CultureInfo.InvariantCulture) : "",
            Ferrule(PanelWiring.ParseCrossSection(r.CrossSection)),
            BundleText(r.Bundle),
        ]).ToList();
        return new("Kablolama listesi", ["Kablo no", "Nereden", "Nereye", "Kesit", "Renk", "Boy (mm)", "Yüksük", "Demet"], rows);
    }

    /// <summary>
    /// WAGO Smart Script veri içe aktarması için kablo ucu etiketleri: her kablonun iki ucu ayrı satır, etiketin
    /// takılacağı cihaz ve klemense göre sıralı (teknisyen bir cihazdaki bütün etiketleri art arda alır).
    /// "Etiket" tek satırlık metindir: kablo numarası, numara yoksa karşı uç adresi (hedef adresleme).
    /// "Satır 1" / "Satır 2" iki satırlı etiket içindir: kablo no (yoksa bu uç) ve karşı uç.
    /// </summary>
    public static ReportTable SmartScriptMarkers(ProjectDocument doc, ProjectNetwork network)
    {
        var ends = new List<(string Device, string Pin, string Number, string Here, string There, WiringRow Row)>();
        foreach (var r in Build(doc, network))
        {
            ends.Add((r.FromDevice, r.FromPin, r.Number, r.From, r.To, r));
            ends.Add((r.ToDevice, r.ToPin, r.Number, r.To, r.From, r));
        }
        var rows = ends
            .OrderBy(e => e.Device, NaturalComparer.Instance).ThenBy(e => e.Pin, NaturalComparer.Instance)
            .ThenBy(e => e.There, NaturalComparer.Instance)
            .Select(e => (IReadOnlyList<string>)
            [
                e.Number.Length > 0 ? e.Number : e.There,
                e.Number.Length > 0 ? e.Number : e.Here,
                e.There,
                e.Number, e.Here, e.There, e.Row.CrossSection, e.Row.Color,
            ]).ToList();
        return new("Smart Script", ["Etiket", "Satir 1", "Satir 2", "Kablo no", "Bu uc", "Karsi uc", "Kesit", "Renk"], rows);
    }
}
