using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Network;

/// <summary>Bir değişkenin değeri bulunamazsa ne yapılacağı.</summary>
public enum EmptyValuePolicy
{
    /// <summary>Değişken ve hemen önündeki ayraç gizlenir ("-Q1: →" yerine "-Q1 →").</summary>
    HideWithSeparator,

    /// <summary>Yalnızca değişken gizlenir.</summary>
    Hide,

    /// <summary>Yerine "?" yazılır (eksik bilgi göze çarpsın).</summary>
    Question,
}

/// <summary>Etiket formatının bir parçası: değişken ya da sabit metin (ayraç, ok, parantez...).</summary>
public sealed class WireLabelPart
{
    /// <summary>Değişken anahtarı (WireNumber, FromDevice...); sabit metinde boş.</summary>
    public string? Token { get; set; }

    /// <summary>Sabit metin (değişkende kullanılmaz).</summary>
    public string Text { get; set; } = string.Empty;

    public EmptyValuePolicy Empty { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsToken => Token is not null;

    public static WireLabelPart Of(string token, EmptyValuePolicy empty = EmptyValuePolicy.HideWithSeparator) => new() { Token = token, Empty = empty };

    public static WireLabelPart Literal(string text) => new() { Text = text };

    public WireLabelPart Clone() => new() { Token = Token, Text = Text, Empty = Empty };
}

/// <summary>Adlandırılmış etiket formatı (hazır ya da kullanıcının kaydettiği).</summary>
public sealed class WireLabelTemplate
{
    public string Name { get; set; } = string.Empty;
    public List<WireLabelPart> Parts { get; set; } = [];

    public WireLabelTemplate Clone() => new() { Name = Name, Parts = Parts.Select(p => p.Clone()).ToList() };
}

/// <summary>Projenin kablo etiketi ayarları (.myge ile saklanır).</summary>
public sealed class WireLabelSettings
{
    /// <summary>Etiket formatı. Etiket listesi / yazıcı çıktısında her zaman, şemada istenirse kullanılır.</summary>
    public List<WireLabelPart> Parts { get; set; } = WireLabelPresets.Number.Parts.Select(p => p.Clone()).ToList();

    /// <summary>Formatın geldiği hazır şablonun adı (değiştirilince boş).</summary>
    public string Preset { get; set; } = WireLabelPresets.Number.Name;

    /// <summary>Şemada kablo üstünde tam etiket mi (true) yalnızca kablo numarası mı (false) yazılsın.</summary>
    public bool ShowOnSchematic { get; set; }

    /// <summary>Kullanıcının kaydettiği formatlar.</summary>
    public List<WireLabelTemplate> UserTemplates { get; set; } = [];

    public WireLabelSettings Clone() => new()
    {
        Parts = Parts.Select(p => p.Clone()).ToList(),
        Preset = Preset,
        ShowOnSchematic = ShowOnSchematic,
        UserTemplates = UserTemplates.Select(t => t.Clone()).ToList(),
    };
}

/// <summary>Hazır etiket formatları.</summary>
public static class WireLabelPresets
{
    private static WireLabelPart T(string token) => WireLabelPart.Of(token);
    private static WireLabelPart L(string text) => WireLabelPart.Literal(text);

    public static WireLabelTemplate Number { get; } = new() { Name = "Sadece kablo numarası", Parts = [T("WireNumber")] };

    public static IReadOnlyList<WireLabelTemplate> All { get; } =
    [
        Number,
        new() { Name = "Cihazdan cihaza", Parts = [T("FromDevice"), L(" → "), T("ToDevice")] },
        new()
        {
            Name = "Terminal detaylı",
            Parts = [T("FromDevice"), L(":"), T("FromTerminal"), L(" → "), T("ToDevice"), L(":"), T("ToTerminal")],
        },
        new() { Name = "Numara ve potansiyel", Parts = [T("WireNumber"), L(" | "), T("Potential")] },
        new() { Name = "Kaynak ve hedef potansiyel", Parts = [T("FromPotential"), L(" → "), T("ToPotential")] },
        new()
        {
            Name = "Tam detaylı",
            Parts =
            [
                T("WireNumber"), L(" | "), T("FromDevice"), L(":"), T("FromTerminal"), L(" → "), T("ToDevice"), L(":"), T("ToTerminal"),
                L(" | "), T("Potential"),
            ],
        },
    ];
}

/// <summary>Kablo parçasının bir ucu: bağlı cihaz (T düğümü üzerinden en yakın cihaz) ve ucun bilgileri.</summary>
public sealed record WireEnd(DeviceObject? Device, string Terminal, string Pin, int? PageNumber, string Potential, string Name);

/// <summary>Bir kablo parçasının (WireConnection) etiket değerleri için bağlamı.</summary>
public sealed class WireLabelContext
{
    public required ProjectDocument Document { get; init; }
    public ProjectNetwork? Network { get; init; }
    public required Page Page { get; init; }
    public required WireConnection Wire { get; init; }
    public WireData? Data { get; init; }
    public required WireEnd From { get; init; }
    public required WireEnd To { get; init; }
    public PotentialInfo? Potential { get; init; }
    public PageLocation? Location { get; init; }

