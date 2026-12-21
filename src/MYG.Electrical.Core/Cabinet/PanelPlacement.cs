using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>Otomatik yerleşimin sonucu: eklenecek nesneler ve yerleşemeyen cihazlar.</summary>
public sealed record AutoPlaceResult(IReadOnlyList<DrawingObject> Objects, int PlacedCount, IReadOnlyList<string> NotPlaced);

/// <summary>
/// Şemadaki cihazların panoya yerleştirilmesi: yerleştirilmemiş cihaz listesi, ray üzerinde en yakın boş yere oturtma
/// ve otomatik yerleşim. Hesaplar saf fonksiyondur; nesneleri oturum (geri alma ile) ekler.
/// </summary>
public static class PanelPlacement
{
    /// <summary>Kapak/ön yüz cihazı değil, ölçüsü olan ve şemada yerleşimi bulunan cihaz.</summary>
    private static bool InSchematic(ProjectDocument doc, DeviceRecord r) =>
        !string.IsNullOrWhiteSpace(r.Reference) && DeviceRegistry.Placements(doc, r.Reference).Any();

    /// <summary>Herhangi bir pano sayfasına yerleştirilmiş etiketler.</summary>
    public static HashSet<string> PlacedReferences(ProjectDocument doc) =>
        doc.Pages.Where(PanelGeometry.IsPanelPage).SelectMany(p => p.Objects.OfType<PanelDeviceObject>())
            .Select(d => d.Reference).ToHashSet(DeviceRegistry.ReferenceComparer);

    private static IEnumerable<DeviceRecord> Candidates(ProjectDocument doc)
    {
        var placed = PlacedReferences(doc);
        return doc.Devices.Where(r => InSchematic(doc, r) && !placed.Contains(r.Reference) && !FootprintEstimator.IsFieldDevice(doc, r))
            .OrderBy(r => r.Reference, NaturalComparer.Instance);
    }

    /// <summary>Panoya yerleştirilecek (ölçüsü olan, plaka veya ray) ama henüz yerleşmemiş cihazlar.</summary>
    public static IReadOnlyList<DeviceRecord> Unplaced(ProjectDocument doc) =>
        Candidates(doc).Where(r => FootprintEstimator.Resolve(doc, r) is { IsValid: true, Mount: not MountType.Door }).ToList();

    /// <summary>Kapak/ön yüze monte olup henüz bir sayfaya yerleştirilmemiş cihazlar.</summary>
    public static IReadOnlyList<DeviceRecord> UnplacedFront(ProjectDocument doc) =>
        Candidates(doc).Where(r => FootprintEstimator.Resolve(doc, r) is { IsValid: true, Mount: MountType.Door }).ToList();

    /// <summary>Sayfanın türüne göre yerleştirilecek cihazlar (ön yüz sayfasında kapak cihazları, diğerinde ray/plaka).</summary>
    public static IReadOnlyList<DeviceRecord> UnplacedFor(Page page, ProjectDocument doc) =>
        PanelGeometry.IsFrontPage(page) ? UnplacedFront(doc) : Unplaced(doc);

    /// <summary>Şemada olup ölçüsü girilmemiş cihazlar (kapak cihazı olmayanlar sayılmaz: ölçü bilinmiyor).</summary>
    public static IReadOnlyList<DeviceRecord> MissingFootprint(ProjectDocument doc) =>
        Candidates(doc).Where(r => FootprintEstimator.Resolve(doc, r) is not { IsValid: true }).ToList();

    /// <summary>Kapak/ön yüze monte cihazlar (plaka yerleşimine girmez, malzeme listesinde yer alır).</summary>
    public static IReadOnlyList<DeviceRecord> DoorDevices(ProjectDocument doc) =>
        doc.Devices.Where(r => InSchematic(doc, r) && FootprintEstimator.Resolve(doc, r) is { IsValid: true, Mount: MountType.Door })
            .OrderBy(r => r.Reference, NaturalComparer.Instance).ToList();

    /// <summary>Klemens bloğunda klemens sayısı (genişlik bununla çarpılır), diğer cihazlarda 1.</summary>
    public static int UnitCount(ProjectDocument doc, DeviceRecord r) =>
        TerminalStrips.Terminals(doc, r.Reference).Count() is > 0 and var n ? n : 1;

    /// <summary>Cihaz kaydından pano nesnesi (konum 0,0; boyut kağıt mm). Ölçü yoksa null.</summary>
    public static PanelDeviceObject? CreateDevice(Page page, ProjectDocument doc, DeviceRecord record)
    {
        if (FootprintEstimator.Resolve(doc, record) is not { IsValid: true } fp)
        {
            return null;
        }
        var count = UnitCount(doc, record);
        return new PanelDeviceObject
        {
            Reference = record.Reference,
            Caption = record.Model.Length > 0 ? record.Model : record.Description,
            Mount = fp.Mount,
            DepthMm = fp.Depth,
            Width = PanelGeometry.ToPaper(page, fp.Width * count),
            Height = PanelGeometry.ToPaper(page, fp.Height),
        };
    }

