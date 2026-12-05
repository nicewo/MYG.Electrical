using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

/// <summary>Çift tıkla yerinde yazı düzenleme: hangi yazı bulunur, değer nereye yazılır, geri alınır mı.</summary>
public class InlineTextTests
{
    private static readonly BuiltInSymbolLibrary Catalog = BuiltInSymbolLibrary.Instance;

    private static EditorSession NewSession() => new(ProjectDocument.CreateNew("Test"), Catalog);

    [Fact]
    public void Pin_description_and_name_are_edited_in_place()
    {
        var s = NewSession();
        var pin = new DevicePinObject { X = 100, Y = 100, Name = "X0", Description = "ANA PANO", Function = PinFunction.Input };
        s.AddObject(pin);

        var desc = s.FindInlineText(s.Annotations.DesignPinDescription(pin)!.Value.Position, 0.3)!;
        Assert.Equal(InlineTextKind.PinDescription, desc.Kind);
        Assert.Null(s.ApplyInlineText(desc, "ANA PANO\nACİL STOP"));
        Assert.Equal("ANA PANO\nACİL STOP", pin.Description);
        // Çok satırlı açıklamanın alanı iki satırlık
        Assert.True(s.Annotations.DesignPinDescription(pin)!.Value.Bounds.Height > 2 * s.Document.Settings.Text.DescriptionHeight);

        var name = s.FindInlineText(s.Annotations.DesignPinName(pin).Position, 0.3)!;
        Assert.Equal(InlineTextKind.PinName, name.Kind);
        s.ApplyInlineText(name, "X1");
        Assert.Equal("X1", pin.Name);
        Assert.NotNull(s.ApplyInlineText(name with { Text = "X1" }, " "));

        s.Undo();
        s.Undo();
        Assert.Equal(("X0", "ANA PANO"), (pin.Name, pin.Description));
    }

    [Fact]
    public void Empty_pin_description_opens_at_default_place()
    {
        var s = NewSession();
        var pin = new DevicePinObject { X = 100, Y = 100, Name = "X0", Function = PinFunction.Input };
        s.AddObject(pin);
        var target = s.FindInlineText(pin.InnerEnd, 0.3)!;
        Assert.Equal(InlineTextKind.PinDescription, target.Kind);
        s.ApplyInlineText(target, "START");
        Assert.Equal("START", pin.Description);
    }

    [Fact]
    public void Device_tag_renames_one_part_or_the_whole_device()
    {
        var s = NewSession();
        var coil = s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(100, 60));
        var contact = s.PlaceSymbol(Catalog.Find(SymbolIds.NormallyOpen)!, new Point2D(200, 60));
        s.RenameReference(contact, coil.Reference);
        var old = coil.Reference;
        Assert.True(s.ReferenceIsShared(coil));

        var tag = s.FindInlineText(s.Annotations.DeviceLabel(coil)!.Lines[0].Position, 0.3)!;
        Assert.Equal(InlineTextKind.DeviceReference, tag.Kind);
        Assert.Null(s.ApplyInlineText(tag, "-K10", allParts: true));
        Assert.Equal(("-K10", "-K10"), (coil.Reference, contact.Reference));
        Assert.NotNull(DeviceRegistry.Find(s.Document, "-K10"));
        s.Undo();
        Assert.Equal((old, old), (coil.Reference, contact.Reference));

