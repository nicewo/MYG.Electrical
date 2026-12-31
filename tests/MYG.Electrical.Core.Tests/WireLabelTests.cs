using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

/// <summary>Kablo etiketi format motoru: değişkenler, boş değer kuralı, T dalları, sayfa bağlantısı, şema ve liste.</summary>
public class WireLabelTests
{
    private static readonly BuiltInSymbolLibrary Lib = BuiltInSymbolLibrary.Instance;

    private static WireLabelPart T(string token, EmptyValuePolicy empty = EmptyValuePolicy.HideWithSeparator) => WireLabelPart.Of(token, empty);
    private static WireLabelPart L(string text) => WireLabelPart.Literal(text);

    /// <summary>
    /// +24V ──┬── H1 (X1 solda)
    ///        │
    ///        H2 (X1 üstte)
    /// </summary>
    private static (EditorSession S, DeviceObject H1, DeviceObject H2, JunctionObject J) TeeCircuit()
    {
        var s = new EditorSession(ProjectDocument.CreateNew("T"), Lib);
        s.AddObject(new PotentialObject { X = 50, Y = 50, Rotation = 270, Name = "+24V", PotentialKind = PotentialKind.DcPositive, Voltage = "24 V DC" }, select: false);
        var j = new JunctionObject { X = 100, Y = 50 };
        s.AddObject(j, select: false);
        var h1 = Lib.Find(SymbolIds.Lamp)!.CreateDevice(170, 50, "-H1");
        h1.Rotation = 90;
        var h2 = Lib.Find(SymbolIds.Lamp)!.CreateDevice(100, 110, "-H2");
        s.AddObject(h1, select: false);
        s.AddObject(h2, select: false);
        return (s, h1, h2, j);
    }

    private static WireConnection Between(EditorSession s, Guid a, Guid b) =>
        s.Wires.Single(w => w.Involves(a) && w.Involves(b));

    private static string Label(EditorSession s, WireConnection w, params WireLabelPart[] parts) =>
        WireLabelFormatter.Format(parts, WireLabelContext.Create(s.Document, s.Network, s.ActivePage, w)).Text;

    [Fact]
    public void Hidden_color_suppresses_the_plc_input_rule()
    {
        var s = new EditorSession(ProjectDocument.CreateNew("T"), Lib);
        s.Document.Settings.PlcInputWireColor = "BEYAZ";
        var plc = Lib.Find("iec.plc.di8")!.CreateDevice(100, 150, "-K1");
        var pin = plc.GetGlobalPins().First(p => plc.ConnectionPoints.Any(c => c.Id == p.PinId && c.Function == PinFunction.Input));
        var lamp = Lib.Find(SymbolIds.Lamp)!.CreateDevice(pin.Position.X, pin.Position.Y - 60, "-H1");
        s.AddObject(plc, select: false);
        s.AddObject(lamp, select: false);
        var w = s.Wires.First(x => x.Involves(plc.Id) && x.Involves(lamp.Id));
        string Color() => s.Network.WireColor(s.ActivePage, w);

        Assert.Equal("BEYAZ", Color());
        s.SetWireData(w, new WireData { ColorHidden = true });
        Assert.Equal("", Color());
        s.SetWireData(w, new WireData { Color = "MOR" });
        Assert.Equal("MOR", Color());
    }

    [Fact]
    public void Number_only_format_gives_the_wire_number()
    {
        var (s, h1, _, j) = TeeCircuit();
        var w = Between(s, j.Id, h1.Id);
        s.SetWireData(w, new WireData { Number = "101" });
        Assert.Equal("101", Label(s, w, T("WireNumber")));
        Assert.True(WireLabelFormatter.IsNumberOnly(WireLabelPresets.Number.Parts));
    }

