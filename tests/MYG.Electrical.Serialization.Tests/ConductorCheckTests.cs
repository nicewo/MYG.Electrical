using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Model;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Kesit denetimi: EN 60204-1 B2 tablosu, sigorta / motor koruma / motor akımı / klemens kesiti.</summary>
public class ConductorCheckTests
{
    [Fact]
    public void Parsing_and_table()
    {
        Assert.Equal(1.5, ConductorChecks.ParseSection("1,5 mm²"));
        Assert.Equal(2.5, ConductorChecks.ParseSection("2.5mm2"));
        Assert.Null(ConductorChecks.ParseSection("KAHVE"));
        Assert.Equal(14, ConductorChecks.ParseCurrent("9-14A", out var low));
        Assert.Equal(9, low);
        Assert.Equal(6.3, ConductorChecks.ParseCurrent("4-6,3 A", out _));
        Assert.Equal(13.1, ConductorChecks.Capacity(1.5));
        Assert.Equal(70, ConductorChecks.Capacity(25));
        Assert.Null(ConductorChecks.Capacity(35)); // tablo dışı: denetlenmez
    }

    [Fact]
    public void Motor_current_above_wire_capacity_is_flagged_and_existing_sample_has_no_false_alarms()
    {
        var p = new DuzHatSirlama();
        var baseline = DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog).Where(f => f.Code.StartsWith("DRC-CS", StringComparison.Ordinal)).ToList();

        var record = p.Doc.Devices.First(r => r.Reference == "-M1");
        record.Category = "Motor ve Sürücü/Motorlar";
        record.Properties["Akım"] = "15,5A";
        var (page, motor) = DeviceRegistry.Placements(p.Doc, "-M1").First();
        var wires = p.Session.Network.Wires[page].Where(w => w.From.OwnerId == motor.Id || w.To.OwnerId == motor.Id).ToList();
        foreach (var w in wires)
        {
            var data = page.FindWireData(w.From, w.To) ?? new WireData { A = w.From, B = w.To };
            data.CrossSection = "1,5 mm²";
            if (!page.WireData.Contains(data))
            {
                page.WireData.Add(data);
            }
        }
        var hit = Assert.Single(DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog), f => f.Code == "DRC-CS-03");
        Assert.Contains("15,5 A", hit.Message);
        Assert.Contains("13,1 A", hit.Message);
        Assert.Contains(motor.Id, hit.ObjectIds);

        foreach (var w in wires)
        {
            page.FindWireData(w.From, w.To)!.CrossSection = "2,5";
        }
        Assert.DoesNotContain(DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog), f => f.Code == "DRC-CS-03");

        // Sigorta: 16 A koruma + 1,5 mm² tel → uyarı (motoru sigorta gibi tanımlayıp aynı tellerle)
        record.Category = "Koruma/Otomatik sigortalar";
        record.Properties["Anma akımı"] = "16A";
        foreach (var w in wires)
        {
            page.FindWireData(w.From, w.To)!.CrossSection = "1,5";
        }
        Assert.Contains(DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog), f => f.Code == "DRC-CS-01");

        // Motor koruma: yalnız aralık varsa bilgi düzeyi, "Ayar" girilince ona göre
        record.Category = "Koruma/Motor koruma";
        record.Properties.Remove("Anma akımı");
        record.Properties["Ayar aralığı"] = "9-14A";
        var info = Assert.Single(DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog), f => f.Code == "DRC-CS-02");
        Assert.Equal(DrcSeverity.Info, info.Severity);
        record.Properties["Ayar"] = "11A";
        Assert.DoesNotContain(DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog), f => f.Code == "DRC-CS-02");

        Assert.DoesNotContain(baseline, f => f.Severity != DrcSeverity.Info);
    }
}
