using System.Globalization;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>Kapaktaki bir cihazın deliği/kesimi: gerçek mm, merkez kapağın sol-üst köşesinden.</summary>
public sealed record DoorCutout(
    Page Page, PanelEnclosureObject Door, PanelDeviceObject Device, CutoutShape Shape, double Width, double Height,
    double X, double Y, bool Standard)
{
    /// <summary>"Ø22,3" ya da "45 x 45".</summary>
    public string SizeText => Shape == CutoutShape.Round
        ? $"Ø{Width.ToString("0.#", Tr)}"
        : $"{Width.ToString("0.#", Tr)} x {Height.ToString("0.#", Tr)}";

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Kesimin kapak üzerindeki dikdörtgeni (gerçek mm, sol-üst köken).</summary>
    public Rect2D RealBounds => new(X - Width / 2, Y - (Shape == CutoutShape.Round ? Width : Height) / 2, Width, Shape == CutoutShape.Round ? Width : Height);
}

/// <summary>
/// Kapak delik/kesim planı. Kesim cihazın ölçü kaydından (katalog "panel cut-out") alınır; girilmemişse yalnız standart
/// ölçüler tahmin edilir: 22 mm buton/lamba/seçici/acil stop ailesi Ø22,3 mm delik; DIN kare ölçü aletleri ve kontrol
/// cihazları (IEC 61554 / DIN 43700) 48→45, 72→68, 96→92 mm kesim. HMI gibi ürüne özel kesimler tahmin edilmez.
/// </summary>
public static class DoorCutouts
{
    public const double PushbuttonHole = 22.3;

    /// <summary>DIN ön çerçeve ölçüsü → kesim ölçüsü (mm).</summary>
    private static readonly (double Front, double Cut)[] DinSizes = [(48, 45), (72, 68), (96, 92), (144, 138)];

    private static double? DinCut(double front) =>
        DinSizes.Where(s => Math.Abs(s.Front - front) <= 1).Select(s => (double?)s.Cut).FirstOrDefault();

    /// <summary>Kesim: kayıttaki değer, yoksa standart tahmin; bilinmiyorsa null.</summary>
    public static (CutoutShape Shape, double W, double H, bool Standard)? Resolve(ProjectDocument doc, DeviceRecord record)
    {
        var fp = FootprintEstimator.Resolve(doc, record);
        if (record.Footprint is { Cutout: not CutoutShape.None, CutoutWidth: > 0 } own)
        {
            return (own.Cutout, own.CutoutWidth, own.Cutout == CutoutShape.Round ? own.CutoutWidth : Math.Max(own.CutoutHeight, 0.1), false);
        }
        var key = FootprintEstimator.Key(doc, record);
        bool Has(params string[] words) => words.Any(key.Contains);
        if (Has("pushbutton", "estop", "buton", "button", "lamp", "lamba", "selector", "seçici", "acil", "pilot", "potans", "buzzer", "ikaz"))
        {
            return (CutoutShape.Round, PushbuttonHole, PushbuttonHole, true);
        }
        if (fp is { IsValid: true } && DinCut(fp.Width) is { } cw && DinCut(fp.Height) is { } ch)
        {
            return (CutoutShape.Rect, cw, ch, true);
        }
        return null;
    }

    /// <summary>Kapak sayfalarındaki bütün kesimler; <paramref name="missing"/> kesimi bilinmeyen kapak cihazları.</summary>
    public static IReadOnlyList<DoorCutout> All(ProjectDocument doc, out IReadOnlyList<(Page Page, PanelDeviceObject Device)> missing)
    {
        var list = new List<DoorCutout>();
        var miss = new List<(Page, PanelDeviceObject)>();
        foreach (var page in doc.Pages.Where(PanelGeometry.IsFrontPage))
        {
            var cutouts = OnPage(doc, page, out var m);
            list.AddRange(cutouts);
            miss.AddRange(m.Select(d => (page, d)));
        }
        missing = miss;
        return list;
    }