    // ---------- Elle yerleştirme ----------

    /// <summary>
    /// Cihazı hedef noktaya yaklaştırır. DIN ray cihazı yakındaki rayda en yakın boş yere (yan yana, boşluksuz) oturur;
    /// ray yoksa ya da plaka cihazıysa serbest, ızgaraya oturmuş yerleşir ve plakanın içine alınır.
    /// </summary>
    public static void PlaceNear(Page page, PanelDeviceObject device, Point2D target, IEnumerable<DrawingObject>? extra = null)
    {
        var all = extra is null ? page.Objects : page.Objects.Concat(extra).ToList();
        if (device.Mount == MountType.DinRail && NearestRail(all, device, target) is { } rail)
        {
            PlaceOnRail(all, rail, device, target);
            return;
        }
        var grid = PanelGeometry.GridPaper(page);
        device.X = Snap(target.X - device.Width / 2, grid);
        device.Y = Snap(target.Y - device.Height / 2, grid);
        if (PanelGeometry.Enclosure(page) is { } enclosure)
        {
            ClampInto(device, enclosure.PlateBounds);
        }
    }

    private static double Snap(double v, double grid) => grid > 0 ? Math.Round(v / grid) * grid : v;

    private static void ClampInto(PanelBox box, Rect2D area)
    {
        if (area.Width < box.Width || area.Height < box.Height)
        {
            return;
        }
        box.X = Math.Clamp(box.X, area.Left, area.Right - box.Width);
        box.Y = Math.Clamp(box.Y, area.Top, area.Bottom - box.Height);
    }

    private static PanelRailObject? NearestRail(IEnumerable<DrawingObject> objects, PanelDeviceObject device, Point2D target)
    {
        PanelRailObject? best = null;
        var bestDistance = double.MaxValue;
        var reach = Math.Max(device.Width, device.Height);
        foreach (var rail in objects.OfType<PanelRailObject>())
        {
            var d = DistanceToRect(rail.Bounds, target);
            if (d <= reach && d < bestDistance)
            {
                best = rail;
                bestDistance = d;
            }
        }
        return best;
    }

