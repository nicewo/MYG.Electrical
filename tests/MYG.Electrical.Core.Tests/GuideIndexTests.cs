using MYG.Electrical.Core.Help;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Tests;

public class GuideIndexTests
{
    private static readonly GuideIndex Index = new(
    [
        ("05-cizim", "# Çizim\n\n## Genel\nSigorta seçimi burada anlatılır.\n\n## Kablo\n**Işık** için [bağlantı](x.md)."),
        ("07-cihazlar", "# Cihazlar\n\n## Sigorta seçimi\nAkıma göre yapılır."),
    ]);

    [Theory]
    [InlineData("sigorta secimi")]
    [InlineData("SİGORTA SEÇİMİ")]
    [InlineData("SIGORTA SECIMI")]
    public void Search_matches_Turkish_case_and_unaccented_text(string query) =>
        Assert.Equal(2, Index.Search(query).Count);

    [Theory]
    [InlineData("KABLO")]
    [InlineData("isik")]
    [InlineData("IŞIK")]
    public void Search_finds_the_heading_section(string query)
    {
        var hit = Assert.Single(Index.Search(query));
        Assert.Equal(("05-cizim", "Çizim", "Kablo", "kablo"), (hit.Topic, hit.Title, hit.Heading, hit.Anchor));
        Assert.Equal("Işık için bağlantı.", hit.Snippet);
    }

    [Fact]
    public void Search_requires_every_word()
    {
        Assert.Equal("07-cihazlar", Assert.Single(Index.Search("sigorta akima")).Topic);
        Assert.Empty(Index.Search("sigorta yokboyle"));
    }

    [Fact]
    public void Search_puts_heading_matches_first() =>
        Assert.Equal(["07-cihazlar", "05-cizim"], Index.Search("sigorta").Select(h => h.Topic));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_search_has_no_results(string? query) => Assert.Empty(Index.Search(query));

    private static string? Topic(PageType page, bool wire, params DrawingObject[] selected) =>
        GuideIndex.TopicFor(page, selected, wire, _ => null);

    [Fact]
    public void F1_follows_page_and_selection()
    {
        var device = new DeviceObject { SymbolId = "iec.contactor" };

        Assert.Equal("11-pano", Topic(PageType.PanelLayout, false, device));
        Assert.Equal("03-kapak", Topic(PageType.Cover, false));
        Assert.Equal("06-kablolama", Topic(PageType.Schematic, true));
        Assert.Equal("06-kablolama", Topic(PageType.Schematic, false, new DeviceObject { SymbolId = "iec.terminal" }));
        Assert.Equal("06-kablolama", Topic(PageType.Schematic, false, new PotentialObject()));
        Assert.Equal("06-kablolama", Topic(PageType.Schematic, false, new PageLinkObject()));
        Assert.Equal("08-plc-ve-surucu", Topic(PageType.Schematic, false, new DeviceObject { SymbolId = "vfd.veichi.ac10" }));
        var plc = new SymbolDefinition { Id = "iec.plc.cpu", Name = "CPU", Category = "PLC CPU" };
        Assert.Equal("08-plc-ve-surucu", GuideIndex.TopicFor(PageType.Schematic, [new DeviceObject { SymbolId = plc.Id }], false, _ => plc));
        Assert.Equal("07-cihazlar", Topic(PageType.Schematic, false, device));
        Assert.Null(Topic(PageType.Schematic, false));
    }

    [Fact]
    public void Every_mapped_topic_file_exists()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "docs", "kilavuz")))
        {
            root = root.Parent;
        }
        Assert.NotNull(root);
        Assert.All(GuideIndex.MappedTopics, t => Assert.True(File.Exists(Path.Combine(root.FullName, "docs", "kilavuz", t + ".md")), t));
    }
}
