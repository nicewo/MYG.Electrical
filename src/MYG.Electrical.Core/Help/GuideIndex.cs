using System.Text;
using System.Text.RegularExpressions;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Help;

/// <summary>Arama sonucu: konu dosyası, başlık, bağlantı adı ve kısa alıntı.</summary>
public sealed record GuideHit(string Topic, string Title, string Heading, string Anchor, string Snippet);

/// <summary>Kullanım kılavuzunun metin işi: başlıklara bölme, arama ve F1 konu eşlemesi.</summary>
public sealed partial class GuideIndex
{
    public const string Start = "01-baslangic";
    public const string Cover = "03-kapak";
    public const string Wiring = "06-kablolama";
    public const string Devices = "07-cihazlar";
    public const string PlcAndDrive = "08-plc-ve-surucu";
    public const string Panel = "11-pano";

    /// <summary>F1 eşlemesinin açabildiği bütün konular.</summary>
    public static IReadOnlyList<string> MappedTopics { get; } = [Start, Cover, Wiring, Devices, PlcAndDrive, Panel];

    private sealed record Section(string Topic, string Title, string Heading, string Anchor, string Body,
        string FoldedHeading, string FoldedBody);

    private readonly List<Section> _sections = [];

    public GuideIndex(IEnumerable<(string Topic, string Markdown)> topics)
    {
        foreach (var (topic, markdown) in topics)
        {
            Add(topic, markdown);
        }
    }

    /// <summary>
    /// Bütün kelimeleri (başlık veya metinde) içeren bölümler. Başlıkta daha çok kelimesi geçen önce gelir, eşitlikte
    /// kılavuz sırası korunur. Boş aramada sonuç yok.
    /// </summary>
    public IReadOnlyList<GuideHit> Search(string? query)
    {
        var words = Words(query);
        if (words.Count == 0)
        {
            return [];
        }
        return _sections
            .Where(s => words.All(w => s.FoldedHeading.Contains(w, StringComparison.Ordinal) || s.FoldedBody.Contains(w, StringComparison.Ordinal)))
            .OrderByDescending(s => words.Count(w => s.FoldedHeading.Contains(w, StringComparison.Ordinal)))
            .Select(s => new GuideHit(s.Topic, s.Title, s.Heading, s.Anchor, Snippet(s, words)))
            .ToList();
    }

    /// <summary>Aramadaki kelimeler, <see cref="Fold"/> uygulanmış.</summary>
    public static IReadOnlyList<string> Words(string? query) =>
        Fold(query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();

    /// <summary>Büyük/küçük harf ve aksan farkını kaldırır. Karakter sayısı değişmez (konumlar özgün metinle aynıdır).</summary>
    public static string Fold(string text) => string.Create(text.Length, text, static (span, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            span[i] = source[i] switch
            {
                'İ' or 'I' or 'ı' or 'î' or 'Î' => 'i',
                'ç' or 'Ç' => 'c',
                'ğ' or 'Ğ' => 'g',
                'ö' or 'Ö' => 'o',
                'ş' or 'Ş' => 's',
                'ü' or 'Ü' or 'û' or 'Û' => 'u',
                'â' or 'Â' => 'a',
                var c => char.ToLowerInvariant(c),
            };
        }
    });

    /// <summary>Başlık → bağlantı adı (GitHub kuralı: küçük harf, noktalama atılır, boşluk → "-").</summary>
    public static string Slug(string text)
    {
        var slug = new StringBuilder();
        foreach (var c in text.Trim())
        {
            if (char.IsLetterOrDigit(c) || c is '-' or '_')
            {
                slug.Append(c == 'İ' ? 'i' : char.ToLowerInvariant(c));
            }
            else if (c == ' ')
            {
                slug.Append('-');
            }
        }
        return slug.ToString();
    }

    /// <summary>F1: yapılan işin konusu. Eşleşme yoksa null (son açılan konu gösterilir).</summary>
    public static string? TopicFor(PageType page, IReadOnlyCollection<DrawingObject> selected, bool wireSelected,
        Func<string, SymbolDefinition?> symbol)
    {
        if (page == PageType.PanelLayout)
        {
            return Panel;
        }
        if (page == PageType.Cover)
        {
            return Cover;
        }
        if (wireSelected || selected.Any(o => o is LineObject or JunctionObject or CableObject or PotentialObject or PageLinkObject
                || TerminalStrips.IsTerminal(o)))
        {
            return Wiring;
        }
        var devices = selected.OfType<SymbolObject>().ToList();
        if (devices.Count == 0)
        {
            return null;
        }
        return devices.Any(d => IsPlcOrDrive(d.SymbolId, symbol(d.SymbolId))) ? PlcAndDrive : Devices;
    }

    private static bool IsPlcOrDrive(string id, SymbolDefinition? definition) =>
        (definition is not null && ProjectNetwork.IsPlc(definition)) || DriveId().IsMatch(id);

    private void Add(string topic, string markdown)
    {
        var title = topic;
        var heading = string.Empty;
        var anchor = string.Empty;
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var body = new StringBuilder();
        var fenced = false;

        void Flush()
        {
            if (heading.Length > 0 || body.Length > 0)
            {
                var text = body.ToString().Trim();
                _sections.Add(new Section(topic, title, heading, anchor, text, Fold(heading), Fold(text)));
            }
            body.Clear();
        }

        foreach (var line in Comment().Replace(markdown, " ").Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }
            if (!fenced && HeadingLine().Match(trimmed) is { Success: true } match)
            {
                Flush();
                heading = Plain(match.Groups[2].Value);
                if (match.Groups[1].Length == 1)
                {
                    title = heading;
                }
                var slug = Slug(heading);
                anchor = slug;
                for (var i = 1; !anchors.Add(anchor); i++)
                {
                    anchor = $"{slug}-{i}";
                }
                continue;
            }
            var plain = fenced ? trimmed : Plain(trimmed);
            if (plain.Length > 0)
            {
                body.Append(plain).Append(' ');
            }
        }
        Flush();
    }

    /// <summary>Satır içi Markdown işaretlerini atar.</summary>
    private static string Plain(string line)
    {
        if (TableRule().IsMatch(line))
        {
            return string.Empty;
        }
        var text = Link().Replace(line, "$1");
        text = Markup().Replace(text, string.Empty);
        return Spaces().Replace(text.Replace('|', ' '), " ").Trim();
    }

    private static string Snippet(Section section, IReadOnlyList<string> words)
    {
        const int Before = 30, Length = 110;
        var found = words.Select(w => section.FoldedBody.IndexOf(w, StringComparison.Ordinal)).Where(i => i >= 0).ToList();
        var start = found.Count == 0 ? 0 : Math.Max(found.Min() - Before, 0);
        var length = Math.Min(Length, section.Body.Length - start);
        return (start > 0 ? "…" : string.Empty) + section.Body.Substring(start, length).Trim()
            + (start + length < section.Body.Length ? "…" : string.Empty);
    }

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"^(#{1,6})\s+(.*)$")]
    private static partial Regex HeadingLine();

    [GeneratedRegex(@"^[\s|:-]*-{3,}[\s|:-]*$")]
    private static partial Regex TableRule();

    [GeneratedRegex(@"!?\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"\*+|`|^>\s*|^[-+]\s+|<[^>\s][^>]*>")]
    private static partial Regex Markup();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(^|[.\-])(vfd|inverter|drive|servo|softstarter)([.\-]|$)", RegexOptions.IgnoreCase)]
    private static partial Regex DriveId();
}
