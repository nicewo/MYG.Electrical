using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;
using Serilog;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Format 10: etiket konumu, pin numarası görünürlüğü, kablo numarası yeri ve proje yazı ayarları.</summary>
public class LabelSettingsSerializationTests
{
    [Fact]
    public void Label_placement_wire_number_position_and_text_settings_round_trip()
    {
        var doc = ProjectSerializerTests.SampleProject();
        var k1 = doc.Pages[1].Objects.OfType<DeviceObject>().First();
        k1.LabelPlacement = LabelPlacement.Bottom;
        k1.LabelOffsetX = 1.5;
        k1.LabelOffsetY = -2;
        k1.LabelManual = true;
        k1.PinLabelsVisible = false;
        k1.PinLabelsFlipped = true;
        doc.Pages[1].WireData.Add(new WireData
        {
            A = new PinRef(k1.Id, "2"), B = new PinRef(Guid.NewGuid(), "1"), Number = "5",
            NumberAt = 0.25, NumberFlipped = true, NumberPlacementManual = true,
        });
        doc.Settings.Text = new TextSettings
        {
            FontFamily = "Calibri", ReferenceHeight = 3.5, DescriptionHeight = 2.2, CrossReferenceHeight = 2.0,
            PinHeight = 1.8, WireNumberHeight = 2.5, PotentialNameHeight = 3.2, LinkHeight = 2.4,
        };

        var loaded = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(doc));

        var d = loaded.Pages[1].Objects.OfType<DeviceObject>().First();
        Assert.Equal(LabelPlacement.Bottom, d.LabelPlacement);
        Assert.Equal(1.5, d.LabelOffsetX);
        Assert.Equal(-2, d.LabelOffsetY);
        Assert.True(d.LabelManual);
        Assert.False(d.PinLabelsVisible);
        Assert.True(d.PinLabelsFlipped);
        var w = Assert.Single(loaded.Pages[1].WireData);
        Assert.Equal(0.25, w.NumberAt);
        Assert.True(w.NumberFlipped);
        Assert.True(w.NumberPlacementManual);
        var t = loaded.Settings.Text;
        Assert.Equal("Calibri", t.FontFamily);
        Assert.Equal(3.5, t.ReferenceHeight);
        Assert.Equal(1.8, t.PinHeight);
        Assert.Equal(2.4, t.LinkHeight);
    }

    [Fact]
    public void Older_files_get_default_label_and_text_settings()
    {
        var json = ProjectSerializer.Serialize(ProjectSerializerTests.SampleProject());
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        node["formatVersion"] = 9;
        node["projectSettings"]!.AsObject().Remove("text");

        var loaded = ProjectSerializer.Deserialize(node.ToJsonString());

        Assert.Equal(TextSettings.DefaultFontFamily, loaded.Settings.Text.FontFamily);
        Assert.Equal(3.0, loaded.Settings.Text.ReferenceHeight);
        var d = loaded.Pages[1].Objects.OfType<DeviceObject>().First();
        Assert.Equal(LabelPlacement.Auto, d.LabelPlacement);
        Assert.True(d.PinLabelsVisible);
    }

    [Fact]
    public void Pdf_uses_selected_font_with_fallback()
    {
        // Linux'ta Calibri yok: yedek fonta düşer, dışa aktarma yine başarılı olur
        Assert.Contains(PdfFontResolver.Candidates("Calibri", bold: true), p => p.EndsWith("calibrib.ttf", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("MYG Sans|Tahoma", PdfFontResolver.FamilyFor("Tahoma"));
        var doc = ProjectSerializerTests.SampleProject();
        doc.Settings.Text.FontFamily = "Calibri";
        using var ms = new MemoryStream();
        new PdfExporter(BuiltInSymbolLibrary.Instance, new LoggerConfiguration().CreateLogger()).Export(doc, ms);
        Assert.True(ms.Length > 1000);
    }
}

/// <summary>Format 11: klemens numarası ve köprüler.</summary>
public class TerminalSerializationTests
{
    [Fact]
    public void Terminal_number_and_bridges_round_trip()
    {
        var doc = ProjectSerializerTests.SampleProject();
        var page = doc.Pages[1];
        var lib = BuiltInSymbolLibrary.Instance;
        var a = lib.Find(SymbolIds.Terminal)!.CreateDevice(300, 200, "-X1");
        var b = lib.Find(SymbolIds.Terminal)!.CreateDevice(310, 200, "-X1");
        a.TerminalNumber = "1";
        b.TerminalNumber = "2";
        page.Objects.Add(a);
        page.Objects.Add(b);
        page.TerminalBridges.Add(new TerminalBridge { A = a.Id, B = b.Id });

        var json = ProjectSerializer.Serialize(doc);
        Assert.Contains("\"terminalBridges\"", json);
        var loaded = ProjectSerializer.Deserialize(json);

        var lp = loaded.Pages[1];
        Assert.Equal(["1", "2"], lp.Objects.OfType<DeviceObject>().Where(d => d.Reference == "-X1").Select(d => d.TerminalNumber));
        Assert.True(Assert.Single(lp.TerminalBridges).Connects(a.Id, b.Id));
    }
}

/// <summary>Format 13: kablo etiketi formatı.</summary>
public class WireLabelSerializationTests
{
    [Fact]
    public void Wire_label_format_and_user_templates_round_trip_and_old_files_default()
    {
        var doc = ProjectSerializerTests.SampleProject();
        doc.Settings.WireLabel = new Core.Network.WireLabelSettings
        {
            Parts = Core.Network.WireLabelFormatter.Parse("{WireNumber} | {FromDevice}:{FromTerminal}"),
            Preset = "",
            ShowOnSchematic = true,
            UserTemplates = [new() { Name = "Pano", Parts = Core.Network.WireLabelFormatter.Parse("{FromDevice} - {ToDevice}") }],
        };
        doc.Settings.WireLabel.Parts[^1].Empty = Core.Network.EmptyValuePolicy.Question;

        var loaded = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(doc));
        var w = loaded.Settings.WireLabel;
        Assert.Equal("{WireNumber} | {FromDevice}:{FromTerminal}", Core.Network.WireLabelFormatter.ToText(w.Parts));
        Assert.Equal(Core.Network.EmptyValuePolicy.Question, w.Parts[^1].Empty);
        Assert.True(w.ShowOnSchematic);
        Assert.Equal("Pano", Assert.Single(w.UserTemplates).Name);

        var node = System.Text.Json.Nodes.JsonNode.Parse(ProjectSerializer.Serialize(doc))!.AsObject();
        node["formatVersion"] = 12;
        node["projectSettings"]!.AsObject().Remove("wireLabel");
        var old = ProjectSerializer.Deserialize(node.ToJsonString());
        Assert.True(Core.Network.WireLabelFormatter.IsNumberOnly(old.Settings.WireLabel.Parts));
        Assert.False(old.Settings.WireLabel.ShowOnSchematic);
    }
}