    [Fact]
    public void Device_and_terminal_of_each_segment_and_tee_branch_resolve_to_nearest_device()
    {
        var (s, h1, h2, j) = TeeCircuit();
        var toH1 = Between(s, j.Id, h1.Id);
        var toH2 = Between(s, j.Id, h2.Id);
        WireLabelPart[] format = [T("FromDevice"), L(":"), T("FromTerminal"), L(" → "), T("ToDevice"), L(":"), T("ToTerminal")];

        var a = Label(s, toH1, format);
        var b = Label(s, toH2, format);
        // Aynı netteki iki parça farklı etiket alır; T düğümü ucu öbür daldaki en yakın cihaz olur
        Assert.NotEqual(a, b);
        Assert.Contains("-H1:X", a);
        Assert.Contains("-H2:X", b);
        Assert.Contains("-H1:X", b); // H2 dalının düğüm ucu: öbür daldaki en yakın cihaz H1
        Assert.Contains("-H2:X", a); // ve tersi
        Assert.Equal(s.Network.NetOf(toH1.From), s.Network.NetOf(toH2.From));
    }

    [Fact]
    public void Potentials_and_voltage_come_from_the_network()
    {
        var (s, h1, _, j) = TeeCircuit();
        var supply = s.Wires.Single(w => w.Involves(j.Id) && !w.Involves(h1.Id) && s.ActivePage.Find(w.From.OwnerId) is PotentialObject or JunctionObject
                                          && (s.ActivePage.Find(w.From.OwnerId) is PotentialObject || s.ActivePage.Find(w.To.OwnerId) is PotentialObject));
        Assert.Equal("+24V → +24V", Label(s, supply, T("FromPotential"), L(" → "), T("ToPotential")));
        Assert.Equal("+24V | 24 V DC | DC +", Label(s, supply, T("Potential"), L(" | "), T("Voltage"), L(" | "), T("PotentialKind")));
        // Potansiyel ucunda cihaz yok: ayraçla birlikte gizlenir
        var text = Label(s, supply, T("FromDevice"), L(" → "), T("ToDevice"));
        Assert.DoesNotContain("→ →", text);
    }

    [Fact]
    public void Empty_value_policies()
    {
        string F(params WireLabelPart[] parts) => WireLabelFormatter.Format(parts, k => k switch
        {
            "FromDevice" => "-Q1",
            "FromTerminal" => "",
            "ToDevice" => "-T1",
            "ToTerminal" => "L1",
            _ => null,
        }).Text;

        Assert.Equal("-Q1 → -T1:L1", F(T("FromDevice"), L(":"), T("FromTerminal"), L(" → "), T("ToDevice"), L(":"), T("ToTerminal")));
        Assert.Equal("-Q1: → -T1", F(T("FromDevice"), L(":"), T("FromTerminal", EmptyValuePolicy.Hide), L(" → "), T("ToDevice")));
        Assert.Equal("-Q1:? → -T1", F(T("FromDevice"), L(":"), T("FromTerminal", EmptyValuePolicy.Question), L(" → "), T("ToDevice")));
        // En baştaki boş değişken arkasındaki ayracı götürür
        Assert.Equal("-T1", F(T("FromTerminal"), L(" → "), T("ToDevice")));

        var result = WireLabelFormatter.Format([T("FromTerminal"), L("/"), T("ToDevice")], k => k == "FromTerminal" ? "" : "-T1");
        Assert.Equal(["FromTerminal"], result.EmptyTokens);
    }

    [Fact]
    public void Unknown_tokens_are_reported_and_text_form_round_trips()
    {
        var parts = WireLabelFormatter.Parse("{WireNumber} | {FromDevce}:{fromterminal} {{x}}");
        Assert.Equal(["FromDevce"], WireLabelFormatter.UnknownTokens(parts));
        Assert.Equal("FromTerminal", parts.First(p => p.IsToken && p.Token!.StartsWith("From", StringComparison.Ordinal) && p.Token != "FromDevce").Token);
        Assert.Equal("{WireNumber} | {FromDevce}:{FromTerminal} {{x}}", WireLabelFormatter.ToText(parts));
        var r = WireLabelFormatter.Format(parts, k => k == "WireNumber" ? "7" : k == "FromTerminal" ? "13" : null);
        Assert.Equal(["FromDevce"], r.UnknownTokens);
        Assert.Contains("{x}", r.Text);
    }