    /// <summary>
    /// Kablo parçasının bağlamı. Kaynak/hedef bu parçanın kendi uçlarıdır; uç bir T düğümündeyse düğümden kablolar
    /// boyunca en yakın cihaz ucu alınır (diğer daldaki cihaz değil, en kısa yoldaki). Uç potansiyel ya da sayfa
    /// bağlantısıysa cihaz boştur, potansiyel/bağlantı adı uç adı olur.
    /// </summary>
    public static WireLabelContext Create(ProjectDocument doc, ProjectNetwork? network, Page page, WireConnection wire)
    {
        var wires = network is not null && network.Wires.TryGetValue(page, out var ws) ? ws : [wire];
        return new WireLabelContext
        {
            Document = doc,
            Network = network,
            Page = page,
            Wire = wire,
            Data = page.FindWireData(wire.From, wire.To),
            From = ResolveEnd(doc, network, page, wires, wire.From, wire),
            To = ResolveEnd(doc, network, page, wires, wire.To, wire),
            Potential = network?.PotentialOf(wire),
            Location = network?.LocationOf(page, Math.Min(wire.Start.X, wire.End.X)),
        };
    }

    private static WireEnd ResolveEnd(ProjectDocument doc, ProjectNetwork? network, Page page, IReadOnlyList<WireConnection> wires,
        PinRef pin, WireConnection via)
    {
        var potential = network?.PotentialOf(pin)?.Name ?? string.Empty;
        switch (page.Find(pin.OwnerId))
        {
            case DeviceObject d:
                return DeviceEnd(doc, network, page, d, pin, potential);
            case JunctionObject:
                // T / dirsek / çapraz düğüm: düğümden kablolar boyunca en kısa yoldaki cihaz ucu
                if (NearestDevicePin(page, wires, pin.OwnerId, via) is { } found)
                {
                    return DeviceEnd(doc, network, page, found.Device, found.Pin, potential);
                }
                return new WireEnd(null, string.Empty, string.Empty, PageNumber(doc, network, page), potential, string.Empty);
            case PotentialObject p:
                return new WireEnd(null, string.Empty, string.Empty, PageNumber(doc, network, page), p.Name, p.Name);
            case PageLinkObject l:
                var target = network?.LinkTargets(l).FirstOrDefault();
                return new WireEnd(null, string.Empty, string.Empty, target?.PageNumber, potential, l.Name);
            default:
                return new WireEnd(null, string.Empty, pin.PinId, PageNumber(doc, network, page), potential, string.Empty);
        }
    }

    private static WireEnd DeviceEnd(ProjectDocument doc, ProjectNetwork? network, Page page, DeviceObject d, PinRef pin, string potential)
    {
        var terminal = TerminalStrips.IsTerminal(d) && d.TerminalNumber.Length > 0 ? d.TerminalNumber : d.PinLabel(pin.PinId);
        return new WireEnd(d, terminal, pin.PinId, PageNumber(doc, network, page), potential, $"{d.Reference}:{terminal}");
    }

    private static int? PageNumber(ProjectDocument doc, ProjectNetwork? network, Page page) =>
        network?.LocationOf(page, 0).PageNumber ?? doc.Pages.IndexOf(page) + 1;

