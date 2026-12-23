using System.Globalization;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>Bir malzeme için kesim planı özeti.</summary>
public sealed record CutGroup(string Material, string Size, IReadOnlyList<double> Pieces, int Bars, double WasteMm)
{
    public double TotalMm => Pieces.Sum();
}

/// <summary>Pano malzeme listesi (BOM) ve ray/kanal kesim listesi.</summary>
public static class PanelReports
{
    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<Page> PanelPages(ProjectDocument doc) => doc.Pages.Where(PanelGeometry.IsPanelPage);

    /// <summary>Ray ve kanal parçalarının kesim planı: malzeme+ölçü başına, en uzun parça önce yerleştirilir (FFD), kesim payı dahil.</summary>
    public static IReadOnlyList<CutGroup> CutPlan(ProjectDocument doc)
    {
        var pieces = new List<(string Material, string Size, double Length)>();
        foreach (var page in PanelPages(doc))
        {
            pieces.AddRange(page.Objects.OfType<PanelRailObject>().Select(r => ("DIN ray", r.ProfileText, PanelGeometry.RealLength(page, r))));
            pieces.AddRange(page.Objects.OfType<PanelDuctObject>().Select(k => ("Kablo kanalı", k.SizeText, PanelGeometry.RealLength(page, k))));
        }
        return pieces.GroupBy(p => (p.Material, p.Size))
            .OrderBy(g => g.Key.Material == "DIN ray" ? 0 : 1).ThenBy(g => g.Key.Size, NaturalComparer.Instance)
            .Select(g =>
            {
                var lengths = g.Select(p => p.Length).OrderByDescending(l => l).ToList();
                var (bars, waste) = Pack(lengths);
                return new CutGroup(g.Key.Material, g.Key.Size, lengths, bars, waste);
            }).ToList();
    }

    /// <summary>First-fit decreasing; stok boyundan uzun parça birden çok boy sayılır.</summary>
    internal static (int Bars, double Waste) Pack(IReadOnlyList<double> lengths)
    {
        var bins = new List<double>();   // her boyda kalan uzunluk
        var extraBars = 0;
        var extraWaste = 0.0;
        foreach (var length in lengths.OrderByDescending(l => l))
        {
            var need = length + PanelGeometry.KerfMm;
            if (need > PanelGeometry.StockLengthMm)
            {
                var bars = (int)Math.Ceiling(need / PanelGeometry.StockLengthMm);
                extraBars += bars;
                extraWaste += bars * PanelGeometry.StockLengthMm - need;
                continue;
            }
            var i = bins.FindIndex(rest => rest + 1e-9 >= need);
            if (i >= 0)
            {
                bins[i] -= need;
            }
            else
            {
                bins.Add(PanelGeometry.StockLengthMm - need);
            }
        }
        return (bins.Count + extraBars, bins.Sum() + extraWaste);
    }

    public static ReportTable CutList(ProjectDocument doc)
    {
        var rows = CutPlan(doc).Select(g => (IReadOnlyList<string>)
        [
            g.Material, g.Size, g.Pieces.Count.ToString(CultureInfo.InvariantCulture),
            string.Join("; ", g.Pieces.GroupBy(l => l).OrderByDescending(x => x.Key).Select(x => $"{x.Count()} x {N(x.Key)}")),
            N(g.TotalMm), N(PanelGeometry.StockLengthMm), g.Bars.ToString(CultureInfo.InvariantCulture), N(g.WasteMm),
        ]).ToList();
        return new("Ray ve kanal kesim listesi",
            ["Malzeme", "Ölçü", "Parça adedi", "Parça boyları (mm)", "Toplam (mm)", "Stok boyu (mm)", "Gereken boy", "Fire (mm)"], rows);
    }

    /// <summary>Panodaki durumuna göre cihaz kayıtları (şemada yerleşimi olanlar).</summary>
    public static IEnumerable<(DeviceRecord Record, string Mount, string Status, int Quantity)> DeviceLines(ProjectDocument doc)
    {
        var placed = PanelPlacement.PlacedReferences(doc);
        foreach (var r in doc.Devices.Where(r => !string.IsNullOrWhiteSpace(r.Reference) && DeviceRegistry.Placements(doc, r.Reference).Any())
                     .OrderBy(r => r.Reference, NaturalComparer.Instance))
        {
            var resolved = FootprintEstimator.Resolve(doc, r);
            var mount = resolved is { IsValid: true } fp ? Footprint.MountText(fp.Mount) : string.Empty;
            var status = resolved is not { IsValid: true } ? (FootprintEstimator.IsFieldDevice(doc, r) ? "Saha cihazı" : "Ölçü yok")
                : resolved.Mount == MountType.Door ? "Kapakta"
                : placed.Contains(r.Reference) ? "Panoda" : "Yerleştirilmemiş";
            yield return (r, mount, status, PanelPlacement.UnitCount(doc, r));
        }
    }

