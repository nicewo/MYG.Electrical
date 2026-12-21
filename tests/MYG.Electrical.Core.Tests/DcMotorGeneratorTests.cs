using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Generation;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Core.Tests;

/// <summary>Makine tarifinden DC motor (röleyle çift yön), çoklu güç kaynağı, saha ve kontrol kartı üretimi (garaj kapısı).</summary>
public class DcMotorGeneratorTests
{
    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "GarajKapisiOrnek.json");

    private static (GenerationResult Result, EditorSession Session) Generate()
    {
        var spec = MachineSpec.Parse(File.ReadAllText(SamplePath), out var error) ?? throw new InvalidOperationException(error);
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        var result = ProjectGenerator.Generate(spec, catalog);
        return (result, new EditorSession(result.Document, catalog));
    }

    private static List<DeviceObject> Devices(ProjectDocument doc, string? page = null) =>
        doc.Pages.Where(p => page is null || p.Name == page).SelectMany(p => p.Objects).OfType<DeviceObject>().ToList();

    [Fact]
    public void Garage_spec_builds_expected_pages_without_warnings_or_drc_errors()
    {
        var (r, session) = Generate();
        var doc = r.Document;
        Assert.Equal(["KAPAK", "GİRİŞ GÜÇ", "DC MOTORLAR", "RÖLE BOBİNLERİ", "SAHA SİNYALLERİ", "AYDINLATMA", "KONTROL KARTI"],
            doc.Pages.Select(p => p.Name));
        Assert.True(r.Warnings.Count == 0, string.Join("\n", r.Warnings));

        var errors = DrcEngine.Run(doc, session.Network, session.Catalog)
            .Where(f => f.Severity == DrcSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Select(e => e.ToString())));
    }

    [Fact]
    public void Single_phase_supply_draws_two_psus_in_series_for_36v()
    {
        var (r, _) = Generate();
        var power = r.Document.Pages.First(p => p.Name == "GİRİŞ GÜÇ");
        var devices = Devices(r.Document, "GİRİŞ GÜÇ");
        Assert.Contains(devices, d => d.SymbolId == "iec.mcb.1pn");
        Assert.DoesNotContain(devices, d => d.SymbolId == "iec.disconnector.3p");
        Assert.Equal(2, devices.Count(d => d.SymbolId == "iec.psu.24vdc"));
        Assert.Contains(devices, d => d.SymbolId == "iec.psu.24vdc" && d.Description.Contains("12VDC", StringComparison.Ordinal));
        var potentials = power.Objects.OfType<PotentialObject>().Select(p => p.Name).ToList();
        Assert.Equal(["L", "N", "PE"], potentials);
        var links = power.Objects.OfType<PageLinkObject>().Select(l => l.Name).ToList();
        Assert.Contains("+24VDC", links);
        Assert.Contains("0VDC", links);
        Assert.Contains("+36VDC", links);
        Assert.Contains("L", links);   // aydınlatma sayfasına
        Assert.DoesNotContain("R", links);
    }

    [Fact]
    public void Dc_motors_use_h_bridge_relays_with_interlock_and_safety_contacts()
    {
        var (r, session) = Generate();
        var doc = r.Document;
        var motors = Devices(doc).Where(d => d.SymbolId == "iec.motor.dc").ToList();
        Assert.Equal(2, motors.Count);
        Assert.Contains("36VDC", motors[0].Description, StringComparison.Ordinal);

        // H-köprü: kapı başına 2 C/O kontak (AÇ, KAPAT), motor klemensleri -X2
        var dcPage = Devices(doc, "DC MOTORLAR");
        Assert.Equal(4, dcPage.Count(d => d.SymbolId == "iec.contact.co"));
        Assert.Equal(4, dcPage.Count(d => d.Reference == "-X2"));

        // Bobin hatları: AÇ bobini (-K1) hattında güvenlik rölesi NC'si ve KAPAT rölesinin (-K2) 21-22 kilitleme kontağı
        var coils = Devices(doc, "RÖLE BOBİNLERİ");
        Assert.Equal(4, coils.Count(d => d.SymbolId == "iec.coil"));
        var interlocks = coils.Where(d => d.SymbolId == "iec.contact.nc" && d.PinLabel("11") == "21").ToList();
        Assert.Equal(4, interlocks.Count);
        Assert.Contains(interlocks, d => d.Reference == "-K2");
        Assert.Contains(interlocks, d => d.Reference == "-K1");
        Assert.Equal(4, coils.Count(d => d.SymbolId == "iec.contact.nc" && d.PinLabel("11") == "11"));

        // -K1 bobini ile K2 kilitleme kontağı aynı iletkende (seri)
        var page = doc.Pages.First(p => p.Name == "RÖLE BOBİNLERİ");
        var k1Coil = coils.First(d => d.Reference == "-K1" && d.SymbolId == "iec.coil");
        var k2Nc = interlocks.First(d => d.Reference == "-K2");
        var net = session.Network;
        Assert.Equal(net.NetOf(new PinRef(k1Coil.Id, "A1")), net.NetOf(new PinRef(k2Nc.Id, "12")));

        // Saha: 4 limit switch, 4 güvenlik bobini, saha klemensleri -X3
        var field = Devices(doc, "SAHA SİNYALLERİ");
        Assert.Equal(4, field.Count(d => d.SymbolId == "iec.limitswitch"));
        Assert.Equal(4, field.Count(d => d.SymbolId == "iec.coil"));
        Assert.Equal(8, field.Count(d => d.Reference == "-X3"));
        Assert.NotNull(page);
    }

    [Fact]
    public void Control_board_shows_pin_names_and_signal_counts()
    {
        var (r, session) = Generate();
        var doc = r.Document;
        var board = Devices(doc, "KONTROL KARTI").Single(d => d.Reference == "-A1");
        var pins = board.ConnectionPoints.Select(c => c.Id).ToList();
        Assert.Equal(["GPIO13", "GPIO12", "GPIO14", "GPIO27", "GPIO26", "GPIO25", "GPIO33", "GPIO32"],
            board.ConnectionPoints.Where(c => c.Function == PinFunction.Input).Select(c => c.Id));
        Assert.Equal(["GPIO16", "GPIO17", "GPIO5", "GPIO18", "GPIO19", "GPIO21", "GPIO22", "GPIO23"],
            board.ConnectionPoints.Where(c => c.Function == PinFunction.Output).Select(c => c.Id));
        Assert.Equal("KAPI 1 AÇIK LİMİT", board.PinTexts["GPIO13"]);
        Assert.Equal("YEDEK GİRİŞ 1", board.PinTexts["GPIO33"]);
        Assert.Contains("GPIO16", pins);
        Assert.Contains("8 giriş, 8 çıkış", r.Summary, StringComparison.Ordinal);
        Assert.Contains("2 DC motor", r.Summary, StringComparison.Ordinal);

        // Limit girişi saha sayfasından sayfa bağlantısıyla gelir; kablo numarası pin adı, rengi BEYAZ
        var page = doc.Pages.First(p => p.Name == "KONTROL KARTI");
        var wires = session.Network.Wires[page].Select(w => (Wire: w, Data: page.FindWireData(w.From, w.To))).ToList();
        var limit = wires.First(w => w.Data?.Number == "GPIO13");
        Assert.Equal("BEYAZ", session.Network.WireColor(page, limit.Wire));
        var open = wires.First(w => w.Data?.Number == "GPIO16");
        Assert.Equal("YEŞİL", session.Network.WireColor(page, open.Wire));

        // Aydınlatma: 2 armatür, lamba röle kontakları, 230V klemensleri -X4
        var lights = Devices(doc, "AYDINLATMA");
        Assert.Equal(2, lights.Count(d => d.SymbolId == "iec.light"));
        Assert.Equal(2, lights.Count(d => d.SymbolId == "iec.contact.no"));
        Assert.Equal(4, lights.Count(d => d.Reference == "-X4"));
    }
}
