using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

/// <summary>EPLAN görünümü ve tasarım pini yazıları.</summary>
public class EplanDisplayTests
{
    private static readonly BuiltInSymbolLibrary Catalog = BuiltInSymbolLibrary.Instance;

    [Fact]
    public void New_projects_start_with_eplan_display_old_settings_default_off()
    {
        Assert.True(ProjectDocument.CreateNew().Settings.Display.IsEplan);
        Assert.False(new DisplaySettings().IsEplan);
    }

    [Fact]
    public void Wire_number_tick_is_drawn_on_the_wire()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Catalog);
        s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(50, 50));
        s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(50, 120));
        var wire = Assert.Single(s.Wires);
        s.SetWireData(wire, new WireData { Number = "5" });
        var composer = new SceneComposer(Catalog) { Document = s.Document, Network = s.Network };

        var on = new RecordingSink();
        composer.ComposeWires(s.ActivePage, s.Wires, on);
        s.Document.Settings.Display.WireNumberTick = false;
        var off = new RecordingSink();
        composer.ComposeWires(s.ActivePage, s.Wires, off);

        Assert.Equal(off.Lines + 1, on.Lines);
        Assert.Contains("5", on.Texts);
    }

    [Fact]
    public void Graphic_contact_mirror_lists_contacts_under_the_coil_label()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Catalog);
        var coil = s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(100, 60));
        var contact = s.PlaceSymbol(Catalog.Find(SymbolIds.NormallyOpen)!, new Point2D(200, 60));
        s.RenameReference(contact, coil.Reference);

        var layout = s.Annotations;
        var row = Assert.Single(layout.ContactMirrorRows(coil));
        Assert.Equal(("13", "14", false), (row.PinA, row.PinB, row.Nc));
        // Ayna bobinin altında: etiketin hemen altında, iletkenin sağında
        var label = layout.DeviceLabel(coil)!;
        var origin = layout.ContactMirrorOrigin(coil, layout.ContactMirrorRows(coil))!.Value;
        Assert.Equal(LabelPlacement.Left, label.Placement); // EPLAN etiketi solda
        Assert.True(origin.X + 3 < coil.X, "ayna etiketin altında, bobinden inen iletkenin solunda");
        Assert.InRange(origin.Y - label.Bounds.Bottom, 0.5, 3);
        // Ayna resimliyken etiketin altında metin satırı yazılmaz
        Assert.Single(layout.DeviceLabel(coil)!.Lines);

        s.Document.Settings.Display.GraphicContactMirror = false;
        Assert.Empty(s.Annotations.ContactMirrorRows(coil));
        Assert.Equal(2, s.Annotations.DeviceLabel(coil)!.Lines.Count);
    }

    [Fact]
    public void Pin_text_moved_or_resized_becomes_default_for_next_pins_and_goes_into_the_device()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Catalog);
        var x0 = new DevicePinObject { X = 100, Y = 100, Name = "X0", Description = "ANA PANO ACİL STOP", Function = PinFunction.Input };
        s.AddObject(x0);
        var before = x0.TextStyle;
        var hit = s.HitTestPinText(s.Annotations.DesignPinDescription(x0)!.Value.Position, 0.5);
        Assert.Equal((x0, true), hit);

        s.PreviewPinText(x0, description: true, new Point2D(100, 112));
        s.SetPinTextStyle(x0, before, x0.TextStyle with { NameHeight = 3 });
        Assert.Equal(new Point2D(100, 112), s.Annotations.DesignPinDescription(x0)!.Value.Position);

        // Sonraki pin aynı yerleşimle başlar
        var x1 = new DevicePinObject { X = 110, Y = 100, Name = "X1", Description = "START", Function = PinFunction.Input };
        s.ApplyPinTextDefaults(x1);
        Assert.Equal(3, x1.NameHeight);
        Assert.Equal(new Point2D(110, 112), s.Annotations.DesignPinDescription(x1)!.Value.Position);
        s.Undo();
        Assert.Null(x0.NameHeight);

        // Cihaza dönüşünce ad yeri/boyu ve açıklama metni korunur
        x0.TextStyle = x1.TextStyle;
        var result = DeviceBuilder.Build([new RectangleObject { X = 90, Y = 105, Width = 40, Height = 20 }, x0, x1],
            new DeviceBuildOptions { Name = "DVP12SE" }, _ => false);
        var cp = result.Symbol.ConnectionPoints.Single(c => c.Id == "X0");
        Assert.Equal(3, cp.LabelHeight);
        Assert.Contains(result.Symbol.Primitives, p => p is TextPrimitive { Text: "ANA PANO ACİL STOP" });
        var device = result.Symbol.CreateDevice(200, 200, "-A1");
        var name = new AnnotationLayout(Catalog, null).PinLabels(device).Single(t => t.Text == "X0");
        Assert.Equal(3, name.Height);
    }

    [Fact]
    public void Pin_texts_rotate_and_rotation_carries_to_next_pin_and_device()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Catalog);
        var x0 = new DevicePinObject { X = 100, Y = 100, Name = "X0.1", Description = "START", Function = PinFunction.Input };
        s.AddObject(x0);
        var flat = s.Annotations.DesignPinName(x0).Bounds;

        Assert.True(s.RotatePinTextAt(s.Annotations.DesignPinName(x0).Position, 0.3));
        Assert.Equal(90, x0.NameRotation);
        var vertical = s.Annotations.DesignPinName(x0).Bounds;
        // Dikey yazı: genişlik ve yükseklik yer değiştirir
        Assert.Equal(flat.Width, vertical.Height, 6);
        Assert.Equal(flat.Height, vertical.Width, 6);
        Assert.True(s.RotatePinTextAt(s.Annotations.DesignPinDescription(x0)!.Value.Bounds.Center, 0.3));
        Assert.Equal(90, x0.DescriptionRotation);

        var x1 = new DevicePinObject { X = 110, Y = 100, Name = "X0.2", Function = PinFunction.Input };
        s.ApplyPinTextDefaults(x1);
        Assert.Equal((90.0, 90.0), (x1.NameRotation, x1.DescriptionRotation));

        var result = DeviceBuilder.Build([new RectangleObject { X = 90, Y = 105, Width = 40, Height = 20 }, x0],
            new DeviceBuildOptions { Name = "DVP" }, _ => false);
        Assert.Equal(90, result.Symbol.ConnectionPoints.Single().LabelRotation);
        Assert.Contains(result.Symbol.Primitives, p => p is TextPrimitive { Text: "START", Rotation: 90 });

        var sink = new RotationSink();
        new SceneComposer(Catalog) { Document = s.Document }.ComposeObject(x0, sink, SceneComposerOptions.Editor);
        Assert.Contains(("X0.1", 90.0), sink.Texts);
        Assert.Equal(270, TextRotation.Next(180));
        Assert.Equal(0, TextRotation.Next(270));
    }

    private sealed class RotationSink : ISceneSink
    {
        public List<(string Text, double Rotation)> Texts { get; } = [];
        public void DrawText(string text, Point2D position, double height, uint color, TextAlign align = TextAlign.Left, bool bold = false) => Texts.Add((text, 0));
        public void DrawText(string text, Point2D position, double height, uint color, TextAlign align, bool bold, double rotation) => Texts.Add((text, rotation));
        public void DrawLine(Point2D a, Point2D b, StrokeStyle stroke) { }
        public void DrawRectangle(Rect2D rect, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawEllipse(Point2D center, double radiusX, double radiusY, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawArc(Point2D center, double radius, double startAngle, double sweepAngle, StrokeStyle stroke) { }
        public void DrawPolygon(IReadOnlyList<Point2D> points, bool closed, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawImage(string path, Rect2D rect) { }
        public bool DrawImageData(string id, byte[] data, Rect2D rect) => true;
    }

    [Fact(Timeout = 10000)]
    public async Task Every_builtin_symbol_composes_without_project_context()
    {
        await Task.Run(() =>
        {
            var composer = new SceneComposer(Catalog);
            foreach (var def in Catalog.All)
            {
                composer.ComposeObject(def.CreateDevice(100, 100, "-X1"), new RecordingSink(), SceneComposerOptions.Editor);
            }
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void New_project_prints_eplan_frame_title_block_and_cover()
    {
        var doc = ProjectDocument.CreateNew("Düz hat", format: PageFormat.A3);
        Assert.Equal(FrameStyle.Eplan, doc.Settings.Frame);
        Assert.True(doc.Settings.Display.IsEplan);
        Assert.Equal(2.5, doc.Settings.Text.ReferenceHeight);
        doc.Project.ProjectNumber = "AP_2026_09-23";
        doc.Project.Plant = "HAT1";
        doc.Project.Revisions.Add(new RevisionEntry { Change = "Klemens eklendi", Date = "25.09.2026", Name = "MYG" });
        doc.Pages.Add(Page.Create("SSR", PageType.Schematic));
        var page = doc.Pages[1];

        var sink = new RecordingSink();
        PageFrameComposer.Compose(doc, page, sink);
        foreach (var t in new[] { "Değişiklik", "Düzenleyen", "Kontrol eden", "Orijin", "Değiştirildi", "Şununla değiştirildi",
            "=", "+", "HAT1", "AP_2026_09-23", "Güç Devresi", "Düz hat", "Klemens eklendi", "2", "2 / 3", "1", "3", "0", "9" })
        {
            Assert.Contains(t, sink.Texts);
        }

        // Kolon: kenardan 5 mm, tam genişlik, 10 kolon
        var frame = PageLayout.Frame(page, FrameStyle.Eplan);
        Assert.Equal(5, frame.Left);
        Assert.Equal(0, PageLayout.ColumnAt(page, frame.Left + 1, FrameStyle.Eplan));
        Assert.Equal(9, PageLayout.ColumnAt(page, frame.Right - 1, FrameStyle.Eplan));
        Assert.Equal(14, PageLayout.TitleBlock(page, FrameStyle.Eplan).Height);

        // Kapak: EPLAN düzeni
        var cover = doc.Pages[0].Objects;
        Assert.Contains(cover, o => o is TextObject { Text: "Proje sorumlusu" });
        Assert.Contains(cover, o => o is FieldObject { Field: TitleBlockFields.DocumentNumber });

        // Eski proje (biçim seçilmemiş) klasik kalır
        Assert.Equal(FrameStyle.Classic, new ProjectSettings().Frame);
    }

    [Fact]
    public void Eplan_labels_go_left_without_bold_with_maker_and_order_number_lines()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), Catalog);
        var f = s.PlaceSymbol(Catalog.Find("iec.mcb.1p")!, new Point2D(100, 100));
        f.Description = "1PC16";
        var rec = Core.Devices.DeviceRegistry.Find(s.Document, f.Reference)!;
        rec.Manufacturer = "SIEMENS";
        rec.OrderNumber = "5SL6116-7YA";
        var label = s.Annotations.DeviceLabel(f)!;
        Assert.Equal(LabelPlacement.Left, label.Placement);
        Assert.Equal([f.Reference, "1PC16", "SIEMENS", "5SL6116-7YA"], label.Lines.Select(l => l.Text));
        Assert.False(label.Lines[0].Bold);
        Assert.All(label.Lines, l => Assert.Equal(TextAlign.Right, l.Align));
    }

    private sealed class RecordingSink : ISceneSink
    {
        public int Lines { get; private set; }
        public List<string> Texts { get; } = [];
        public void DrawLine(Point2D a, Point2D b, StrokeStyle stroke) => Lines++;
        public void DrawText(string text, Point2D position, double height, uint color, TextAlign align = TextAlign.Left, bool bold = false) => Texts.Add(text);
        public void DrawRectangle(Rect2D rect, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawEllipse(Point2D center, double radiusX, double radiusY, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawArc(Point2D center, double radius, double startAngle, double sweepAngle, StrokeStyle stroke) { }
        public void DrawPolygon(IReadOnlyList<Point2D> points, bool closed, StrokeStyle? stroke, uint? fill = null) { }
        public void DrawImage(string path, Rect2D rect) { }
        public bool DrawImageData(string id, byte[] data, Rect2D rect) => true;
    }
}
