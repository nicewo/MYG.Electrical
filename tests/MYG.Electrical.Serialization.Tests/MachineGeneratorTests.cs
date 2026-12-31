using MYG.Electrical.Core.Drc;
using MYG.Electrical.Core.Generation;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Makine tarifinden (JSON) proje üretimi.</summary>
public class MachineGeneratorTests
{
    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "MakineTarifiOrnek.json");

    private static (GenerationResult Result, Core.Symbols.SymbolCatalog Catalog) Generate(string json)
    {
        var spec = MachineSpec.Parse(json, out var error) ?? throw new InvalidOperationException(error);
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        return (ProjectGenerator.Generate(spec, catalog), catalog);
    }

    [Fact]
    public void Sample_spec_builds_pages_without_drc_errors_and_exports_pdf()
    {
        var (r, catalog) = Generate(File.ReadAllText(SamplePath));
        var doc = r.Document;
        Assert.Equal(["KAPAK", "GİRİŞ GÜÇ", "ISITMA", "İNVERTER", "İNVERTER 2", "MOTORLAR", "CPU PLC (1/2)", "CPU PLC (2/2)", "MODÜL 1 (1/2)", "MODÜL 1 (2/2)", "HMI"],
            doc.Pages.Select(p => p.Name));
        Assert.DoesNotContain(r.Warnings, w => !w.StartsWith("A4: ", StringComparison.Ordinal) || w.Contains("sığmadı", StringComparison.Ordinal));

        var session = new Core.Editing.EditorSession(doc, catalog);
        var findings = DrcEngine.Run(doc, session.Network, catalog);
        var errors = findings.Where(f => f.Severity == DrcSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors.Select(e => e.ToString())));

        // Sinyal adı ve renk: inverter arıza girişi BEYAZ, çalış çıkışı YEŞİL; motor damarı KAHVE
        var drive = doc.Pages.First(p => p.Name == "İNVERTER");
        var wires = session.Network.Wires[drive];
        var data = wires.Select(w => (Wire: w, Data: drive.FindWireData(w.From, w.To))).ToList();
        Assert.Contains(data, d => d.Data is { Number: "M1-U1", Color: "KAHVE" });
        var cpu = doc.Pages.First(p => p.Name.StartsWith("CPU", StringComparison.Ordinal));
        var cpuWires = session.Network.Wires[cpu].Select(w => (w, cpu.FindWireData(w.From, w.To))).ToList();
        var x00 = cpuWires.First(d => d.Item2?.Number == "X0.0");
        Assert.Equal("BEYAZ", session.Network.WireColor(cpu, x00.w));

        // Delta AS (word): CPU 12 çıkış Y0.0–Y0.11, modül yeni word'le Y1.0'dan başlar; girişler CPU'da X0.0–X0.15
        var mdl = doc.Pages.SelectMany(p => p.Objects).OfType<DeviceObject>().Where(d => d.Reference == "MDL1").SelectMany(d => d.ConnectionPoints).Select(c => c.Id).ToList();
        Assert.Contains("Y1.0", mdl);
        Assert.Contains("X1.0", mdl);
        Assert.DoesNotContain("Y0.12", mdl);

        var json = ProjectSerializer.Serialize(doc);
        Assert.Equal(doc.Pages.Count, ProjectSerializer.Deserialize(json).Pages.Count);
        var pdf = Environment.GetEnvironmentVariable("GEN_PDF");
        using var stream = pdf is { Length: > 0 } ? (Stream)File.Create(pdf) : new MemoryStream();
        var warnings = new PdfExporter(catalog, Serilog.Core.Logger.None).Export(doc, stream,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome });
        var outside = doc.Pages.SelectMany(pg => pg.Objects.Where(o => !pg.Bounds.Contains(Core.Editing.ObjectBounds.Get(o, catalog)))
            .Select(o => $"{pg.Name}: {o.GetType().Name} {(o as PageLinkObject)?.Name}{(o as DeviceObject)?.Reference}")).Take(12);
        Assert.True(warnings.Count == 0, string.Join("\n", warnings.Concat(outside)));
    }

    [Fact]
    public void Garage_spec_exports_pdf_with_everything_inside_the_pages()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "GarajKapisiOrnek.json");
        var (r, catalog) = Generate(File.ReadAllText(path));
        var doc = r.Document;
        var json = ProjectSerializer.Serialize(doc);
        Assert.Equal(doc.Pages.Count, ProjectSerializer.Deserialize(json).Pages.Count);
        var pdf = Environment.GetEnvironmentVariable("GEN_PDF_GARAJ");
        using var stream = pdf is { Length: > 0 } ? (Stream)File.Create(pdf) : new MemoryStream();
        var warnings = new PdfExporter(catalog, Serilog.Core.Logger.None).Export(doc, stream,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome });
        var outside = doc.Pages.SelectMany(pg => pg.Objects.Where(o => !pg.Bounds.Contains(Core.Editing.ObjectBounds.Get(o, catalog)))
            .Select(o => $"{pg.Name}: {o.GetType().Name} {(o as PageLinkObject)?.Name}{(o as DeviceObject)?.Reference}")).ToList();
        Assert.True(warnings.Count == 0 && outside.Count == 0, string.Join("\n", warnings.Concat(outside)));
    }

    [Fact]
    public void Default_paper_is_A4_with_the_same_connections_and_numbers_as_A3()
    {
        var sample = File.ReadAllText(SamplePath);
        var withoutPaper = System.Text.RegularExpressions.Regex.Replace(sample, ",\\s*\"kagit\"\\s*:\\s*\"A4\"", string.Empty);
        Assert.DoesNotContain("kagit", withoutPaper);
        var (a4, a4Catalog) = Generate(withoutPaper);
        var (a3, a3Catalog) = Generate(sample.Replace("\"A4\"", "\"A3\"", StringComparison.Ordinal));
        // Yalnız %70'in altına küçülen (geniş PLC) sayfalar uyarılır; sığmayan sayfa yok.
        Assert.All(a4.Warnings, w => Assert.Matches("^A4: '(CPU PLC|MODÜL 1).*0,69 oranına", w));

        Assert.All(a4.Document.Pages, p => Assert.Equal(Core.Pages.PageFormat.A4, p.Format));
        Assert.All(a3.Document.Pages, p => Assert.Equal(Core.Pages.PageFormat.A3, p.Format));
        var outside = a4.Document.Pages.SelectMany(pg =>
        {
            var area = Core.Rendering.PageLayout.DrawingArea(pg, a4.Document.Settings.Frame);
            return pg.Objects.Where(o =>
            {
                var b = Core.Editing.ObjectBounds.Get(o, a4Catalog);
                return b.Left < area.Left - 0.01 || b.Top < area.Top - 0.01 || b.Right > area.Right + 0.01 || b.Bottom > area.Bottom + 0.01;
            }).Select(o => $"{pg.Name}: {o.GetType().Name}");
        }).ToList();
        Assert.True(outside.Count == 0, string.Join("\n", outside));
        Assert.Equal(Wiring(a3.Document, a3Catalog), Wiring(a4.Document, a4Catalog));
    }

    /// <summary>Kablolar, nesne sırasıyla tanımlanan uçları ve numaralarıyla (kimlikler üretimden üretime değişir).</summary>
    private static List<string> Wiring(Core.Pages.ProjectDocument doc, Core.Symbols.SymbolCatalog catalog)
    {
        var session = new Core.Editing.EditorSession(doc, catalog);
        return doc.Pages.SelectMany(page =>
        {
            var index = page.Objects.Select((o, i) => (o.Id, i)).ToDictionary(x => x.Id, x => x.i);
            return session.Network.Wires[page].Select(w =>
            {
                string[] ends = [$"{index[w.From.OwnerId]}.{w.From.PinId}", $"{index[w.To.OwnerId]}.{w.To.PinId}"];
                Array.Sort(ends, StringComparer.Ordinal);
                return $"{page.Name}: {ends[0]} - {ends[1]} = {page.FindWireData(w.From, w.To)?.Number}";
            });
        }).Order(StringComparer.Ordinal).ToList();
    }

    [Fact]
    public void Addresses_follow_plc_format_and_unknown_types_warn()
    {
        var (r, _) = Generate("""
            Elbette, işte JSON:
            ```json
            { "plc": { "adresBicimi": "sekizli", "cpuGiris": 8, "cpuCikis": 8, "modulGiris": 8, "modulCikis": 8 },
              "girisler": [ { "ad": "Sensör", "tip": "uzay", "adet": 10 } ],
              "cikislar": [ { "ad": "Lamba", "tip": "lamba" } ], }
            ```
            """);
        Assert.Contains(r.Warnings, w => w.Contains("uzay", StringComparison.Ordinal));
        var pins = r.Document.Pages.SelectMany(p => p.Objects).OfType<DeviceObject>().Where(d => d.Reference == "MDL1")
            .SelectMany(d => d.ConnectionPoints).Select(c => c.Id).ToList();
        Assert.Contains("X10", pins);   // sekizli: X0..X7 CPU, X10.. modül
        Assert.Contains("X17", pins);
    }

    [Fact]
    public void Bad_json_gives_a_readable_error()
    {
        Assert.Null(MachineSpec.Parse("JSON yok", out var e1));
        Assert.Contains("JSON bulunamadı", e1);
        Assert.Null(MachineSpec.Parse("{ \"motorlar\": [ { \"ad\": } ] }", out var e2));
        Assert.Contains("satır", e2);
    }

    [Fact]
    public void Prompt_contains_schema_and_example()
    {
        var prompt = MachineSpecPrompt.Text;
        Assert.Contains("myg-makine/1", prompt);
        Assert.Contains("\"motorlar\"", prompt);
        Assert.NotNull(MachineSpec.Parse(MachineSpecPrompt.ExampleJson, out _));
        Assert.Equal(File.ReadAllText(SamplePath).Trim().ReplaceLineEndings(), MachineSpecPrompt.ExampleJson.Trim().ReplaceLineEndings());
    }
}