    [Fact]
    public void Page_link_end_uses_link_name_and_target_page()
    {
        var doc = ProjectDocument.CreateNew("L");
        var p1 = doc.Pages[1];
        var p2 = new Page { Name = "Kumanda" };
        doc.Pages.Add(p2);
        var lamp = Lib.Find(SymbolIds.Lamp)!.CreateDevice(100, 50, "-H1");
        lamp.Rotation = 90; // X1 solda, X2 sağda
        p1.Objects.AddRange([new PotentialObject { X = 50, Y = 50, Rotation = 270, Name = "L1", PotentialKind = PotentialKind.L1 }, lamp,
            new PageLinkObject { X = 300, Y = 50, Name = "K1" }]);
        p2.Objects.Add(new PageLinkObject { X = 60, Y = 80, Rotation = 180, Name = "K1" });
        var net = ProjectNetwork.Build(doc, Lib);

        var w = net.Wires[p1].Single(x => p1.Find(x.From.OwnerId) is PageLinkObject || p1.Find(x.To.OwnerId) is PageLinkObject);
        var ctx = WireLabelContext.Create(doc, net, p1, w);
        var linkEnd = p1.Find(w.From.OwnerId) is PageLinkObject ? ctx.From : ctx.To;
        Assert.Equal("K1", linkEnd.Name);
        Assert.Equal(3, linkEnd.PageNumber);
        Assert.Null(linkEnd.Device);
    }

    [Fact]
    public void Locked_manual_number_survives_renumbering_and_appears_in_label()
    {
        var (s, h1, _, j) = TeeCircuit();
        var w = Between(s, j.Id, h1.Id);
        s.SetWireData(w, new WireData { Number = "X99", NumberLocked = true });
        s.NumberWires(renumberAll: true);
        Assert.Equal("X99 | +24V", Label(s, w, T("WireNumber"), L(" | "), T("Potential")));
    }

    [Fact]
    public void Schematic_shows_label_when_enabled_and_matches_marker_list()
    {
        var (s, h1, _, j) = TeeCircuit();
        var w = Between(s, j.Id, h1.Id);
        s.SetWireData(w, new WireData { Number = "5" });
        var settings = s.Document.Settings.WireLabel;
        settings.Parts = [T("WireNumber"), L(" "), T("ToDevice")];
        var composer = new SceneComposer(Lib) { Document = s.Document, Network = s.Network };

        var numberOnly = new TextSink();
        composer.ComposeWires(s.ActivePage, s.Wires, numberOnly);
        Assert.Contains("5", numberOnly.Texts);

        settings.ShowOnSchematic = true;
        var full = new TextSink();
        composer.ComposeWires(s.ActivePage, s.Wires, full);
        var expected = Label(s, w, settings.Parts.ToArray());
        Assert.Contains(expected, full.Texts);

        // Etiket listesi aynı metni üretir, her uç için bir satır
        var markers = ProjectReports.WireMarkers(s.Document, s.Network);
        Assert.Equal(2, markers.Rows.Count(r => r[0] == expected));
    }

    private sealed class TextSink : ISceneSink
    {
        public List<string> Texts { get; } = [];
        public void DrawText(string text, Point2D position, double height, uint color, TextAlign align = TextAlign.Left, bool bold = false) => Texts.Add(text);
        public void DrawLine(Point2D a, Point2D b, StrokeStyle stroke) { }
        public void DrawRectangle(Rect2D rect, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawEllipse(Point2D center, double radiusX, double radiusY, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawArc(Point2D center, double radius, double startAngle, double sweepAngle, StrokeStyle stroke) { }
        public void DrawPolygon(IReadOnlyList<Point2D> points, bool closed, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawImage(string path, Rect2D rect) { }
        public bool DrawImageData(string id, byte[] data, Rect2D rect) => true;
    }
}
