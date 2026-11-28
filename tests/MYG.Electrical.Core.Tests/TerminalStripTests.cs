using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

/// <summary>Klemens blokları: sıraya eklenen klemensin numarası, blok adının gösterimi ve köprüler.</summary>
public class TerminalStripTests
{
    private static readonly BuiltInSymbolLibrary Catalog = BuiltInSymbolLibrary.Instance;

    private static EditorSession NewSession() => new(ProjectDocument.CreateNew("Test"), Catalog);

    private static DeviceObject Terminal(EditorSession s, double x, double y) =>
        s.PlaceSymbol(Catalog.Find(SymbolIds.Terminal)!, new Point2D(x, y));

    private static void Potential(EditorSession s, double x, double y, string name) =>
        s.AddObject(new PotentialObject { X = x, Y = y, Name = name, PotentialKind = PotentialObject.GuessKind(name) }, select: false);

    [Fact]
    public void Terminals_added_to_the_right_continue_the_strip_numbers()
    {
        var s = NewSession();
        var t1 = Terminal(s, 100, 100);
        var t2 = Terminal(s, 110, 100);
        var t3 = Terminal(s, 130, 100);

        Assert.All(new[] { t1, t2, t3 }, t => Assert.Equal("-X1", t.Reference));
        Assert.Equal(["1", "2", "3"], new[] { t1.TerminalNumber, t2.TerminalNumber, t3.TerminalNumber });
        Assert.Equal("-X1:2", TerminalStrips.Designation(t2));

        // Blok adı yalnızca sıranın ilk klemensinde; numaralar her klemenste
        var layout = s.Annotations;
        Assert.NotNull(layout.DeviceLabel(t1));
        Assert.Null(layout.DeviceLabel(t2));
        Assert.Null(layout.DeviceLabel(t3));
        Assert.Equal("3", Assert.Single(layout.PinLabels(t3)).Text);

        // Başka hizadaki klemens yeni blok açar
        var other = Terminal(s, 100, 150);
        Assert.Equal("-X2", other.Reference);
        Assert.Equal("1", other.TerminalNumber);

        // İlk klemens silinince blok adı sıradakine geçer
        s.Select(t1);
        s.DeleteSelection();
        Assert.NotNull(s.Annotations.DeviceLabel(t2));
    }

    [Fact]
    public void Strip_terminals_do_not_raise_duplicate_tag_errors_but_duplicate_numbers_do()
    {
        var s = NewSession();
        Terminal(s, 100, 100);
        var t2 = Terminal(s, 110, 100);
        var findings = DrcEngine.Run(s.Document, s.Network, Catalog);
        Assert.DoesNotContain(findings, f => f.Code is "DRC-TAG-01" or "DRC-TERM-01" or "DRC-TERM-02");

        s.SetProperty(t2, "Klemens no", () => t2.TerminalNumber, x => t2.TerminalNumber = x, "1");
        Assert.Contains(DrcEngine.Run(s.Document, s.Network, Catalog), f => f.Code == "DRC-TERM-02");
    }

    [Fact]
    public void Neighbour_on_same_potential_is_bridged_automatically_different_potential_is_not()
    {
        var s = NewSession();
        Potential(s, 100, 80, "+24V");
        Potential(s, 110, 80, "+24V");
        Potential(s, 120, 80, "L1");
        var a = Terminal(s, 100, 100);
        var b = Terminal(s, 110, 100);
        var c = Terminal(s, 120, 100);

        Assert.Contains(s.ActivePage.TerminalBridges, x => x.Connects(a.Id, b.Id));
        Assert.DoesNotContain(s.ActivePage.TerminalBridges, x => x.Involves(c.Id));
    }

    [Fact]
    public void Bridge_stays_when_terminals_are_moved_apart_and_connects_the_net()
    {
        var s = NewSession();
        var a = Terminal(s, 100, 100);
        var b = Terminal(s, 105, 100);
        s.SelectMany([a, b]);
        Assert.Equal(1, s.BridgeSelectedTerminals());
        Assert.Equal(s.Network.NetOf(new PinRef(a.Id, "1")), s.Network.NetOf(new PinRef(b.Id, "1")));

        s.Select(b);
        s.MoveSelection(40, 0);
        Assert.Single(s.ActivePage.TerminalBridges);
        Assert.Equal(s.Network.NetOf(new PinRef(a.Id, "1")), s.Network.NetOf(new PinRef(b.Id, "2")));

        // Tek klemens seçiliyken köprüsünü kaldır; geri alınabilir
        Assert.Equal(1, s.RemoveSelectedBridges());
        Assert.Empty(s.ActivePage.TerminalBridges);
        Assert.NotEqual(s.Network.NetOf(new PinRef(a.Id, "1")), s.Network.NetOf(new PinRef(b.Id, "1")));
        s.Undo();
        Assert.Single(s.ActivePage.TerminalBridges);
    }

    [Fact]
    public void Terminal_plan_shows_designation_and_bridges_bom_counts_terminals()
    {
        var s = NewSession();
        var a = Terminal(s, 100, 100);
        var b = Terminal(s, 110, 100);
        Terminal(s, 120, 100);
        s.SelectMany([a, b]);
        s.BridgeSelectedTerminals();

        var plan = ProjectReports.TerminalPlan(s.Document, s.Network, Catalog);
        Assert.Equal(["-X1:1", "-X1:2", "-X1:3"], plan.Rows.Select(r => r[0]));
        var bridgeColumn = plan.Headers.ToList().IndexOf("Köprü");
        Assert.Equal("-X1:2", plan.Rows[0][bridgeColumn]);
        Assert.Equal("", plan.Rows[2][bridgeColumn]);

        var bom = ProjectReports.BillOfMaterials(s.Document);
        Assert.Equal("3", Assert.Single(bom.Rows, r => r[^1].Contains("-X1", StringComparison.Ordinal))[1]);
    }

    [Fact]
    public void Pasted_terminals_get_new_strip_with_continuous_numbers()
    {
        var s = NewSession();
        var a = Terminal(s, 100, 100);
        var b = Terminal(s, 110, 100);
        s.SelectMany([a, b]);
        s.CopySelection();
        s.Paste();

        var pasted = s.SelectedObjects.OfType<DeviceObject>().OrderBy(d => d.X).ToList();
        Assert.Equal(2, pasted.Count);
        Assert.All(pasted, d => Assert.Equal("-X2", d.Reference));
        Assert.Equal(["1", "2"], pasted.Select(d => d.TerminalNumber));
    }

    [Fact]
    public void Validator_drops_bridges_to_missing_terminals()
    {
        var s = NewSession();
        var a = Terminal(s, 100, 100);
        s.ActivePage.TerminalBridges.Add(new TerminalBridge { A = a.Id, B = Guid.NewGuid() });
        s.ActivePage.TerminalBridges.Add(null!);
        ProjectValidator.Repair(s.Document);
        Assert.Empty(s.ActivePage.TerminalBridges);
    }
}