        // Kullanılan etikete bütün cihaz geçemez
        var other = s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(300, 60));
        Assert.NotNull(s.ApplyInlineText(tag, other.Reference, allParts: true));
    }

    [Fact]
    public void Wire_number_typed_in_place_is_locked_and_text_object_and_field_are_written()
    {
        var s = NewSession();
        s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(50, 50));
        s.PlaceSymbol(Catalog.Find(SymbolIds.Coil)!, new Point2D(50, 120));
        var wire = Assert.Single(s.Wires);
        s.SetWireData(wire, new WireData { Number = "1" });
        var at = s.Annotations.WireNumber(wire, s.ActivePage.FindWireData(wire.From, wire.To)!).Position;
        var target = s.FindInlineText(at, 0.3)!;
        Assert.Equal(InlineTextKind.WireNumber, target.Kind);
        s.ApplyInlineText(target, "L+12");
        var data = s.ActivePage.FindWireData(wire.From, wire.To)!;
        Assert.Equal("L+12", data.Number);
        Assert.True(data.NumberLocked);

        var text = new TextObject { X = 200, Y = 150, Text = "Not" };
        s.AddObject(text);
        s.ApplyInlineText(s.FindInlineText(text.Anchor, 0.3)!, "Pano\nnotu");
        Assert.Equal("Pano\nnotu", text.Text);

        var field = new FieldObject { X = 200, Y = 180, Field = TitleBlockFields.Customer, Height = 3 };
        s.AddObject(field);
        var f = s.FindInlineText(field.Anchor + new Point2D(1, 0), 0.5)!;
        Assert.Equal(InlineTextKind.Field, f.Kind);
        s.ApplyInlineText(f, "ACME Seramik");
        Assert.Equal("ACME Seramik", s.Document.Project.Customer);
        s.Undo();
        Assert.NotEqual("ACME Seramik", s.Document.Project.Customer);
    }

    [Fact]
    public void Multiline_text_bounds_cover_all_lines()
    {
        var one = AnnotationLayout.TextBounds("ACİL STOP", Point2D.Zero, 2.5, TextAlign.Center, false);
        var two = AnnotationLayout.TextBounds("ANA PANO\nACİL STOP", Point2D.Zero, 2.5, TextAlign.Center, false);
        Assert.Equal(one.Width, two.Width, 6);
        Assert.Equal(2.5 + 2.5 * TextLines.Spacing, two.Height, 6);
    }

    [Fact]
    public void Design_box_reference_and_description_are_edited_in_place_and_go_to_the_built_device()
    {
        var s = NewSession();
        var box = new RectangleObject { X = 100, Y = 100, Width = 80, Height = 30, Dashed = true };
        s.AddObject(box);
        var lines = s.Annotations.DesignBoxLabel(box);
        Assert.Equal(AnnotationLayout.DesignBoxPlaceholder, lines[0].Text);

        var target = s.FindInlineText(lines[0].Position, 0.5)!;
        Assert.Equal(InlineTextKind.BoxReference, target.Kind);
        Assert.Null(s.ApplyInlineText(target, "A5"));
        Assert.Equal("-A5", box.DeviceReference);

        var desc = s.FindInlineText(s.Annotations.DesignBoxLabel(box)[1].Position, 0.5)!;
        Assert.Equal(InlineTextKind.BoxDescription, desc.Kind);
        Assert.Null(s.ApplyInlineText(desc, "Fırın PLC"));
        Assert.Equal("Fırın PLC", box.DeviceDescription);
        s.Undo();
        Assert.Equal(string.Empty, box.DeviceDescription);
        s.Redo();

        // Seçimden cihaz oluştur: cihaz tanımı ve açıklamayı kutudan alır
        var pin = new DevicePinObject { X = 110, Y = 95, Name = "L+", Function = PinFunction.SupplyPositive };
        s.AddObject(pin);
        var catalog = new SymbolCatalog(Catalog.All);
        var drawn = new List<DrawingObject> { box, pin };
        var r = DeviceBuilder.Build(drawn, new DeviceBuildOptions { Name = "Test PLC", Manufacturer = "Delta", Model = "AS228T" }, _ => false);
        catalog.AddOrReplace(r.Symbol);
        var s2 = new EditorSession(s.Document, catalog);
        var device = s2.ReplaceWithDevice(drawn, r.Template, r.Origin)!;
        Assert.Equal("-A5", device.Reference);
        Assert.Equal("Fırın PLC", device.Description);
        Assert.Equal(["-A5", "Fırın PLC", "Delta", "AS228T"], s2.Annotations.DeviceLabel(device)!.Lines.Select(l => l.Text));

        // EPLAN etiketi: üretici ve model satırları ayrı ayrı yerinde düzenlenir (cihaz kaydına yazılır)
        var labelLines = s2.Annotations.DeviceLabel(device)!.Lines;
        var maker = s2.FindInlineText(labelLines[2].Position, 0.3)!;
        Assert.Equal(InlineTextKind.DeviceManufacturer, maker.Kind);
        Assert.Null(s2.ApplyInlineText(maker, "Siemens"));
        var model = s2.FindInlineText(s2.Annotations.DeviceLabel(device)!.Lines[3].Position, 0.3)!;
        Assert.Equal(InlineTextKind.DeviceModel, model.Kind);
        Assert.Null(s2.ApplyInlineText(model, "S7-1214C"));
        var rec = DeviceRegistry.Find(s2.Document, "-A5")!;
        Assert.Equal(("Siemens", "S7-1214C"), (rec.Manufacturer, rec.Model));
        s2.Undo();
        s2.Undo();
        Assert.Equal(("Delta", "AS228T"), (rec.Manufacturer, rec.Model));

        // Klasik etikette tek "marka model" satırı
        s2.Document.Settings.Display.EplanLabels = false;
        var part = s2.Annotations.DeviceLabel(device)!.Lines.Single(l => l.Text == "Delta AS228T");
        Assert.Equal(InlineTextKind.DevicePart, s2.FindInlineText(part.Position, 0.3)!.Kind);
    }

    [Theory]
    [InlineData("Delta", "Delta AS300", "Delta", "AS300")]
    [InlineData("Delta", "Siemens S7 1200", "Siemens", "S7 1200")]
    [InlineData("Delta", "AS300", "Delta", "AS300")]
    [InlineData("", "Omron CP1E", "Omron", "CP1E")]
    public void Part_line_is_split_into_manufacturer_and_model(string current, string text, string maker, string model) =>
        Assert.Equal((maker, model), EditorSession.SplitPart(current, text));
}
