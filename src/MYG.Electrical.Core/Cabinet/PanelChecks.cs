using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Cabinet;

public enum PanelIssueSeverity
{
    Info,
    Warning,
    Error,
}

/// <summary>Pano denetimi bulgusu. <see cref="ObjectId"/> varsa ilgili nesne sayfada seçilebilir.</summary>
public sealed record PanelIssue(PanelIssueSeverity Severity, string Message, string PageName = "", Guid? ObjectId = null)
{
    public override string ToString() => $"{(Severity == PanelIssueSeverity.Error ? "HATA" : Severity == PanelIssueSeverity.Warning ? "Uyarı" : "Bilgi")}: {Message}";
}

/// <summary>Pano yerleşim denetimi: sığmama, çakışma, rayda olmama, şemayla uyumsuzluk, eksik/ölçüsüz cihaz.</summary>
public static class PanelChecks
{
    private const double Tolerance = 1e-3;

    public static IReadOnlyList<PanelIssue> Run(ProjectDocument doc)
    {
        var issues = new List<PanelIssue>();
        var pages = doc.Pages.Where(PanelGeometry.IsPanelPage).ToList();
        foreach (var page in pages)
        {
            issues.AddRange(Run(doc, page));
        }
        if (pages.Count > 0)
        {
            AddProjectIssues(doc, pages[0].Name, issues);
            foreach (var group in pages.SelectMany(p => p.Objects.OfType<PanelDeviceObject>().Select(d => (p, d))).GroupBy(x => x.d.Reference, DeviceRegistry.ReferenceComparer).Where(g => g.Count() > 1))
            {
                issues.Add(new PanelIssue(PanelIssueSeverity.Error, $"{group.Key} panoda birden fazla kez yerleştirilmiş.", group.First().p.Name, group.First().d.Id));
            }
        }
        return issues;
    }

