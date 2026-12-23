using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MYG.Electrical.Core.Pages;

/// <summary>
/// Son yayınlanan revizyonun fotoğrafı: her sayfanın içerik parmak izi ve adı, cihaz etiketleri. Sonraki değişiklikler
/// buna göre bulunur.
/// </summary>
public sealed class RevisionBaseline
{
    /// <summary>Yayınlanan revizyon, ör. "B".</summary>
    public string Revision { get; set; } = string.Empty;

    public string Date { get; set; } = string.Empty;

    /// <summary>Sayfa kimliği → içerik parmak izi (SHA-256, ilk 16 karakter).</summary>
    public Dictionary<string, string> PageHashes { get; set; } = [];

    /// <summary>Sayfa kimliği → yayındaki adı (silinen sayfayı raporlamak için).</summary>
    public Dictionary<string, string> PageNames { get; set; } = [];

    public List<string> Devices { get; set; } = [];
}

/// <summary>Son revizyondan bu yana değişenler.</summary>
public sealed record RevisionChanges(
    IReadOnlyList<Page> Changed, IReadOnlyList<Page> Added, IReadOnlyList<string> RemovedPages,
    IReadOnlyList<string> DevicesAdded, IReadOnlyList<string> DevicesRemoved)
{
    public bool IsEmpty => Changed.Count == 0 && Added.Count == 0 && RemovedPages.Count == 0 && DevicesAdded.Count == 0 && DevicesRemoved.Count == 0;
}

/// <summary>
/// Revizyon izleme: sayfa içeriğinin parmak izi (nesneler, tel bilgileri, köprüler, ad, antet alanları; sayfanın
/// revizyon damgası hariç), son yayına göre değişen/eklenen/silinen sayfalar ve cihazlar, sıradaki revizyon harfi.
/// </summary>
public static class RevisionTracker
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    /// <summary>Sayfa içeriğinin parmak izi; yalnız revizyon damgası değişince değişmez.</summary>
    public static string Hash(Page page)
    {
        var node = JsonSerializer.SerializeToNode(page, Options)!.AsObject();
        node.Remove(nameof(Page.RevisionMark));
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(node.ToJsonString(Options)));
        return Convert.ToHexString(bytes)[..16];
    }

    /// <summary>Son yayından bu yana değişenler; henüz yayın yoksa null.</summary>
    public static RevisionChanges? Changes(ProjectDocument doc)
    {
        if (doc.Baseline is not { } b)
        {
            return null;
        }
        var changed = new List<Page>();
        var added = new List<Page>();
        foreach (var p in doc.Pages)
        {
            if (!b.PageHashes.TryGetValue(p.Id, out var old))
            {
                added.Add(p);
            }
            else if (old != Hash(p))
            {
                changed.Add(p);
            }
        }
        var ids = doc.Pages.Select(p => p.Id).ToHashSet();
        var removed = b.PageHashes.Keys.Where(id => !ids.Contains(id)).Select(id => b.PageNames.GetValueOrDefault(id, id)).ToList();
        var now = CurrentDevices(doc);
        var before = b.Devices.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new RevisionChanges(changed, added, removed,
            now.Where(r => !before.Contains(r)).ToList(),
            b.Devices.Where(r => !now.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList());
    }

    private static List<string> CurrentDevices(ProjectDocument doc) =>
        doc.Devices.Where(r => Devices.DeviceRegistry.Placements(doc, r.Reference).Any())
            .Select(r => r.Reference).Order(Reports.NaturalComparer.Instance).ToList();

    /// <summary>Projenin şu anki fotoğrafı.</summary>
    public static RevisionBaseline Snapshot(ProjectDocument doc, string revision, string date) => new()
    {
        Revision = revision,
        Date = date,
        PageHashes = doc.Pages.ToDictionary(p => p.Id, Hash),
        PageNames = doc.Pages.ToDictionary(p => p.Id, p => p.Name),
        Devices = CurrentDevices(doc),
    };

    /// <summary>Sıradaki revizyon: A → B, Z → AA, 1 → 2, "R03" → "R04"; boşsa A.</summary>
    public static string Next(string current)
    {
        var c = (current ?? string.Empty).Trim();
        if (c.Length == 0)
        {
            return "A";
        }
        var digits = c.Length - c.Reverse().TakeWhile(char.IsDigit).Count();
        if (digits < c.Length)
        {
            var number = c[digits..];
            var next = (long.Parse(number, System.Globalization.CultureInfo.InvariantCulture) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return c[..digits] + next.PadLeft(number.Length, '0');
        }
        var chars = c.ToUpperInvariant().ToCharArray();
        for (var i = chars.Length - 1; i >= 0; i--)
        {
            if (chars[i] is < 'A' or > 'Z')
            {
                return c + "1"; // harf/rakam dışı: sona 1
            }
            if (chars[i] < 'Z')
            {
                chars[i]++;
                return new string(chars);
            }
            chars[i] = 'A';
        }
        return "A" + new string(chars);
    }

    /// <summary>Değişiklik özeti: "Sayfa 3, 5 değişti · 7 eklendi · -K5 eklendi · -Q2 kaldırıldı".</summary>
    public static string Summary(ProjectDocument doc, RevisionChanges c)
    {
        string Nums(IEnumerable<Page> pages) => string.Join(", ", pages.Select(p => (doc.Pages.IndexOf(p) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        var parts = new List<string>();
        if (c.Changed.Count > 0)
        {
            parts.Add($"Sayfa {Nums(c.Changed)} değişti");
        }
        if (c.Added.Count > 0)
        {
            parts.Add($"sayfa {Nums(c.Added)} eklendi");
        }
        if (c.RemovedPages.Count > 0)
        {
            parts.Add($"{string.Join(", ", c.RemovedPages)} sayfası kaldırıldı");
        }
        if (c.DevicesAdded.Count > 0)
        {
            parts.Add($"{string.Join(", ", c.DevicesAdded.Take(8))}{(c.DevicesAdded.Count > 8 ? "…" : "")} eklendi");
        }
        if (c.DevicesRemoved.Count > 0)
        {
            parts.Add($"{string.Join(", ", c.DevicesRemoved.Take(8))}{(c.DevicesRemoved.Count > 8 ? "…" : "")} kaldırıldı");
        }
        return string.Join(" · ", parts);
    }
}
