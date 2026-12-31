using System.Text.Json;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Symbols;
using Xunit;

namespace MYG.Electrical.Core.Tests;

public class ProjectGridFixTests
{
    private const double K = 0.832;

    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;

    private static List<string> Wires(Page p) =>
        new AutoWireEngine().Compute(p.Objects).Select(w => $"{w.From}>{w.To}").Order().ToList();

    private static List<string> Numbers(Page p) => p.WireData.Select(w => $"{w.A}-{w.B}={w.Number}").Order().ToList();

    private static Page AddFuses(EditorSession s, Page page)
    {
        s.ActivePage = page;
        s.AddObject(Lib.Find(SymbolIds.Fuse)!.CreateDevice(70, 40, "-F1"));
        s.AddObject(Lib.Find(SymbolIds.Fuse)!.CreateDevice(70, 100, "-F2"));
        return page;
    }

    private static void Shrink(Page page)
    {
        foreach (var d in page.Objects.OfType<DeviceObject>())
        {
            // Eski sürüm küçülttükten sonra ortalıyordu: 70 mm → 59.057 mm.
            (d.X, d.Y, d.Scale) = (d.X * K + 0.817, d.Y * K + 1.1, d.Scale * K);
        }
        page.DrawingScale = K;
    }

    [Fact]
    public void Off_grid_page_is_fixed_others_stay_and_undo_restores()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(format: PageFormat.A4), Lib);
        var broken = AddFuses(s, s.Document.Pages[^1]);
        var clean = AddFuses(s, s.AddPage(PageType.Schematic));
        s.NumberWires(renumberAll: true);
        Shrink(broken);
        var wires = Wires(broken);
        var numbers = Numbers(broken);
        Assert.NotEmpty(wires);
        Assert.NotEmpty(numbers);
        var before = JsonSerializer.Serialize(s.Document.Pages);
        var cleanBefore = JsonSerializer.Serialize(clean);
        Assert.Equal([broken], s.OffGridPages());

        var result = s.AlignProjectToGrid();

        Assert.Equal(1, result.ChangedPages);
        Assert.Empty(result.Skipped);
        Assert.Empty(s.OffGridPages());
        Assert.Equal(wires, Wires(broken));
        Assert.Equal(numbers, Numbers(broken));
        Assert.Equal(cleanBefore, JsonSerializer.Serialize(clean));

        s.Undo();
        Assert.Equal(before, JsonSerializer.Serialize(s.Document.Pages));
    }

    [Fact]
    public void Page_with_one_nudged_object_is_left_and_reported()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(format: PageFormat.A4), Lib);
        var page = AddFuses(s, s.Document.Pages[^1]);
        page.Objects.OfType<DeviceObject>().First().Move(1.3, 0);
        var before = JsonSerializer.Serialize(s.Document.Pages);

        var result = s.AlignProjectToGrid();

        Assert.Equal(0, result.ChangedPages);
        Assert.Equal([page.Name], result.Skipped);
        Assert.Equal(before, JsonSerializer.Serialize(s.Document.Pages));
    }
}
