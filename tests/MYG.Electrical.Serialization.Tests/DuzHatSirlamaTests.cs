using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>EPLAN'dan yeniden çizilen "Düz hat sırlama" örnek projesi.</summary>
public class DuzHatSirlamaTests
{
    private static readonly Lazy<DuzHatSirlama> Built = new(() => new DuzHatSirlama());

    [Fact]
    public void Builds_nineteen_pages_like_the_eplan_project()
    {
        var p = Built.Value;
        Assert.Equal(19, p.Doc.Pages.Count);
        Assert.Equal(["KAPAK", "GİRİŞ GÜÇ", "SSR", "İNVERTER", "İNVERTER 2", "İNVERTER 3", "İNVERTER 4", "İNVERTER 5", "İNVERTER 6",
            "CPU PLC", "MODUL 1", "MODUL 2", "MODUL 3", "MODUL 4", "MODUL 5", "DTC", "RÖLE ÇIKIŞLAR", "YEDEK RÖLE ÇIKIŞLAR", "HMI"],
            p.Doc.Pages.Select(x => x.Name));
    }

    [Fact]
    public void Drc_has_no_errors()
    {
        var p = Built.Value;
        var findings = DrcEngine.Run(p.Doc, p.Session.Network, p.Catalog);
        var errors = findings.Where(f => f.Severity == DrcSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Select(e => e.ToString())));
    }

    [Fact]
    public void Plc_wires_are_white_for_inputs_and_green_for_outputs_and_named_by_signal()
    {
        var p = Built.Value;
        var network = p.Session.Network;
        var drivePage = p.Doc.Pages.First(x => x.Name == "İNVERTER");
        var wires = network.Wires[drivePage];
        var names = string.Join(", ", wires.Select(w => drivePage.FindWireData(w.From, w.To) is { } d ? $"{d.Number}:{d.Color}" : "-"));
        Assert.True(names.Contains("M1-U1:KAHVE", StringComparison.Ordinal), names);
        var fault = wires.Single(w => drivePage.FindWireData(w.From, w.To)?.Number == "X10");
        Assert.Equal("BEYAZ", network.WireColor(drivePage, fault));
        var run = wires.Single(w => drivePage.FindWireData(w.From, w.To)?.Number == "Y10");
        Assert.Equal("YEŞİL", network.WireColor(drivePage, run));
        Assert.Contains(wires, w => drivePage.FindWireData(w.From, w.To) is { Number: "M1-U1", Color: "KAHVE" });
        Assert.Contains(wires, w => drivePage.FindWireData(w.From, w.To)?.Number == "R");
    }

    [Fact]
    public void Writes_sample_and_pdf()
    {
        var p = Built.Value;
        var json = ProjectSerializer.Serialize(p.Doc);
        var back = ProjectSerializer.Deserialize(json);
        Assert.Equal(p.Doc.Pages.Count, back.Pages.Count);
        var pdf = Environment.GetEnvironmentVariable("DUZHAT_PDF");
        using var stream = pdf is { Length: > 0 } ? (Stream)File.Create(pdf) : new MemoryStream();
        var warnings = new PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, stream,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome });
        var outside = p.Doc.Pages.SelectMany(pg => pg.Objects.Where(o => !pg.Bounds.Contains(Core.Editing.ObjectBounds.Get(o, p.Catalog)))
            .Select(o => $"{pg.Name}: {o.GetType().Name} {(o as PageLinkObject)?.Name}{(o as Core.Model.DeviceObject)?.Reference} {Core.Editing.ObjectBounds.Get(o, p.Catalog)}")).Take(12);
        Assert.True(warnings.Count == 0, string.Join("\n", outside));
        if (Environment.GetEnvironmentVariable("MYG_WRITE_SAMPLES") is { Length: > 0 })
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples");
            File.WriteAllText(Path.Combine(dir, DuzHatSirlama.FileName), json);
        }
    }

    /// <summary>
    /// Gerçek proje bilgileriyle çıktı (repoya yazılmaz): DUZHAT_INFO = ProjectInfo JSON dosyası, DUZHAT_OUT = klasör.
    /// </summary>
    [Fact]
    public void Exports_with_real_project_info_when_asked()
    {
        if (Environment.GetEnvironmentVariable("DUZHAT_INFO") is not { Length: > 0 } infoPath
            || Environment.GetEnvironmentVariable("DUZHAT_OUT") is not { Length: > 0 } outDir)
        {
            return;
        }
        var info = System.Text.Json.JsonSerializer.Deserialize<ProjectInfo>(File.ReadAllText(infoPath))!;
        var p = new DuzHatSirlama(info);
        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "DUZ_HAT_SIRLAMA.myge"), ProjectSerializer.Serialize(p.Doc));
        using var pdf = File.Create(Path.Combine(outDir, "DUZ_HAT_SIRLAMA_MYG.pdf"));
        new PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, pdf,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome });
    }
}