    /// <summary>Düğümden başlayıp (gelinen kablo hariç) kablo boyunca en yakın cihaz pini (Dijkstra, kablo boyu).</summary>
    private static (DeviceObject Device, PinRef Pin)? NearestDevicePin(Page page, IReadOnlyList<WireConnection> wires, Guid start, WireConnection via)
    {
        var dist = new Dictionary<Guid, double> { [start] = 0 };
        var queue = new PriorityQueue<Guid, double>();
        queue.Enqueue(start, 0);
        var best = ((DeviceObject Device, PinRef Pin)?)null;
        var bestDistance = double.MaxValue;
        while (queue.TryDequeue(out var node, out var d))
        {
            if (d > dist[node] || d >= bestDistance)
            {
                continue;
            }
            foreach (var w in wires)
            {
                if (ReferenceEquals(w, via) || (w.From == via.From && w.To == via.To))
                {
                    continue;
                }
                PinRef other;
                if (w.From.OwnerId == node)
                {
                    other = w.To;
                }
                else if (w.To.OwnerId == node)
                {
                    other = w.From;
                }
                else
                {
                    continue;
                }
                var nd = d + w.Start.DistanceTo(w.End);
                switch (page.Find(other.OwnerId))
                {
                    case DeviceObject device when nd < bestDistance:
                        best = (device, other);
                        bestDistance = nd;
                        break;
                    case JunctionObject when !dist.TryGetValue(other.OwnerId, out var known) || nd < known:
                        dist[other.OwnerId] = nd;
                        queue.Enqueue(other.OwnerId, nd);
                        break;
                }
            }
        }
        return best;
    }
}

/// <summary>Etikette kullanılabilen değişken: anahtar, Türkçe ad, grup, değer.</summary>
public sealed record WireLabelToken(string Key, string Name, string Group, Func<WireLabelContext, string> Resolve);

/// <summary>
/// Etiket değişkenleri. Yeni değişken <see cref="Register"/> ile eklenebilir (kullanıcı tanımlı alanlar için).
/// Değeri bulunamayan değişken boş döner; ne yapılacağına parçanın boş değer kuralı karar verir.
/// </summary>
public static class WireLabelTokens
{
    private static readonly List<WireLabelToken> Tokens =
    [
        new("WireNumber", "Kablo no", "Kablo", c => c.Data?.Number ?? string.Empty),
        new("CableType", "Kablo tipi", "Kablo", c => c.Data?.CableType ?? string.Empty),
        new("CrossSection", "Kesit", "Kablo", c => c.Data?.CrossSection ?? string.Empty),
        new("Color", "Damar rengi", "Kablo", c => c.Network is not null ? c.Network.WireColor(c.Page, c.Wire) : c.Data?.Color ?? string.Empty),
        new("Description", "Kablo açıklaması", "Kablo", c => c.Data?.Description ?? string.Empty),

        new("FromDevice", "Kaynak cihaz", "Kaynak", c => c.From.Device?.Reference ?? string.Empty),
        new("FromDeviceDescription", "Kaynak cihaz açıklaması", "Kaynak", c => c.From.Device?.Description ?? string.Empty),
        new("FromTerminal", "Kaynak uç", "Kaynak", c => c.From.Terminal),
        new("FromPin", "Kaynak pin kimliği", "Kaynak", c => c.From.Pin),
        new("FromPotential", "Kaynak potansiyel", "Kaynak", c => c.From.Potential),
        new("FromPage", "Kaynak sayfa", "Kaynak", c => Num(c.From.PageNumber)),

        new("ToDevice", "Hedef cihaz", "Hedef", c => c.To.Device?.Reference ?? string.Empty),
        new("ToDeviceDescription", "Hedef cihaz açıklaması", "Hedef", c => c.To.Device?.Description ?? string.Empty),
        new("ToTerminal", "Hedef uç", "Hedef", c => c.To.Terminal),
        new("ToPin", "Hedef pin kimliği", "Hedef", c => c.To.Pin),
        new("ToPotential", "Hedef potansiyel", "Hedef", c => c.To.Potential),
        new("ToPage", "Hedef sayfa", "Hedef", c => Num(c.To.PageNumber)),

        new("Potential", "Potansiyel", "Ağ", c => c.Potential?.Name ?? string.Empty),
        new("Voltage", "Gerilim", "Ağ", c => c.Potential?.Voltage ?? string.Empty),
        new("PotentialKind", "Potansiyel türü", "Ağ", c => c.Potential is { } p ? KindName(p.Kind) : string.Empty),

        new("Page", "Sayfa", "Yer", c => Num(c.Location?.PageNumber)),
        new("Column", "Kolon", "Yer", c => Num(c.Location?.Column)),
    ];

    public static IReadOnlyList<WireLabelToken> All => Tokens;

    public static WireLabelToken? Find(string key) => Tokens.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Yeni değişken ekler (aynı anahtar varsa yerine geçer).</summary>
    public static void Register(WireLabelToken token)
    {
        Tokens.RemoveAll(t => string.Equals(t.Key, token.Key, StringComparison.OrdinalIgnoreCase));
        Tokens.Add(token);
    }

