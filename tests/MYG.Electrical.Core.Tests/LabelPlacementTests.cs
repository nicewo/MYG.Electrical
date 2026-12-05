using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

/// <summary>Tanımlayıcı metinlerin konumu: cihaz etiketi, pin numaraları, kablo numarası, otomatik düzen ve yazı ayarları.</summary>
public class LabelPlacementTests
{
    private static readonly BuiltInSymbolLibrary Catalog = BuiltInSymbolLibrary.Instance;

    private static EditorSession NewSession()
    {
        // Bu testler klasik etiket (sağda) için; EPLAN etiketi (solda) ayrı test
        var doc = ProjectDocument.CreateNew("Test");
        doc.Settings.Display.EplanLabels = false;
        return new(doc, Catalog);
    }

    private static DeviceObject Place(EditorSession s, string symbol, double x, double y) => s.PlaceSymbol(Catalog.Find(symbol)!, new Point2D(x, y));

    [Fact]
    public void Default_label_is_right_of_symbol_and_presets_move_it_around()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        var layout = s.Annotations;
        var symbol = ObjectBounds.SymbolBounds(k, Catalog);

        var right = layout.DeviceLabel(k, LabelPlacement.Right)!;
        var left = layout.DeviceLabel(k, LabelPlacement.Left)!;
        var top = layout.DeviceLabel(k, LabelPlacement.Top)!;
        var bottom = layout.DeviceLabel(k, LabelPlacement.Bottom)!;