    /// <summary>Tek sayfanın nesne denetimi (proje geneli listeler hariç).</summary>
    public static IReadOnlyList<PanelIssue> Run(ProjectDocument doc, Page page)
    {
        var issues = new List<PanelIssue>();
        var name = page.Name;
        if (PanelGeometry.Enclosure(page) is not { } enclosure)
        {
            issues.Add(new PanelIssue(PanelIssueSeverity.Error, "Sayfada pano (kasa) nesnesi yok.", name));
            return issues;
        }
        var plate = enclosure.PlateBounds.Inflate(Tolerance);
        var devices = page.Objects.OfType<PanelDeviceObject>().ToList();
        var rails = page.Objects.OfType<PanelRailObject>().ToList();
        var ducts = page.Objects.OfType<PanelDuctObject>().ToList();
        var scale = PanelGeometry.Scale(page);

        foreach (var box in page.Objects.OfType<PanelBox>().Where(b => b is not PanelEnclosureObject))
        {
            if (!plate.Contains(box.Bounds))
            {
                var sev = box is PanelDeviceObject ? PanelIssueSeverity.Error : PanelIssueSeverity.Warning;
                issues.Add(new PanelIssue(sev, $"{Describe(box)} montaj plakasının dışında kalıyor.", name, box.Id));
            }
        }

        foreach (var d in devices)
        {
            var record = DeviceRegistry.Find(doc, d.Reference);
            if (record is null || !DeviceRegistry.Placements(doc, d.Reference).Any())
            {
                var hint = RenameCandidate(doc, d) is { } renamed ? $" Şemada '{renamed.Reference}' olarak yeniden adlandırılmış olabilir ('Ölçüleri yenile' etiketi günceller)." : string.Empty;
                issues.Add(new PanelIssue(PanelIssueSeverity.Error, $"{d.Reference}: şemada böyle bir cihaz yok (silinmiş ya da etiketi değişmiş).{hint}", name, d.Id));
            }
            else if (FootprintEstimator.Resolve(doc, record) is { IsValid: true } fp)
            {
                var expectedW = PanelGeometry.ToPaper(page, fp.Width * PanelPlacement.UnitCount(doc, record));
                var expectedH = PanelGeometry.ToPaper(page, fp.Height);
                var (w, h) = d.Turned ? (d.Height, d.Width) : (d.Width, d.Height);
                var tol = PanelGeometry.ToPaper(page, 0.05);
                var expectedCaption = record.Model.Length > 0 ? record.Model : record.Description;
                if (expectedCaption != d.Caption)
                {
                    issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"{d.Reference}: model/açıklama şemadan farklı ('{d.Caption}' → '{expectedCaption}'); 'Ölçüleri yenile' ile güncelleyin.", name, d.Id));
                }
                if (Math.Abs(w - expectedW) > tol || Math.Abs(h - expectedH) > tol)
                {
                    issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"{d.Reference}: ölçüsü cihaz kaydıyla uyuşmuyor (kayıt {fp.Width:0.#}x{fp.Height:0.#} mm); 'Ölçüleri yenile' ile güncelleyin.", name, d.Id));
                }
            }
            if (d.Mount == MountType.DinRail)
            {
                CheckRail(d, rails, name, scale, issues);
            }
        }

        for (var i = 0; i < devices.Count; i++)
        {
            for (var j = i + 1; j < devices.Count; j++)
            {
                if (Overlaps(devices[i].Bounds, devices[j].Bounds))
                {
                    issues.Add(new PanelIssue(PanelIssueSeverity.Error, $"{devices[i].Reference} ile {devices[j].Reference} çakışıyor.", name, devices[i].Id));
                }
            }
            foreach (var duct in ducts.Where(k => Overlaps(devices[i].Bounds, k.Bounds)))
            {
                issues.Add(new PanelIssue(PanelIssueSeverity.Error, $"{devices[i].Reference} kablo kanalıyla ({duct.SizeText}) çakışıyor.", name, devices[i].Id));
            }
        }
        foreach (var rail in rails)
        {
            foreach (var duct in ducts.Where(k => Overlaps(rail.Bounds, k.Bounds)))
            {
                issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"Ray ({rail.ProfileText}, {PanelGeometry.RealLength(page, rail):0} mm) kablo kanalıyla ({duct.SizeText}) çakışıyor.", name, rail.Id));
            }
        }
        if (page.PanelFront)
        {
            issues.AddRange(DoorCutouts.Check(doc, page));
        }
        else
        {
            issues.AddRange(PlateDrilling.Check(doc, page));
        }

        return issues;
    }

    private static void CheckRail(PanelDeviceObject d, List<PanelRailObject> rails, string page, double scale, List<PanelIssue> issues)
    {
        var touching = rails.Where(r => Overlaps(d.Bounds, r.Bounds)).ToList();
        if (touching.Count == 0)
        {
            issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"{d.Reference}: DIN rayı cihazı ama rayın üzerinde değil.", page, d.Id));
            return;
        }
        var onRail = touching.Any(r => r.IsHorizontal
            ? d.X >= r.X - Tolerance && d.Bounds.Right <= r.Right + Tolerance
            : d.Y >= r.Y - Tolerance && d.Bounds.Bottom <= r.Bottom + Tolerance);
        if (!onRail)
        {
            issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"{d.Reference}: rayın ucundan taşıyor (ray boyu yetmiyor).", page, d.Id));
        }
        _ = scale;
    }

    private static void AddProjectIssues(ProjectDocument doc, string pageName, List<PanelIssue> issues)
    {
        var unplaced = PanelPlacement.Unplaced(doc);
        if (doc.Pages.Any(PanelGeometry.IsFrontPage) && PanelPlacement.UnplacedFront(doc) is { Count: > 0 } front)
        {
            issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"Kapağa yerleştirilmemiş {front.Count} cihaz var: {Join(front)}.", pageName));
        }
        if (unplaced.Count > 0)
        {
            issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"Panoya yerleştirilmemiş {unplaced.Count} cihaz var: {Join(unplaced)}.", pageName));
        }
        var noSize = PanelPlacement.MissingFootprint(doc);
        if (noSize.Count > 0)
        {
            issues.Add(new PanelIssue(PanelIssueSeverity.Warning, $"Ölçüsü girilmemiş {noSize.Count} cihaz var (kütüphanede 'Pano ölçüsü' girin): {Join(noSize)}.", pageName));
        }
    }

    /// <summary>
    /// Şemada bulunmayan etiketli pano cihazı için olası yeni etiket: panoya henüz yerleşmemiş, aynı (boş olmayan) model/açıklamalı
    /// ve tek aday olan şema cihazı. Birden çok aday varsa null.
    /// </summary>
    public static DeviceRecord? RenameCandidate(ProjectDocument doc, PanelDeviceObject d)
    {
        var key = d.Caption;
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }
        var placed = PanelPlacement.PlacedReferences(doc);
        var matches = doc.Devices.Where(r => !string.IsNullOrWhiteSpace(r.Reference) && !placed.Contains(r.Reference)
            && DeviceRegistry.Placements(doc, r.Reference).Any() && (r.Model.Length > 0 ? r.Model : r.Description) == key).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    private static string Join(IReadOnlyList<DeviceRecord> records) =>
        string.Join(", ", records.Take(12).Select(r => r.Reference)) + (records.Count > 12 ? $" … (+{records.Count - 12})" : string.Empty);

    private static string Describe(PanelBox box) => box switch
    {
        PanelDeviceObject d => d.Reference,
        PanelRailObject r => $"Ray {r.ProfileText}",
        PanelDuctObject k => $"Kablo kanalı {k.SizeText}",
        _ => "Nesne",
    };

    private static bool Overlaps(Rect2D a, Rect2D b)
    {
        var w = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
        var h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
        return w > Tolerance && h > Tolerance;
    }
}
