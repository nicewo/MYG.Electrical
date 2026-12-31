using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Reports;
using MYG.Electrical.Infrastructure.Serialization;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Çok damarlı kablo: motor tellerinin üzerinden çizilen kablo, damar renkleri, raporlar, DRC, kayıt.</summary>
public class CableTests
{
    /// <summary>Örnek projede -M1 motoruna inen tellerin üzerinden yatay kablo çizer.</summary>
    private static (DuzHatSirlama P, CableObject Cable) MotorCable()
    {
        var p = new DuzHatSirlama();
        var s = p.Session;
        var (page, motor) = p.Doc.Pages.SelectMany(pg => pg.Objects.OfType<DeviceObject>().Select(d => (pg, d))).First(x => x.d.Reference == "-M1");
        var wires = s.Network.Wires[page].Where(w => w.From.OwnerId == motor.Id || w.To.OwnerId == motor.Id).ToList();
        Assert.Equal(4, wires.Count); // U V W PE
        var top = wires.Max(w => Math.Min(w.Start.Y, w.End.Y));
        var bottom = wires.Min(w => Math.Max(w.Start.Y, w.End.Y));
        Assert.True(top < bottom);
        var y = (top + bottom) / 2;
        var left = wires.Min(w => w.Start.X) - 5;
        var right = wires.Max(w => w.Start.X) + 12;
        s.ActivePage = page;
        var cable = s.AddCable(new(left, y), new(right, y))!;
        return (p, cable);
    }

    [Fact]
    public void Cable_drawn_over_motor_wires_gets_cores_in_hd308_colors_with_pe_green_yellow()
    {
        var (p, cable) = MotorCable();
        Assert.Equal("-W1", cable.Reference);
        Assert.Equal(4, cable.Cores);
        Assert.True(cable.HasPe);
        Assert.Equal("4G1,5", cable.Specification);
        Assert.Equal("-W2", p.Session.NextCableReference());

        var page = p.Doc.Pages.First(pg => pg.Objects.Contains(cable));
        var cores = CableCores.Of(p.Doc, p.Session.Network, page, cable);
        Assert.Equal(["BN", "BK", "GY", "GNYE"], cores.Select(c => c.Name)); // U V W soldan sağa, PE sağda
        Assert.DoesNotContain(cores, c => c.IsSpare);
        Assert.Equal("PE", p.Session.Network.PotentialOf(cores[3].Wire!)?.Name);

        // 5G: bir yedek damar (BU)
        cable.Cores = 5;
        cores = CableCores.Of(p.Doc, p.Session.Network, page, cable);
        Assert.Equal("BU", Assert.Single(cores, c => c.IsSpare).Name);

        // Numaralı şema: 1 2 3 + GNYE, yedek 4
        cable.CoreScheme = CableCoreScheme.Numbers;
        Assert.Equal(["1", "2", "3", "GNYE", "4"], CableCores.Of(p.Doc, p.Session.Network, page, cable).Select(c => c.Name));
    }

    [Fact]
    public void Color_sequences_follow_hd308()
    {
        Assert.Equal(["GNYE", "BN", "BU"], CableCores.CoreNames(new CableObject { Cores = 3, HasPe = true }));
        Assert.Equal(["GNYE", "BN", "BK", "GY", "BU"], CableCores.CoreNames(new CableObject { Cores = 5, HasPe = true }));
        Assert.Equal(["BU", "BN"], CableCores.CoreNames(new CableObject { Cores = 2, HasPe = false }));
        Assert.Equal(["BU", "BN", "BK", "GY", "BK"], CableCores.CoreNames(new CableObject { Cores = 5, HasPe = false }));
        Assert.Equal(7, CableCores.CoreNames(new CableObject { Cores = 7, HasPe = true }).Count); // 6 numara + GNYE
        Assert.Equal("3x0,75 CY", new CableObject { Cores = 3, HasPe = false, CrossSection = "0,75 mm²", Shielded = true }.Specification);
    }