    private static double DistanceToRect(Rect2D r, Point2D p)
    {
        var dx = Math.Max(Math.Max(r.Left - p.X, 0), p.X - r.Right);
        var dy = Math.Max(Math.Max(r.Top - p.Y, 0), p.Y - r.Bottom);
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static void PlaceOnRail(IReadOnlyCollection<DrawingObject> all, PanelRailObject rail, PanelDeviceObject device, Point2D target)
    {
        var horizontal = rail.IsHorizontal;
        // Cihazın doğal yönü: şablondaki (genişlik × yükseklik); döndürülmüşse zaten yer değiştirmiştir.
        device.Face(!horizontal);
        var spans = DevicesOnRail(all, rail, device).Select(d => horizontal ? (d.X, d.X + d.Width) : (d.Y, d.Y + d.Height)).OrderBy(s => s.Item1).ToList();
        if (horizontal)
        {
            device.Y = rail.Y + rail.Height / 2 - device.Height / 2;
            device.X = FindSlot(rail.X, rail.Right, device.Width, target.X - device.Width / 2, spans);
        }
        else
        {
            device.X = rail.X + rail.Width / 2 - device.Width / 2;
            device.Y = FindSlot(rail.Y, rail.Bottom, device.Height, target.Y - device.Height / 2, spans);
        }
    }

    /// <summary>Rayın üzerinde duran diğer cihazlar (ray bandıyla kesişenler).</summary>
    public static IEnumerable<PanelDeviceObject> DevicesOnRail(IEnumerable<DrawingObject> all, PanelRailObject rail, PanelDeviceObject? except = null) =>
        all.OfType<PanelDeviceObject>().Where(d => !ReferenceEquals(d, except) && d.Mount == MountType.DinRail
            && d.Bounds.IntersectsWith(rail.Bounds) && Overlap(d.Bounds, rail.Bounds) > 0);

    private static double Overlap(Rect2D a, Rect2D b)
    {
        var w = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
        var h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
        return w > 1e-6 && h > 1e-6 ? w * h : 0;
    }

    /// <summary>
    /// [min, max] aralığında uzunluğu len olan, mevcut parçalarla çakışmayan, istenen konuma en yakın yer.
    /// Adaylar: aralık başı, her parçanın sonu ve her parçanın başından önce (yan yana dizilir).
    /// Yer yoksa son parçanın ardına (taşarak) yerleşir.
    /// </summary>
    internal static double FindSlot(double min, double max, double len, double desired, IReadOnlyList<(double Start, double End)> spans)
    {
        const double eps = 1e-6;
        var candidates = new List<double> { min };
        foreach (var (start, end) in spans)
        {
            candidates.Add(end);
            candidates.Add(start - len);
        }
        double? best = null;
        foreach (var c in candidates)
        {
            if (c < min - eps || c + len > max + eps || spans.Any(s => c < s.End - eps && c + len > s.Start + eps))
            {
                continue;
            }
            if (best is null || Math.Abs(c - desired) < Math.Abs(best.Value - desired))
            {
                best = c;
            }
        }
        return best ?? (spans.Count > 0 ? spans.Max(s => s.End) : min);
    }

    // ---------- Otomatik yerleşim ----------

    private const double RowClearanceMm = 30;   // cihaz yüksekliğine eklenen (kanal dişleri ve kablo payı)
    private const double EdgeGapMm = 5;
    private const double FreeSpotClearanceMm = 3;

    /// <summary>
    /// Yerleştirilmemiş cihazları panoya yerleştirir. Sayfada ray varsa ray boşluklarına (yukarıdan aşağı), yoksa
    /// kenarlarda dikey kanal, aralarda yatay kanal ve ray içeren sıralı bir yerleşim üretir. Plaka cihazları
    /// kalan boş yere konur. Sığmayanlar listelenir; nesneler henüz sayfaya eklenmemiştir.
    /// </summary>
    public static AutoPlaceResult AutoPlace(Page page, ProjectDocument doc)
    {
        var enclosure = PanelGeometry.Enclosure(page);
        var created = new List<DrawingObject>();
        var notPlaced = new List<string>();
        if (enclosure is null)
        {
            return new AutoPlaceResult(created, 0, []);
        }
        var devices = UnplacedFor(page, doc)
            .Select(r => (Record: r, Device: CreateDevice(page, doc, r)))
            .Where(x => x.Device is not null)
            .Select(x => (x.Record, Device: x.Device!))
            .ToList();
        var placed = 0;
        var din = devices.Where(x => x.Device.Mount == MountType.DinRail).ToList();
        var plate = devices.Where(x => x.Device.Mount != MountType.DinRail).ToList();

        var rails = page.Objects.OfType<PanelRailObject>().OrderBy(r => r.Y).ThenBy(r => r.X).ToList();
        if (din.Count > 0 && rails.Count == 0)
        {
            placed += BuildRows(page, enclosure, din.Select(x => x.Device).ToList(), created, out var leftover);
            notPlaced.AddRange(leftover.Select(d => d.Reference));
        }
        else
        {
            foreach (var (_, device) in din)
            {
                if (!TryPlaceOnAnyRail(page, rails, device, created))
                {
                    notPlaced.Add(device.Reference);
                    continue;
                }
                created.Add(device);
                placed++;
            }
        }

        foreach (var (_, device) in plate.OrderByDescending(x => x.Device.Width * x.Device.Height))
        {
            if (FindFreeSpot(page, enclosure, device, created) is { } spot)
            {
                device.X = spot.X;
                device.Y = spot.Y;
                created.Add(device);
                placed++;
            }
            else
            {
                notPlaced.Add(device.Reference);
            }
        }
        return new AutoPlaceResult(created, placed, notPlaced);
    }

    private static bool TryPlaceOnAnyRail(Page page, IReadOnlyList<PanelRailObject> rails, PanelDeviceObject device, List<DrawingObject> created)
    {
        foreach (var rail in rails)
        {
            device.Face(!rail.IsHorizontal);
            var all = page.Objects.Concat(created).ToList();
            var spans = DevicesOnRail(all, rail, device).Select(d => rail.IsHorizontal ? (d.X, d.X + d.Width) : (d.Y, d.Y + d.Height)).OrderBy(s => s.Item1).ToList();
            var (min, max, length) = rail.IsHorizontal ? (rail.X, rail.Right, device.Width) : (rail.Y, rail.Bottom, device.Height);
            var start = FindSlot(min, max, length, min, spans);
            if (start + length > max + 1e-6)
            {
                continue;
            }
            if (rail.IsHorizontal)
            {
                device.X = start;
                device.Y = rail.Y + rail.Height / 2 - device.Height / 2;
            }
            else
            {
                device.X = rail.X + rail.Width / 2 - device.Width / 2;
                device.Y = start;
            }
            return true;
        }
        device.Face(false);
        return false;
    }

    /// <summary>Ray yokken: kenarlarda dikey kanal, yatay kanal + ray + cihaz sıraları.</summary>
    private static int BuildRows(Page page, PanelEnclosureObject enclosure, List<PanelDeviceObject> devices, List<DrawingObject> created, out List<PanelDeviceObject> leftover)
    {
        leftover = [];
        var k = enclosure.PaperPerMm;
        var plate = enclosure.PlateBounds;
        var duct = PanelGeometry.DefaultDuct;
        var face = duct.Face * k;
        var edge = EdgeGapMm * k;
        var innerLeft = plate.Left + edge + face;
        var innerRight = plate.Right - edge - face;
        var innerWidth = innerRight - innerLeft;
        if (innerWidth <= 0 || devices.Count == 0)
        {
            leftover.AddRange(devices);
            return 0;
        }

        // Cihazları sıralara böl (soldan sağa doldur); satıra sığmayan geniş cihaz tek başına kalır
        var rows = new List<List<PanelDeviceObject>>();
        var current = new List<PanelDeviceObject>();
        var used = 0.0;
        foreach (var d in devices.OrderBy(d => d.Reference, NaturalComparer.Instance))
        {
            if (d.Width > innerWidth - 2 * edge)
            {
                leftover.Add(d);
                continue;
            }
            if (current.Count > 0 && used + d.Width > innerWidth - 2 * edge)
            {
                rows.Add(current);
                current = [];
                used = 0;
            }
            current.Add(d);
            used += d.Width;
        }
        if (current.Count > 0)
        {
            rows.Add(current);
        }

        var top = plate.Top + edge;
        var bottomLimit = plate.Bottom - edge;
        var y = top;
        var objects = new List<DrawingObject>();
        var placed = 0;
        var usedRows = 0;
        var firstDuctTop = y;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowHeight = row.Max(d => d.Height) + RowClearanceMm * k;
            // üstte kanal + satır + altta kanal (sonraki satırla paylaşılır)
            var needed = (i == 0 ? face : 0) + rowHeight + face;
            if (y + needed > bottomLimit + 1e-6)
            {
                leftover.AddRange(rows.Skip(i).SelectMany(r => r));
                break;
            }
            if (i == 0)
            {
                objects.Add(new PanelDuctObject { X = innerLeft, Y = y, Width = innerWidth, Height = face, FaceMm = duct.Face, DepthMm = duct.Depth });
                y += face;
            }
            var centerY = y + rowHeight / 2;
            objects.Add(new PanelRailObject
            {
                X = innerLeft, Y = centerY - PanelGeometry.RailWidthMm * k / 2, Width = innerWidth, Height = PanelGeometry.RailWidthMm * k,
                Profile = RailProfile.Ts35x75,
            });
            var x = innerLeft + edge;
            foreach (var d in row)
            {
                d.X = x;
                d.Y = centerY - d.Height / 2;
                x += d.Width;
                objects.Add(d);
                placed++;
            }
            y += rowHeight;
            objects.Add(new PanelDuctObject { X = innerLeft, Y = y, Width = innerWidth, Height = face, FaceMm = duct.Face, DepthMm = duct.Depth });
            y += face;
            usedRows++;
        }
        if (usedRows > 0)
        {
            var sideTop = firstDuctTop;
            var sideHeight = y - sideTop;
            objects.Add(new PanelDuctObject { X = plate.Left + edge, Y = sideTop, Width = face, Height = sideHeight, FaceMm = duct.Face, DepthMm = duct.Depth });
            objects.Add(new PanelDuctObject { X = plate.Right - edge - face, Y = sideTop, Width = face, Height = sideHeight, FaceMm = duct.Face, DepthMm = duct.Depth });
        }
        created.AddRange(objects);
        return placed;
    }

    /// <summary>Plaka içinde başka cihaz/kanal/ray ile çakışmayan ilk boş yer (ızgara adımıyla taranır).</summary>
    private static Point2D? FindFreeSpot(Page page, PanelEnclosureObject enclosure, PanelDeviceObject device, IEnumerable<DrawingObject> created)
    {
        var plate = enclosure.PlateBounds;
        var step = PanelGeometry.GridPaper(page);
        var clearance = FreeSpotClearanceMm * enclosure.PaperPerMm;
        var blockers = page.Objects.Concat(created).Where(o => o is PanelBox and not PanelEnclosureObject).Cast<PanelBox>().Select(b => b.Bounds.Inflate(clearance)).ToList();
        for (var y = plate.Top; y + device.Height <= plate.Bottom + 1e-6; y += step)
        {
            for (var x = plate.Left; x + device.Width <= plate.Right + 1e-6; x += step)
            {
                var r = new Rect2D(x, y, device.Width, device.Height);
                if (!blockers.Any(b => Overlap(b, r) > 0))
                {
                    return new Point2D(x, y);
                }
            }
        }
        return null;
    }
}
