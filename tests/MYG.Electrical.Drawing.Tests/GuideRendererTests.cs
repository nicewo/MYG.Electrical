using System.IO;
using System.Windows.Documents;
using MYG.Electrical.App.Services;

namespace MYG.Electrical.Drawing.Tests;

public sealed class GuideRendererTests
{
    [Fact]
    public void AllTopics_Render_AndInternalLinksResolve() => Sta.Run(() =>
    {
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "kilavuz"), "*.md");
        Assert.Equal(16, files.Length);

        var links = new List<(string From, string Url)>();
        var pages = files.ToDictionary(f => Path.GetFileName(f), f =>
            GuideRenderer.Render(File.ReadAllText(f), _ => null, _ => { }));
        foreach (var (name, page) in pages)
        {
            Assert.False(string.IsNullOrWhiteSpace(page.Title), name);
            Collect(page.Document, name, links);
        }

        foreach (var (from, url) in links.Where(l => !l.Url.Contains("://")))
        {
            var parts = url.Split('#', 2);
            var file = parts[0].Length == 0 ? from : parts[0];
            Assert.True(pages.TryGetValue(file, out var target), $"{from}: {url}");
            if (parts.Length > 1)
            {
                Assert.True(target!.Headings.Any(h => h.Anchor == parts[1]), $"{from}: {url}");
            }
        }
    });

    [Fact]
    public void Markdown_Elements_AreConverted() => Sta.Run(() =>
    {
        var page = GuideRenderer.Render("# İlk Başlık\n\n- a\n  - b\n\n| x | y |\n|---|---|\n| 1 | 2 |\n\n```\nkod\n```\n", _ => null, _ => { });

        Assert.Equal("ilk-başlık", page.Headings[0].Anchor);
        var list = Assert.Single(page.Document.Blocks.OfType<List>());
        Assert.Single(list.ListItems.First().Blocks.OfType<List>());
        Assert.Equal(2, Assert.Single(page.Document.Blocks.OfType<Table>()).RowGroups[0].Rows.Count);
    });

    private static void Collect(System.Windows.DependencyObject node, string from, List<(string, string)> links)
    {
        if (node is Hyperlink { ToolTip: string url })
        {
            links.Add((from, url));
        }
        foreach (var child in System.Windows.LogicalTreeHelper.GetChildren(node).OfType<System.Windows.DependencyObject>())
        {
            Collect(child, from, links);
        }
    }
}
