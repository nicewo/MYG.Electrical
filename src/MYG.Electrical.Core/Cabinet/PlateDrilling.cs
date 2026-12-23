using System.Globalization;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>Montaj plakasında bir delik: merkez plakanın sol-üst köşesinden (gerçek mm).</summary>
public sealed record PlateHole(Page Page, PanelEnclosureObject Enclosure, DrawingObject Owner, string Kind, string Label, double X, double Y, double Diameter);

/// <summary>
/// Montaj plakası delik planı: ray ve kanal vida delikleri (proje ayarındaki aralıklarla, uçlardan içeride, eşit
/// aralıklı) ve plakaya vidalı cihazların bağlantı delikleri (cihaz ölçüsündeki delik aralığı; girilmemişse uyarı).
/// Kapak sayfaları hariç.
/// </summary>
public static class PlateDrilling
{
    /// <summary>Uzunluk boyunca vida konumları: iki uçtan <paramref name="end"/> içeride, aralık en çok <paramref name="pitch"/>, eşit bölünmüş.</summary>
    public static IReadOnlyList<double> Stations(double length, double end, double pitch)
    {
        if (length <= 0)
        {
            return [];
        }
        if (length <= 2 * end + 1)
        {
            return [length / 2];
        }
        var span = length - 2 * end;
        var gaps = Math.Max(1, (int)Math.Ceiling(span / Math.Max(10, pitch) - 1e-9));
        return Enumerable.Range(0, gaps + 1).Select(i => Math.Round(end + span * i / gaps, 1)).ToList();
    }

    public static IReadOnlyList<PlateHole> OnPage(ProjectDocument doc, Page page, out IReadOnlyList<PanelDeviceObject> missing)
    {
        var holes = new List<PlateHole>();
        var miss = new List<PanelDeviceObject>();
        missing = miss;
        if (page.PanelFront || PanelGeometry.Enclosure(page) is not { PaperPerMm: > 0 } enc)
        {
            return holes;
        }
        var s = doc.Settings.PlateDrill;
        var k = enc.PaperPerMm;
        var plate = enc.PlateBounds;
        (double X, double Y) Real(double px, double py) => (Math.Round((px - plate.X) / k, 1), Math.Round((py - plate.Y) / k, 1));

        void Along(PanelBox box, string kind, string label, double end, double pitch)
        {
            var horizontal = box.Width >= box.Height;
            var length = (horizontal ? box.Width : box.Height) / k;
            foreach (var t in Stations(length, end, pitch))
            {
                var (x, y) = horizontal
                    ? Real(box.X + t * k, box.Y + box.Height / 2)
                    : Real(box.X + box.Width / 2, box.Y + t * k);
                holes.Add(new PlateHole(page, enc, box, kind, label, x, y, s.HoleMm));
            }
        }

        foreach (var rail in page.Objects.OfType<PanelRailObject>())
        {
            Along(rail, "Ray", $"{rail.ProfileText} {PanelGeometry.RealLength(page, rail):0} mm", s.RailEndMm, s.RailPitchMm);
        }
        foreach (var duct in page.Objects.OfType<PanelDuctObject>())
        {
            Along(duct, "Kanal", $"{duct.SizeText} {PanelGeometry.RealLength(page, duct):0} mm", s.DuctEndMm, s.DuctPitchMm);
        }
        foreach (var d in page.Objects.OfType<PanelDeviceObject>().Where(d => d.Mount == MountType.Plate))
        {
            var fp = DeviceRegistry.Find(doc, d.Reference)?.Footprint;
            if (fp is not { HasHoles: true })
            {
                miss.Add(d);
                continue;
            }
            var (px, py) = d.Turned ? (fp.HolePitchY, fp.HolePitchX) : (fp.HolePitchX, fp.HolePitchY);
            var c = d.Bounds.Center;
            var dia = fp.HoleDiameter > 0 ? fp.HoleDiameter : s.HoleMm;
            var xs = px > 0 ? new[] { -px / 2, px / 2 } : [0.0];
            var ys = py > 0 ? new[] { -py / 2, py / 2 } : [0.0];
            foreach (var dy in ys)
            {
                foreach (var dx in xs)
                {
                    var (x, y) = Real(c.X + dx * k, c.Y + dy * k);
                    holes.Add(new PlateHole(page, enc, d, "Cihaz", d.Reference, x, y, dia));
                }
            }
        }
        return holes.OrderBy(h => h.Y).ThenBy(h => h.X).ToList();
    }

    public static IReadOnlyList<PlateHole> All(ProjectDocument doc, out IReadOnlyList<(Page Page, PanelDeviceObject Device)> missing)
    {
        var list = new List<PlateHole>();
        var miss = new List<(Page, PanelDeviceObject)>();
        foreach (var page in doc.Pages.Where(p => PanelGeometry.IsPanelPage(p) && !p.PanelFront))
        {
            list.AddRange(OnPage(doc, page, out var m));
            miss.AddRange(m.Select(d => (page, d)));
        }
        missing = miss;
        return list;
    }

    /// <summary>Plaka cihazı bulgusu: bağlantı delik aralığı girilmemiş (uyarı).</summary>
    public static IEnumerable<PanelIssue> Check(ProjectDocument doc, Page page)
    {
        OnPage(doc, page, out var missing);
        return missing.Select(d => new PanelIssue(PanelIssueSeverity.Warning,
            $"{d.Reference}: plakaya vidalı cihazın bağlantı delikleri girilmemiş (cihaz ölçüsünde delik aralığı, katalogdaki 'mounting holes').",
            page.Name, d.Id));
    }

    public static string Mm(double v) => v.ToString("0.#", CultureInfo.GetCultureInfo("tr-TR"));
}