    /// <summary>Tek kapak sayfasının kesimleri (soldan sağa, yukarıdan aşağı).</summary>
    public static IReadOnlyList<DoorCutout> OnPage(ProjectDocument doc, Page page, out IReadOnlyList<PanelDeviceObject> missing)
    {
        var list = new List<DoorCutout>();
        var miss = new List<PanelDeviceObject>();
        missing = miss;
        if (PanelGeometry.Enclosure(page) is not { PaperPerMm: > 0 } door)
        {
            return list;
        }
        foreach (var d in page.Objects.OfType<PanelDeviceObject>().Where(d => d.Mount == MountType.Door))
        {
            if (DeviceRegistry.Find(doc, d.Reference) is not { } record || Resolve(doc, record) is not { } c)
            {
                miss.Add(d);
                continue;
            }
            var (w, h) = d.Turned && c.Shape == CutoutShape.Rect ? (c.H, c.W) : (c.W, c.H);
            var center = d.Bounds.Center;
            list.Add(new DoorCutout(page, door, d, c.Shape, w, h,
                Math.Round((center.X - door.X) / door.PaperPerMm, 1), Math.Round((center.Y - door.Y) / door.PaperPerMm, 1), c.Standard));
        }
        return list.OrderBy(c => Math.Round(c.Y / 5)).ThenBy(c => c.X).ToList();
    }

    /// <summary>Kesim bulguları: kapak dışı / kenara 15 mm'den yakın, iki kesim arası 5 mm'den az ya da çakışma, kesimi bilinmeyen cihaz.</summary>
    public static IEnumerable<PanelIssue> Check(ProjectDocument doc, Page page)
    {
        const double edge = 15, web = 5;
        var cutouts = OnPage(doc, page, out var missing);
        foreach (var d in missing)
        {
            yield return new PanelIssue(PanelIssueSeverity.Warning,
                $"{d.Reference}: kapak kesim ölçüsü bilinmiyor; cihaz ölçüsünde (Kesim şekli/ölçüsü) katalogdaki 'panel cut-out' değerini girin.", page.Name, d.Id);
        }
        foreach (var c in cutouts)
        {
            var r = c.RealBounds;
            if (r.Left < edge || r.Top < edge || r.Right > c.Door.RealWidthMm - edge || r.Bottom > c.Door.RealHeightMm - edge)
            {
                yield return new PanelIssue(PanelIssueSeverity.Warning,
                    $"{c.Device.Reference}: kesim kapak kenarına {edge:0} mm'den yakın ya da dışında (kapak kenarı bükümü / conta).", page.Name, c.Device.Id);
            }
        }
        for (var i = 0; i < cutouts.Count; i++)
        {
            for (var j = i + 1; j < cutouts.Count; j++)
            {
                var gap = Gap(cutouts[i], cutouts[j]);
                if (gap < web)
                {
                    yield return new PanelIssue(gap < 0 ? PanelIssueSeverity.Error : PanelIssueSeverity.Warning,
                        gap < 0
                            ? $"{cutouts[i].Device.Reference} ile {cutouts[j].Device.Reference} kesimleri üst üste biniyor."
                            : $"{cutouts[i].Device.Reference} ile {cutouts[j].Device.Reference} kesimleri arasında {gap:0.#} mm kalıyor (en az {web:0} mm sac köprüsü).",
                        page.Name, cutouts[i].Device.Id);
                }
            }
        }
    }

    /// <summary>İki kesim arasındaki en kısa sac mesafesi (mm); negatif: çakışma.</summary>
    public static double Gap(DoorCutout a, DoorCutout b)
    {
        if (a.Shape == CutoutShape.Round && b.Shape == CutoutShape.Round)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy) - a.Width / 2 - b.Width / 2;
        }
        var ra = a.RealBounds;
        var rb = b.RealBounds;
        var gx = Math.Max(rb.Left - ra.Right, ra.Left - rb.Right);
        var gy = Math.Max(rb.Top - ra.Bottom, ra.Top - rb.Bottom);
        if (gx >= 0 && gy >= 0)
        {
            return Math.Sqrt(gx * gx + gy * gy); // köşeden köşeye
        }
        return Math.Max(gx, gy); // izdüşümler çakışıyor: aradaki tek yön mesafesi (ikisi de negatifse çakışma)
    }
}
