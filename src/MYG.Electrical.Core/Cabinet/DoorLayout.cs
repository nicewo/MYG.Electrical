using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>
/// Kapak (ön yüz) dizilimi: cihazlar satır satır, her satır yatayda ortalı. Sıra: büyük cihazlar (HMI, büyük ekran) →
/// DIN ölçü aletleri / kontrol cihazları → sinyal lambaları → butonlar, seçiciler, acil stop (acil stop satır sonunda).
/// Ölçüler atölye pratiğidir (standart değildir): kenar payı 50 mm, 22 mm cihazlarda en az 40 mm merkez aralığı,
/// satırlar arasında etiket plakası için 25 mm.
/// </summary>
public static class DoorLayout
{
    public const double EdgeMm = 50;
    public const double PilotPitchMm = 40;
    public const double RowGapMm = 25;
    public const double BigGapMm = 30;

    private enum Group { Big, Instrument, Lamp, Operator, EStop }

    private static Group Classify(ProjectDocument doc, PanelDeviceObject d, double realW)
    {
        var key = DeviceRegistry.Find(doc, d.Reference) is { } r ? FootprintEstimator.Key(doc, r) : d.Caption.ToLowerInvariant();
        if (realW > 100)
        {
            return Group.Big;
        }
        if (key.Contains("estop") || key.Contains("acil"))
        {
            return Group.EStop;
        }
        if (realW >= 45)
        {
            return Group.Instrument;
        }
        // "Kumanda ve Sinyal" kategorisi butonlarda da var: lamba yalnız lamba/lamp sözcüğünden tanınır
        return key.Contains("lamp") || key.Contains("lamba") || key.Contains("pilot light")
            ? Group.Lamp
            : Group.Operator;
    }

    /// <summary>Sayfadaki kapak cihazlarının yeni konumları (kağıt mm, sol-üst köşe). Kapak yoksa boş.</summary>
    public static IReadOnlyList<(PanelDeviceObject Device, double X, double Y)> Arrange(ProjectDocument doc, Page page, IEnumerable<PanelDeviceObject>? devices = null)
    {
        var result = new List<(PanelDeviceObject, double, double)>();
        if (PanelGeometry.Enclosure(page) is not { PaperPerMm: > 0 } door)
        {
            return result;
        }
        var k = door.PaperPerMm;
        var items = (devices ?? page.Objects.OfType<PanelDeviceObject>().Where(d => d.Mount == MountType.Door))
            .Select(d => (Device: d, W: d.Width / k, H: d.Height / k))
            .Select(x => (x.Device, x.W, x.H, Group: Classify(doc, x.Device, x.W)))
            .ToList();
        var usable = door.RealWidthMm - 2 * EdgeMm;
        var y = EdgeMm;

        void Rows(IEnumerable<(PanelDeviceObject Device, double W, double H, Group Group)> group, Func<double, double> pitchOf)
        {
            var list = group.ToList();
            var i = 0;
            while (i < list.Count)
            {
                // Satıra sığan kadar al
                var row = new List<(PanelDeviceObject Device, double W, double H, Group Group)>();
                var width = 0.0;
                while (i < list.Count)
                {
                    var pitch = pitchOf(list[i].W);
                    if (row.Count > 0 && width + pitch > usable)
                    {
                        break;
                    }
                    row.Add(list[i]);
                    width += pitch;
                    i++;
                }
                var x = EdgeMm + Math.Max(0, (usable - width) / 2);
                var rowH = row.Max(r => r.H);
                foreach (var r in row)
                {
                    var pitch = pitchOf(r.W);
                    var cx = x + pitch / 2;
                    var cy = y + rowH / 2;
                    result.Add((r.Device, door.X + (cx - r.W / 2) * k, door.Y + (cy - r.H / 2) * k));
                    x += pitch;
                }
                y += rowH + RowGapMm;
            }
        }

        static string Ref((PanelDeviceObject Device, double W, double H, Group Group) x) => x.Device.Reference;
        var byRef = Reports.NaturalComparer.Instance;
        Rows(items.Where(x => x.Group == Group.Big).OrderBy(Ref, byRef), w => w + BigGapMm);
        Rows(items.Where(x => x.Group == Group.Instrument).OrderBy(Ref, byRef), w => w + BigGapMm);
        Rows(items.Where(x => x.Group == Group.Lamp).OrderBy(Ref, byRef), w => Math.Max(PilotPitchMm, w + 10));
        // Butonlar ve seçiciler, acil stop satırın sonunda
        Rows(items.Where(x => x.Group == Group.Operator).OrderBy(Ref, byRef).Concat(items.Where(x => x.Group == Group.EStop).OrderBy(Ref, byRef)),
            w => Math.Max(PilotPitchMm, w + 10));
        return result;
    }
}