    [Fact]
    public void Reports_drc_and_saving()
    {
        var (p, cable) = MotorCable();
        cable.CableType = "ÖLFLEX CLASSIC 110";
        cable.CrossSection = "2,5";
        cable.Length = "12,5";
        cable.FromText = "Pano -X2";
        cable.ToText = "Motor -M1";
        var network = p.Session.Network;

        var plan = ProjectReports.CablePlan(p.Doc, network);
        Assert.Equal(4, plan.Rows.Count);
        Assert.All(plan.Rows, r => Assert.Equal(["-W1", "ÖLFLEX CLASSIC 110", "4G2,5", "12,5", "Pano -X2", "Motor -M1"], r.Take(6)));
        Assert.Contains(plan.Rows, r => r[6] == "GNYE" && r[9] == "PE");

        var bom = ProjectReports.BillOfMaterials(p.Doc);
        Assert.Contains(bom.Rows, r => r[1] == "12.5 m" && r[2] == "Kablo 4G2,5" && r[4] == "ÖLFLEX CLASSIC 110" && r[6] == "-W1");

        var wires = ProjectReports.CableList(p.Doc, network);
        Assert.Equal(4, wires.Rows.Count(r => r[6] == "-W1 4G2,5"));

        Assert.DoesNotContain(DrcEngine.Run(p.Doc, network, p.Catalog), f => f.Code.StartsWith("DRC-CBL", StringComparison.Ordinal));
        cable.Cores = 3; // 4 tel, 3 damar
        Assert.Contains(DrcEngine.Run(p.Doc, network, p.Catalog), f => f.Code == "DRC-CBL-01" && f.ObjectIds.Contains(cable.Id));
        cable.Cores = 4;
        cable.HasPe = false;
        Assert.Contains(DrcEngine.Run(p.Doc, network, p.Catalog), f => f.Code == "DRC-CBL-02");
        cable.HasPe = true;
        var copy = (CableObject)cable.CloneWithNewId();
        copy.Move(0, 500); // hiçbir teli kesmez, aynı etiket
        p.Doc.Pages[1].Objects.Add(copy);
        var drc = DrcEngine.Run(p.Doc, network, p.Catalog);
        Assert.Contains(drc, f => f.Code == "DRC-CBL-03");
        Assert.Contains(drc, f => f.Code == "DRC-CBL-04");
        p.Doc.Pages[1].Objects.Remove(copy);

        if (Environment.GetEnvironmentVariable("MYG_CABLE_OUT") is { Length: > 0 } outPath)
        {
            var index = p.Doc.Pages.FindIndex(pg => pg.Objects.Contains(cable));
            using var f = File.Create(outPath);
            new Infrastructure.Pdf.PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, f,
                new Infrastructure.Pdf.PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, PageIndices = [index] });
        }

        // Kayıt / açılış
        var json = ProjectSerializer.Serialize(p.Doc);
        Assert.Contains("\"kind\": \"cable\"", json);
        var loaded = ProjectSerializer.Deserialize(json);
        var back = loaded.Pages.SelectMany(pg => pg.Objects).OfType<CableObject>().Single();
        Assert.Equal(("-W1", "ÖLFLEX CLASSIC 110", 4, true, "2,5", "12,5", "Motor -M1"),
            (back.Reference, back.CableType, back.Cores, back.HasPe, back.CrossSection, back.Length, back.ToText));
    }

    [Fact]
    public void Hidden_wire_color_survives_save_and_load()
    {
        var (p, _) = MotorCable();
        p.Doc.Pages[0].WireData.Add(new Core.Devices.WireData { ColorHidden = true });
        var loaded = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(p.Doc));
        Assert.Contains(loaded.Pages[0].WireData, w => w.ColorHidden);
    }

    [Fact]
    public void Order_list_for_siparis_form_has_devices_and_cable_meters()
    {
        var (p, cable) = MotorCable();
        cable.CableType = "ÖLFLEX CLASSIC 110";
        cable.CrossSection = "2,5";
        cable.Length = "12,5";
        var items = ProjectReports.OrderItems(p.Doc);
        var kablo = Assert.Single(items, i => i.Category == "Kablo");
        Assert.Equal(("ÖLFLEX CLASSIC 110", "Kablo 4G2,5", 12.5, "Metre"), (kablo.Model, kablo.Description, kablo.Quantity, kablo.Unit));
        Assert.Equal(p.Doc.Devices.Count(r => Core.Devices.DeviceRegistry.Placements(p.Doc, r.Reference).Any()),
            items.Where(i => i.Category != "Kablo").Sum(i => i.References.Count));
        Assert.All(items, i => Assert.True(i.Quantity > 0));

        var json = Infrastructure.Reports.OrderListWriter.Serialize(p.Doc, items);
        if (Environment.GetEnvironmentVariable("MYG_ORDER_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllText(outPath, json);
        }
        using var parsed = System.Text.Json.JsonDocument.Parse(json);
        var root = parsed.RootElement;
        Assert.Equal("myg-siparis/1", root.GetProperty("format").GetString());
        var first = root.GetProperty("items")[0];
        foreach (var name in new[] { "category", "brand", "model", "orderNumber", "description", "quantity", "unit", "references" })
        {
            Assert.True(first.TryGetProperty(name, out _), name);
        }
        Assert.Contains("ÖLFLEX", json); // Türkçe karakter kaçırılmaz
    }
}