    private static string Num(int? n) => n?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    private static string KindName(PotentialKind kind) => kind switch
    {
        PotentialKind.L1 or PotentialKind.L2 or PotentialKind.L3 => "Faz",
        PotentialKind.N => "Nötr",
        PotentialKind.PE => "Koruma",
        PotentialKind.DcPositive => "DC +",
        PotentialKind.DcNegative => "DC −",
        PotentialKind.Signal => "Sinyal",
        PotentialKind.Communication => "Haberleşme",
        _ => "Diğer",
    };
}

/// <summary>Biçimlendirmenin sonucu: metin, boş kalan ve tanınmayan değişkenler (önizlemede gösterilir).</summary>
public sealed record WireLabelResult(string Text, IReadOnlyList<string> EmptyTokens, IReadOnlyList<string> UnknownTokens);

/// <summary>
/// Etiket format motoru (WPF'siz): parçaları değerlerle birleştirir, boş değer kuralını uygular, metin biçimine
/// çevirir ve geri okur. Şema, PDF, önizleme ve etiket listesi aynı motoru kullanır.
/// </summary>
public static partial class WireLabelFormatter
{
    public static WireLabelResult Format(IReadOnlyList<WireLabelPart> parts, WireLabelContext context) =>
        Format(parts, key => WireLabelTokens.Find(key) is { } t ? t.Resolve(context) : null);

    /// <param name="value">Değişkenin değeri; tanınmayan değişkende null.</param>
    public static WireLabelResult Format(IReadOnlyList<WireLabelPart> parts, Func<string, string?> value)
    {
        var pieces = new List<(string Text, bool Separator)>();
        var empty = new List<string>();
        var unknown = new List<string>();
        var dropNextSeparator = false;
        foreach (var part in parts)
        {
            if (!part.IsToken)
            {
                if (dropNextSeparator)
                {
                    dropNextSeparator = false;
                    continue;
                }
                pieces.Add((part.Text, true));
                continue;
            }
            dropNextSeparator = false;
            var v = value(part.Token!);
            if (v is null)
            {
                unknown.Add(part.Token!);
                pieces.Add(("{" + part.Token + "}", false));
                continue;
            }
            if (v.Length > 0)
            {
                pieces.Add((v, false));
                continue;
            }
            empty.Add(part.Token!);
            switch (part.Empty)
            {
                case EmptyValuePolicy.Question:
                    pieces.Add(("?", false));
                    break;
                case EmptyValuePolicy.HideWithSeparator:
                    // Önündeki ayracı sil; en baştaysa arkasındakini
                    if (pieces.Count > 0 && pieces[^1].Separator)
                    {
                        pieces.RemoveAt(pieces.Count - 1);
                    }
                    else if (pieces.Count == 0)
                    {
                        dropNextSeparator = true;
                    }
                    break;
            }
        }
        var text = string.Concat(pieces.Select(p => p.Text)).Trim();
        return new WireLabelResult(text, empty, unknown);
    }

    /// <summary>Metin biçimi: değişkenler {Anahtar}, gerisi sabit metin ("{WireNumber} | {Potential}").</summary>
    public static string ToText(IEnumerable<WireLabelPart> parts)
    {
        var sb = new StringBuilder();
        foreach (var p in parts)
        {
            sb.Append(p.IsToken ? "{" + p.Token + "}" : p.Text.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal));
        }
        return sb.ToString();
    }

    /// <summary>Metin biçimini parçalara ayırır. "{{" ve "}}" düz parantezdir. Boş değer kuralı: ayraçla gizle.</summary>
    public static List<WireLabelPart> Parse(string text)
    {
        var parts = new List<WireLabelPart>();
        var literal = new StringBuilder();
        void Flush()
        {
            if (literal.Length > 0)
            {
                parts.Add(WireLabelPart.Literal(literal.ToString()));
                literal.Clear();
            }
        }
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '{' && i + 1 < text.Length && text[i + 1] == '{')
            {
                literal.Append('{');
                i++;
            }
            else if (c == '}' && i + 1 < text.Length && text[i + 1] == '}')
            {
                literal.Append('}');
                i++;
            }
            else if (c == '{' && text.IndexOf('}', i + 1) is var end and > 0)
            {
                Flush();
                var key = text[(i + 1)..end].Trim();
                parts.Add(WireLabelPart.Of(WireLabelTokens.Find(key)?.Key ?? key));
                i = end;
            }
            else
            {
                literal.Append(c);
            }
        }
        Flush();
        return parts;
    }

    /// <summary>Tanınmayan değişkenler (kaydetmeden önce kullanıcıya gösterilir).</summary>
    public static IReadOnlyList<string> UnknownTokens(IEnumerable<WireLabelPart> parts) =>
        parts.Where(p => p.IsToken && WireLabelTokens.Find(p.Token!) is null).Select(p => p.Token!).Distinct().ToList();

    /// <summary>Format yalnızca kablo numarası mı (şemada numara ile aynı sonucu verir).</summary>
    public static bool IsNumberOnly(IReadOnlyList<WireLabelPart> parts) =>
        parts.Count(p => p.IsToken) == 1 && parts.Single(p => p.IsToken).Token == "WireNumber" && parts.All(p => p.IsToken || string.IsNullOrWhiteSpace(p.Text));
}