        Assert.True(right.Bounds.Left > symbol.Right);
        Assert.True(left.Bounds.Right < symbol.Left);
        Assert.Equal(TextAlign.Right, left.Lines[0].Align);
        Assert.True(top.Bounds.Bottom < symbol.Top);
        Assert.True(bottom.Bounds.Top > symbol.Bottom);
        Assert.Null(layout.DeviceLabel(k, LabelPlacement.Hidden));
    }

    [Fact]
    public void Dragged_label_keeps_offset_moves_with_device_and_is_undoable()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        var before = s.Annotations.DeviceLabel(k)!.Bounds;
        var state = EditorSession.LabelState.Of(k);

        s.PreviewLabelOffset(k, new Point2D(3, -4));
        s.CommitLabelOffset(k, state);
        var moved = s.Annotations.DeviceLabel(k)!.Bounds;
        Assert.Equal(before.Left + 3, moved.Left, 6);
        Assert.Equal(before.Top - 4, moved.Top, 6);
        Assert.True(k.LabelManual);

        // Cihaz taşınınca etiket aynı göreli yerde kalır
        s.Select(k);
        s.MoveSelection(10, 0);
        Assert.Equal(moved.Left + 10, s.Annotations.DeviceLabel(k)!.Bounds.Left, 6);

        s.Undo(); // taşıma
        s.Undo(); // etiket
        Assert.Equal(before.Left, s.Annotations.DeviceLabel(k)!.Bounds.Left, 6);
        Assert.False(k.LabelManual);
    }

    [Fact]
    public void Multi_selection_is_grabbed_from_any_label_or_body()
    {
        var s = NewSession();
        var k1 = Place(s, SymbolIds.Coil, 100, 100);
        var k2 = Place(s, SymbolIds.Coil, 200, 100);
        var labelPoint = s.Annotations.DeviceLabel(k1)!.Bounds.Center;
        var pinPoint = s.Annotations.PinLabels(k2).First().Bounds.Center;

        s.SelectMany([k1, k2]);
        Assert.Same(k1, s.SelectionGrabAt(labelPoint, 0.2));
        Assert.Same(k2, s.SelectionGrabAt(pinPoint, 0.2));
        Assert.Same(k2, s.SelectionGrabAt(k2.Anchor, 0.2));
        Assert.Null(s.SelectionGrabAt(new Point2D(10, 10), 0.2));
    }

    [Fact]
    public void Shift_r_cycles_clockwise_and_resets_offset()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        k.LabelOffset = new Point2D(2, 2);
        s.Select(k);

        var seen = new List<LabelPlacement>();
        for (var i = 0; i < 4; i++)
        {
            s.CycleLabelPlacement();
            seen.Add(k.LabelPlacement);
        }
        Assert.Equal(Point2D.Zero, k.LabelOffset);
        Assert.Equal(4, seen.Distinct().Count());
        Assert.All(seen, p => Assert.NotEqual(LabelPlacement.Hidden, p));
    }

    [Fact]
    public void Arranger_moves_label_away_from_neighbour_symbol()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        // Sağ tarafa, etiketin düşeceği yere başka bir sembol (kablo oluşmasın diye kaydırılmış)
        var symbol = ObjectBounds.SymbolBounds(k, Catalog);
        var blocker = Place(s, SymbolIds.Lamp, symbol.Right + 9, 102.5);
        blocker.LabelManual = true;
        s.ArrangeLabels(allPages: false);

        var label = s.Annotations.DeviceLabel(k)!;
        Assert.NotEqual(LabelPlacement.Right, label.Placement);
        Assert.False(label.Bounds.IntersectsWith(ObjectBounds.SymbolBounds(blocker, Catalog)));
        Assert.False(k.LabelManual); // otomatik karar, elle sayılmaz

        s.Undo();
        Assert.Equal(LabelPlacement.Right, s.Annotations.EffectivePlacement(k));
    }

    [Fact]
    public void Arranger_leaves_manual_labels_and_free_labels_alone()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        Place(s, SymbolIds.Lamp, ObjectBounds.SymbolBounds(k, Catalog).Right + 9, 102.5);
        s.SetLabelPlacement(k, LabelPlacement.Right);

        s.ArrangeLabels(allPages: true);

        Assert.Equal(LabelPlacement.Right, k.LabelPlacement);
        Assert.True(k.LabelManual);

        // Tek başına cihaz: zaten boş yer, hiçbir şey değişmez
        var lone = NewSession();
        Place(lone, SymbolIds.Coil, 100, 100);
        Assert.Equal(0, lone.ArrangeLabels(allPages: false));
    }

    [Fact]
    public void New_placement_gets_free_label_position()
    {
        var s = NewSession();
        var first = Place(s, SymbolIds.Coil, 100, 100);
        var right = ObjectBounds.SymbolBounds(first, Catalog).Right;
        var lamp = Place(s, SymbolIds.Lamp, right + 9, 102.5);

        // Lambanın etiketi kendi sağında; bobinin etiketi lambayla çakışıyorsa bir sonraki yerleşimde düzenlenmez
        // (yalnız yeni yerleşen düzenlenir) ama lambanın etiketi hiçbir sembolle çakışmaz.
        var label = s.Annotations.DeviceLabel(lamp)!;
        Assert.False(label.Bounds.IntersectsWith(ObjectBounds.SymbolBounds(first, Catalog)));
        Assert.False(label.Bounds.IntersectsWith(ObjectBounds.SymbolBounds(lamp, Catalog)));
    }

    [Fact]
    public void Pin_labels_can_be_hidden_and_flipped()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        var layout = s.Annotations;
        var normal = layout.PinLabels(k, false).ToList();
        var flipped = layout.PinLabels(k, true).ToList();
        Assert.Equal(2, normal.Count);
        Assert.All(normal.Zip(flipped), p => Assert.NotEqual(p.First.Position, p.Second.Position));

        k.PinLabelsVisible = false;
        Assert.Empty(layout.PinLabels(k));
        var sink = new TextSink();
        new SceneComposer(Catalog) { Document = s.Document }.ComposeObject(k, sink, SceneComposerOptions.Print);
        Assert.DoesNotContain(sink.Texts, t => t.Text is "A1" or "A2");
    }

    [Fact]
    public void Wire_number_follows_drag_along_the_wire_and_side()
    {
        var a = new PinRef(Guid.NewGuid(), "1");
        var b = new PinRef(Guid.NewGuid(), "2");
        var wire = new AutoWire.WireConnection(a, b, new Point2D(0, 50), new Point2D(100, 50));
        var data = new WireData { A = a, B = b, Number = "12" };
        var layout = new AnnotationLayout(Catalog, null);

        var mid = layout.WireNumber(wire, data);
        Assert.Equal(50, mid.Position.X, 6);
        Assert.True(mid.Position.Y < 50); // yatayda üstte

        var (at, flipped) = AnnotationLayout.WireNumberFromPoint(wire, data, new Point2D(25, 53));
        Assert.Equal(0.25, at, 3);
        Assert.True(flipped);
        var moved = layout.WireNumber(wire, data, at, flipped);
        Assert.Equal(25, moved.Position.X, 6);
        Assert.True(moved.Position.Y > 50);

        // Kablo ters yönde hesaplansa da numara A ucuna göre aynı yerde
        var reversed = new AutoWire.WireConnection(b, a, new Point2D(100, 50), new Point2D(0, 50));
        Assert.Equal(25, layout.WireNumber(reversed, data, at, flipped).Position.X, 6);
    }

    [Fact]
    public void Wire_number_drag_in_session_is_one_undo_step()
    {
        var s = NewSession();
        Place(s, SymbolIds.Coil, 50, 50);
        Place(s, SymbolIds.Coil, 50, 120);
        var wire = Assert.Single(s.Wires);
        s.SetWireData(wire, new WireData { Number = "7" });
        var (w, live) = s.HitTestWireNumber(s.Annotations.WireNumber(wire, s.ActivePage.FindWireData(wire.From, wire.To)!).Position, 0.5)!.Value;

        s.PreviewWireNumber(live, 0.2, true);
        s.CommitWireNumber(w, live, 0.5, false, false);

        var data = s.ActivePage.FindWireData(wire.From, wire.To)!;
        Assert.Equal(0.2, data.NumberAt);
        Assert.True(data.NumberFlipped);
        Assert.True(data.NumberPlacementManual);
        s.Undo();
        Assert.Equal(0.5, s.ActivePage.FindWireData(wire.From, wire.To)!.NumberAt);
    }

    [Fact]
    public void Text_settings_drive_rendered_heights()
    {
        var s = NewSession();
        var k = Place(s, SymbolIds.Coil, 100, 100);
        k.Description = "Fan";
        s.Document.Settings.Text.ReferenceHeight = 5;
        s.Document.Settings.Text.DescriptionHeight = 4;
        s.Document.Settings.Text.PinHeight = 1.5;

        var sink = new TextSink();
        new SceneComposer(Catalog) { Document = s.Document }.ComposeObject(k, sink, SceneComposerOptions.Print);

        Assert.Equal(5, sink.Texts.Single(t => t.Text == k.Reference).Height);
        Assert.Equal(4, sink.Texts.Single(t => t.Text == "Fan").Height);
        Assert.All(sink.Texts.Where(t => t.Text is "A1" or "A2"), t => Assert.Equal(1.5, t.Height));
    }

    [Fact]
    public void Validator_repairs_text_settings()
    {
        var doc = ProjectDocument.CreateNew("Test");
        doc.Settings.Text = null!;
        ProjectValidator.Repair(doc);
        Assert.Equal(TextSettings.DefaultFontFamily, doc.Settings.Text.FontFamily);

        doc.Settings.Text.ReferenceHeight = 500;
        doc.Settings.Text.PinHeight = double.NaN;
        doc.Settings.Text.FontFamily = "  ";
        ProjectValidator.Repair(doc);
        Assert.Equal(TextSettings.MaxHeight, doc.Settings.Text.ReferenceHeight);
        Assert.True(double.IsFinite(doc.Settings.Text.PinHeight));
        Assert.Equal(TextSettings.DefaultFontFamily, doc.Settings.Text.FontFamily);
    }

    [Fact]
    public void Clipped_length_counts_only_part_inside_rectangle()
    {
        var r = new Rect2D(0, 0, 10, 10);
        Assert.Equal(10, LabelArranger.ClippedLength(r, new Point2D(-5, 5), new Point2D(20, 5)), 6);
        Assert.Equal(0, LabelArranger.ClippedLength(r, new Point2D(-5, 15), new Point2D(20, 15)), 6);
        Assert.Equal(5, LabelArranger.ClippedLength(r, new Point2D(5, 5), new Point2D(5, 20)), 6);
    }

    private sealed class TextSink : ISceneSink
    {
        public List<(string Text, double Height)> Texts { get; } = [];
        public void DrawText(string text, Point2D position, double height, uint color, TextAlign align = TextAlign.Left, bool bold = false) => Texts.Add((text, height));
        public void DrawLine(Point2D a, Point2D b, StrokeStyle stroke) { }
        public void DrawRectangle(Rect2D rect, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawEllipse(Point2D center, double radiusX, double radiusY, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawArc(Point2D center, double radius, double startAngle, double sweepAngle, StrokeStyle stroke) { }
        public void DrawPolygon(IReadOnlyList<Point2D> points, bool closed, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawImage(string path, Rect2D rect) { }
        public bool DrawImageData(string id, byte[] data, Rect2D rect) => true;
    }
}
