using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace MYG.Electrical.Core.Tests;

/// <summary>Kılavuzdaki menü yollarını ve kısayol tablosunu programın kaynak dosyalarıyla karşılaştırır.</summary>
public class GuideMenuTests
{
    private const string Arrow = " → ";

    private static readonly string Root = FindRoot();

    private static readonly XDocument Xaml = XDocument.Load(
        Path.Combine(Root, "src", "MYG.Electrical.App", "Views", "MainWindow.xaml"));

    [Fact]
    public void Guide_menu_paths_exist_in_the_program()
    {
        var menu = ReadMenu();

        // Denetimin kendisi: bozuk bir menü adı yakalanmalı.
        var broken = Assert.Single(CheckPaths("ornek.md", "Metin\n**Proje → Cihazlari yeniden\nnumaralandır**", menu));
        Assert.StartsWith("ornek.md:2:", broken);
        Assert.Contains("Cihazları yeniden numaralandır", broken);

        var errors = Directory.GetFiles(Path.Combine(Root, "docs", "kilavuz"), "*.md")
            .Order(StringComparer.Ordinal)
            .SelectMany(f => CheckPaths(Path.GetFileName(f), File.ReadAllText(f), menu))
            .ToList();

        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    [Fact]
    public void Guide_shortcut_table_matches_the_program()
    {
        var program = CatalogKeys().Concat(XamlKeys()).ToList();
        var guide = GuideKeys().ToList();

        var errors = guide
            .Where(g => program.All(p => p.Key != g.Key))
            .Select(g => $"{g.Where}: '{g.Key}' programda yok")
            .Concat(program
                .Where(p => guide.All(g => g.Key != p.Key))
                .DistinctBy(p => p.Key)
                .Select(p => $"{p.Where}: '{p.Key}' 16-kisayollar.md tablosunda yok"))
            .ToList();

        Assert.NotEmpty(guide);
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    [Fact]
    public void Guide_images_exist_and_all_screenshots_are_used()
    {
        var guide = Path.Combine(Root, "docs", "kilavuz");
        var links = Directory.GetFiles(guide, "*.md")
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"!\[[^\]]*\]\((?<path>[^)\s]+)\)|<img\b[^>]*\bsrc=""(?<path>[^""]+)""")
                .Select(m => (File: Path.GetFileName(f), Path: Path.GetFullPath(m.Groups["path"].Value, guide))))
            .ToList();

        var errors = links
            .Where(l => !File.Exists(l.Path))
            .Select(l => $"{l.File}: resim yok: {l.Path}")
            .Concat(Directory.GetFiles(Path.Combine(Root, "docs", "images", "kilavuz"))
                .Where(f => links.All(l => !string.Equals(l.Path, f, StringComparison.Ordinal)))
                .Select(f => $"kullanılmayan resim: {Path.GetFileName(f)}"))
            .ToList();

        Assert.NotEmpty(links);
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    private sealed record Node(string Name, bool Dynamic, List<Node> Children);

    private static Node ReadMenu()
    {
        var menu = Xaml.Descendants().First(e => e.Name.LocalName == "Menu");
        return new Node("", false, Items(menu));

        static List<Node> Items(XElement parent) => parent.Elements()
            .Where(e => e.Name.LocalName == "MenuItem")
            .Select(e =>
            {
                var children = Items(e);
                // Çalışma anında doldurulan alt menülerin içeriği xaml'dan bilinemez.
                var dynamic = e.Attribute("ItemsSource") is not null || children.Any(c => c.Name == "");
                return new Node(Normalize((string?)e.Attribute("Header") ?? ""), dynamic, children);
            })
            .ToList();
    }

    private static string Normalize(string header) =>
        Regex.Replace(header.Replace("_", "").Replace("…", "").Trim(), @"\s*\([^()]*\)$", "");

    private static IEnumerable<string> CheckPaths(string file, string markdown, Node menu)
    {
        var (text, lines) = Flatten(markdown);

        for (var at = text.IndexOf(Arrow, StringComparison.Ordinal); at >= 0;
             at = text.IndexOf(Arrow, at + 1, StringComparison.Ordinal))
        {
            var before = text[..at];
            var node = menu.Children.FirstOrDefault(m => before.EndsWith(m.Name, StringComparison.Ordinal)
                && (before.Length == m.Name.Length || !char.IsLetterOrDigit(before[^(m.Name.Length + 1)])));
            var path = node?.Name;
            var pos = at;

            while (node is { Dynamic: false, Children.Count: > 0 }
                   && text.AsSpan(pos).StartsWith(Arrow, StringComparison.Ordinal))
            {
                pos += Arrow.Length;
                var rest = text[pos..];
                var next = node.Children
                    .Where(c => c.Name.Length > 0 && rest.StartsWith(c.Name, StringComparison.Ordinal)
                        && (rest.Length == c.Name.Length || !char.IsLetterOrDigit(rest[c.Name.Length])))
                    .MaxBy(c => c.Name.Length);

                if (next is null)
                {
                    var written = rest[..Math.Min(rest.Length, 40)];
                    var closest = node.Children.Where(c => c.Name.Length > 0)
                        .MinBy(c => Distance(c.Name, rest[..Math.Min(rest.Length, c.Name.Length)]) / (double)c.Name.Length)!;
                    yield return $"{file}:{lines[pos]}: '{path}{Arrow}{written}' menüde yok; en yakın: '{path}{Arrow}{closest.Name}'";
                    break;
                }

                node = next;
                path += Arrow + next.Name;
                pos += next.Name.Length;
                pos += Regex.Match(text[pos..], @"^ \([^()]*\)").Length;
            }
        }
    }

    /// <summary>Markdown işaretlerini atar, satır sonlarını boşluğa çevirir; her karakterin satır numarasını tutar.</summary>
    private static (string Text, List<int> Lines) Flatten(string markdown)
    {
        var text = new StringBuilder();
        var lines = new List<int>();
        var line = 1;
        foreach (var ch in markdown)
        {
            if (ch is not ('*' or '_' or '"' or '…'))
            {
                var c = char.IsWhiteSpace(ch) ? ' ' : ch;
                if (c != ' ' || (text.Length > 0 && text[^1] != ' '))
                {
                    text.Append(c);
                    lines.Add(line);
                }
            }

            if (ch == '\n')
                line++;
        }

        return (text.ToString(), lines);
    }

    private static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(above, row[j - 1]) + 1, diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = above;
            }
        }

        return row[b.Length];
    }

    private static IEnumerable<(string Key, string Where)> CatalogKeys()
    {
        var lines = File.ReadAllLines(Path.Combine(Root, "src", "MYG.Electrical.App", "ShortcutCatalog.cs"));
        for (var i = 0; i < lines.Length; i++)
        {
            var match = Regex.Match(lines[i], @"^\s*\(""(?<group>[^""]+)"", ""(?<keys>[^""]+)"",");
            if (!match.Success || match.Groups["group"].Value == "Fare")
                continue;

            foreach (var key in match.Groups["keys"].Value.Split(" / "))
                yield return (key, $"ShortcutCatalog.cs:{i + 1}");
        }
    }

    private static IEnumerable<(string Key, string Where)> XamlKeys() => Xaml.Descendants()
        .Select(e => (string?)e.Attribute("InputGestureText"))
        .OfType<string>()
        // Menüdeki yakınlaştırma tuşları sayısal tuş takımına bağlıdır (KeyBinding Add / Subtract).
        .Select(k => k switch { "Ctrl++" => "Ctrl+Num+", "Ctrl+-" => "Ctrl+Num−", _ => k })
        .Select(k => (k, "MainWindow.xaml"));

    private static IEnumerable<(string Key, string Where)> GuideKeys()
    {
        var lines = File.ReadAllLines(Path.Combine(Root, "docs", "kilavuz", "16-kisayollar.md"));
        var inKeyTable = false;
        for (var i = 0; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith('|'))
            {
                inKeyTable = false;
                continue;
            }

            var first = lines[i].Split('|')[1].Trim();
            if (first == "Kısayol")
                inKeyTable = true;
            else if (inKeyTable && !first.StartsWith('-'))
                foreach (var key in first.Split(" / "))
                    yield return (key, $"16-kisayollar.md:{i + 1}");
        }
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MYG.Electrical.slnx")))
            dir = dir.Parent;

        return dir?.FullName ?? throw new DirectoryNotFoundException("MYG.Electrical.slnx bulunamadı");
    }
}
