using System.Text.Json;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Symbols;
using Xunit;

namespace MYG.Electrical.Core.Tests;

public class ProjectPaperTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;

    private static string Snapshot(EditorSession s) =>
        JsonSerializer.Serialize(s.Document.Pages) + s.Document.Settings.PaperFormat;

    private static List<string> Wires(EditorSession s) => s.Document.Pages
        .SelectMany(p => new AutoWireEngine().Compute(p.Objects).Select(w => $"{p.Id}:{w.From}>{w.To}"))
        .Order().ToList();

    private static List<string> Numbers(EditorSession s) => s.Document.Pages
        .SelectMany(p => p.WireData.Select(w => $"{p.Id}:{w.A}-{w.B}={w.Number}"))
        .Order().ToList();

    [Fact]
    public void A3_project_moves_to_A4_and_undo_redo_is_exact()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(format: PageFormat.A3), Lib);
        foreach (var page in new[] { s.Document.Pages[^1], s.AddPage(PageType.Schematic) })
        {
            s.ActivePage = page;
            s.AddObject(Lib.Find(SymbolIds.Fuse)!.CreateDevice(360, 40, "-F1"));
            s.AddObject(Lib.Find(SymbolIds.Fuse)!.CreateDevice(360, 240, "-F2"));
        }
        s.NumberWires(renumberAll: true);
        var panel = s.AddPanelPage(1200, 800, 250);
        panel.SetFormat(PageFormat.A3, panel.Orientation);
        var enclosure = PanelGeometry.Enclosure(panel)!;
        var wires = Wires(s);
        var numbers = Numbers(s);
        Assert.NotEmpty(numbers);
        var before = Snapshot(s);

        var result = s.SetProjectPaper(PageFormat.A4);

        Assert.Equal(s.Document.Pages.Count, result.ChangedPages);
        Assert.Empty(result.NotFitting);
        Assert.Equal(PageFormat.A4, s.Document.Settings.PaperFormat);
        Assert.All(s.Document.Pages, p => Assert.Equal(PageFormat.A4, p.Format));
        foreach (var page in s.Document.Pages.Where(p => !PanelGeometry.IsPanelPage(p)))
        {
            var area = PageLayout.DrawingArea(page, s.Document.Settings.Frame).Inflate(0.001);
            Assert.All(page.Objects, o => Assert.True(area.Contains(ObjectBounds.Get(o, Lib)), page.Name));
        }
        Assert.True(PanelGeometry.Fits(panel, panel.PanelScale, s.Document.Settings.Frame));
        Assert.Equal((1200, 800), (enclosure.RealWidthMm, enclosure.RealHeightMm));
        Assert.Equal(wires, Wires(s));
        Assert.Equal(numbers, Numbers(s));
        var after = Snapshot(s);

        s.Undo();
        Assert.Equal(before, Snapshot(s));
        s.Redo();
        Assert.Equal(after, Snapshot(s));
    }

    [Theory]
    [InlineData(PageFormat.A3, PageFormat.A4)]
    [InlineData(PageFormat.A4, PageFormat.A3)]
    public void Cover_template_follows_project_paper_and_undoes_in_one_step(PageFormat paper, PageFormat templateFormat)
    {
        var s = new EditorSession(ProjectDocument.CreateNew(format: paper), Lib);
        var cover = s.Document.Pages[0];
        var before = Snapshot(s);

        s.ApplyCoverTemplate(CoverTemplate.Eplan(templateFormat), cover);

        Assert.Equal(paper, cover.Format);
        var area = PageLayout.DrawingArea(cover, s.Document.Settings.Frame).Inflate(0.001);
        Assert.NotEmpty(cover.Objects);
        Assert.All(cover.Objects, o => Assert.True(area.Contains(ObjectBounds.Get(o, Lib))));
        s.Undo();
        Assert.Equal(before, Snapshot(s));
    }

    [Fact]
    public void New_page_uses_project_paper()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Lib);
        s.ActivePage.SetFormat(PageFormat.A2, PageOrientation.Landscape);

        Assert.Equal(PageFormat.A4, s.AddPage(PageType.Schematic).Format);
    }
}