    public static ReportTable Bom(ProjectDocument doc)
    {
        var rows = new List<IReadOnlyList<string>>();
        var groups = DeviceLines(doc)
            .GroupBy(x => (x.Record.Manufacturer.ToUpperInvariant(), (x.Record.OrderNumber.Length > 0 ? x.Record.OrderNumber : x.Record.Model).ToUpperInvariant(),
                x.Record.Description.ToUpperInvariant(), x.Mount, x.Status))
            .OrderBy(g => g.First().Record.Manufacturer, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(g => g.First().Record.Description, StringComparer.CurrentCultureIgnoreCase);
        foreach (var g in groups)
        {
            var r = g.First().Record;
            rows.Add([
                (rows.Count + 1).ToString(CultureInfo.InvariantCulture), g.Sum(x => x.Quantity).ToString(CultureInfo.InvariantCulture), r.Description,
                r.Manufacturer, r.Model, r.OrderNumber, string.Join(", ", g.Select(x => x.Record.Reference).Order(NaturalComparer.Instance)),
                g.Key.Mount, g.Key.Status,
            ]);
        }
        void Add(string description, int qty, string note) =>
            rows.Add([(rows.Count + 1).ToString(CultureInfo.InvariantCulture), qty.ToString(CultureInfo.InvariantCulture), description, string.Empty, string.Empty, string.Empty, note, string.Empty, "Pano malzemesi"]);

        foreach (var page in PanelPages(doc))
        {
            if (PanelGeometry.Enclosure(page) is { } e)
            {
                Add($"{e.Name} {N(e.RealWidthMm)}x{N(e.RealHeightMm)}x{N(e.DepthMm)} mm", 1, page.Name);
                Add($"Montaj plakası {N(e.PlateWidthMm)}x{N(e.PlateHeightMm)} mm", 1, page.Name);
            }
        }
        foreach (var g in CutPlan(doc))
        {
            Add($"{g.Material} {g.Size} ({N(PanelGeometry.StockLengthMm)} mm boy)", g.Bars, $"{g.Pieces.Count} parça, toplam {N(g.TotalMm)} mm");
        }
        return new("Pano malzeme listesi", ["Sıra", "Adet", "Açıklama", "Üretici", "Model", "Sipariş no", "Etiketler", "Montaj", "Durum"], rows);
    }

    /// <summary>Cihaz etiketi (yazdırılıp panoda cihazın yanına yapıştırılır): etiket, açıklama, üretici/model, nerede.</summary>
    public static ReportTable DeviceLabels(ProjectDocument doc)
    {
        var placed = PanelPlacement.PlacedReferences(doc);
        var rows = DeviceLines(doc)
            .Where(l => l.Status != "Saha cihazı")
            .Select(l => (IReadOnlyList<string>)
            [
                l.Record.Reference, l.Record.Description, string.Join(" ", new[] { l.Record.Manufacturer, l.Record.Model }.Where(t => t.Length > 0)),
                l.Mount, l.Status == "Kapakta" ? "Kapak" : placed.Contains(l.Record.Reference) ? "Pano" : "Yerleşmedi",
            ])
            .ToList();
        return new("Cihaz etiketleri", ["Etiket", "Açıklama", "Üretici / model", "Montaj", "Yeri"], rows);
    }

    /// <summary>Klemens etiketi: her klemens için şerit adı, klemens numarası ve baskıya hazır "şerit:numara" metni.</summary>
    public static ReportTable TerminalLabels(ProjectDocument doc)
    {
        var rows = new List<IReadOnlyList<string>>();
        var strips = doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>()).Where(Devices.TerminalStrips.IsTerminal)
            .Select(d => d.Reference).Distinct(DeviceRegistry.ReferenceComparer).OrderBy(r => r, NaturalComparer.Instance);
        foreach (var strip in strips)
        {
            foreach (var (page, t) in Devices.TerminalStrips.Terminals(doc, strip)
                         .OrderBy(x => x.Terminal.TerminalNumber, NaturalComparer.Instance))
            {
                rows.Add([strip, t.TerminalNumber, $"{strip}:{t.TerminalNumber}", page.Name]);
            }
        }
        return new("Klemens etiketleri", ["Klemens şeridi", "Klemens no", "Etiket", "Sayfa"], rows);
    }

    /// <summary>Pano kablo listesi: yerleşimdeki iki cihaz arasındaki her şema kablosu için tahmini boy ve geçtiği kanallar.</summary>
    public static ReportTable Wires(ProjectDocument doc, Network.ProjectNetwork network)
    {
        var (wires, _) = PanelWiring.Estimate(doc, network);
        var rows = wires
            .OrderBy(w => w.Number, NaturalComparer.Instance).ThenBy(w => w.From, NaturalComparer.Instance)
            .Select(w => (IReadOnlyList<string>)
            [
                w.Number, w.From, w.To, string.IsNullOrWhiteSpace(w.CrossSection) ? $"{N(PanelWiring.DefaultCrossSectionMm2)} (varsayılan)" : w.CrossSection,
                N(w.LengthMm), w.DuctFrom, w.DuctTo,
            ]).ToList();
        return new("Pano kablo listesi (tahmini)", ["Kablo no", "Kaynak", "Hedef", "Kesit (mm²)", "Tahmini boy (mm)", "Kaynak kanalı", "Hedef kanalı"], rows);
    }

    /// <summary>Kanal doluluğu: kanaldan geçen kablo sayısı, kullanılan alan ve doluluk oranı.</summary>
    public static ReportTable DuctFill(ProjectDocument doc, Network.ProjectNetwork network)
    {
        var (_, fill) = PanelWiring.Estimate(doc, network);
        var rows = fill.Select(f => (IReadOnlyList<string>)
        [
            f.Page.Name, f.Duct.SizeText, f.Wires.ToString(CultureInfo.InvariantCulture), N(Math.Round(f.UsedMm2)), N(f.CapacityMm2),
            $"%{N(Math.Round(f.Ratio * 100))}", f.Ratio > 1 ? "Dolu — büyük kanal gerekli" : f.Ratio > PanelWiring.MaxFill ? "Yüksek" : "Uygun",
        ]).ToList();
        return new("Kanal doluluğu (tahmini)", ["Sayfa", "Kanal", "Kablo", "Kullanılan (mm²)", "Kapasite (mm²)", "Doluluk", "Durum"], rows);
    }

    /// <summary>
    /// Kapak delik/kesim tablosu: her kesim için merkez koordinatı kapağın sol-üst köşesinden (mm), şekil ve ölçü. Atölyede
    /// markalama / delme için; kesimi bilinmeyen kapak cihazları "ölçü girilmemiş" satırıyla gelir.
    /// </summary>
    public static ReportTable Cutouts(ProjectDocument doc)
    {
        var tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        var cutouts = DoorCutouts.All(doc, out var missing);
        var rows = cutouts.Select(c => (IReadOnlyList<string>)
        [
            c.Page.Name, c.Device.Reference, c.Device.Caption, c.Shape == Devices.CutoutShape.Round ? "Yuvarlak" : "Dikdörtgen", c.SizeText,
            c.X.ToString("0.#", tr), c.Y.ToString("0.#", tr), c.Standard ? "standart ölçü (katalogdan doğrulayın)" : "",
        ]).ToList();
        rows.AddRange(missing.Select(m => (IReadOnlyList<string>)[m.Page.Name, m.Device.Reference, m.Device.Caption, "", "", "", "", "kesim ölçüsü girilmemiş"]));
        return new("Kapak delik planı", ["Sayfa", "Etiket", "Cihaz", "Şekil", "Ölçü (mm)", "X (mm, soldan)", "Y (mm, üstten)", "Not"], rows);
    }

    /// <summary>Montaj plakası delik tablosu: tür (ray/kanal/cihaz), neye ait, çap, merkez (plakanın sol-üst köşesinden mm).</summary>
    public static ReportTable PlateHoles(ProjectDocument doc)
    {
        var holes = PlateDrilling.All(doc, out var missing);
        var rows = holes.Select(h => (IReadOnlyList<string>)
            [h.Page.Name, h.Kind, h.Label, $"Ø{PlateDrilling.Mm(h.Diameter)}", PlateDrilling.Mm(h.X), PlateDrilling.Mm(h.Y), ""]).ToList();
        rows.AddRange(missing.Select(m => (IReadOnlyList<string>)[m.Page.Name, "Cihaz", m.Device.Reference, "", "", "", "bağlantı delikleri girilmemiş"]));
        return new("Plaka delik planı", ["Sayfa", "Tür", "Ait olduğu", "Çap (mm)", "X (mm, soldan)", "Y (mm, üstten)", "Not"], rows);
    }
}
