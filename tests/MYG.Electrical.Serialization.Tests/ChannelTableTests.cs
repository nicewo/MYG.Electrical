using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Plc;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Kanal tablosu (toplu pin işlevi, panodan yapıştırma, PLC etiket tablosu), kurtarma kopyası ve PDF gezinme.</summary>
public class ChannelTableTests
{
    private static readonly SymbolCatalog Catalog = BuiltInSymbolLibrary.CreateCatalog(null);

    private static (EditorSession Session, DeviceObject Siemens, DeviceObject Delta, DeviceObject Drive, DeviceObject Sensor) Machine()
    {
        var doc = ProjectDocument.CreateNew("Kanal");
        var s = new EditorSession(doc, Catalog) { ActivePage = doc.Pages[1] };
        var siemens = Catalog.Find("plc.siemens.1211c.dcdcdc")!.CreateDevice(25, 40, "A1");
        var delta = Catalog.Find("plc.delta.as228t")!.CreateDevice(25, 120, "A2");
        s.AddPlacements([siemens]);
        s.AddPlacements([delta]);
        var drive = Catalog.Find("vfd.veichi.ac10")!.CreateDevice(300, 40, "T1");
        var sensor = Catalog.Find("iec.sensor.photo")!.CreateDevice(300, 150, "B1");
        s.AddPlacements([drive]);
        s.AddPlacements([sensor]);
        return (s, siemens, delta, drive, sensor);
    }

    [Fact]
    public void Lists_plc_and_drive_channels_but_not_single_sensors()
    {
        var m = Machine();
        var all = PlcChannels.All(m.Session.Document);
        Assert.Contains(all, c => c.Device == m.Siemens && c.Address == "I0.0" && c.IsInput);
        Assert.Contains(all, c => c.Device == m.Delta && c.Address == "X0.15");
        Assert.Contains(all, c => c.Device == m.Drive && c.Address == "X1");
        Assert.DoesNotContain(all, c => c.Device == m.Sensor);
        Assert.Equal(["A1", "A2", "T1"], all.Select(c => c.Device.Reference).Distinct());
        Assert.Equal(10, all.Count(c => c.Device == m.Siemens));
    }

    [Fact]
    public void Pasted_excel_rows_go_down_from_the_selected_channel_or_to_their_address()
    {
        var m = Machine();
        var ch = PlcChannels.Of(m.Session.Document.Pages[1], m.Siemens);
        // Sırayla: I0.1'den başla; boş satır I0.3'ü atlar
        var seq = PlcChannels.Distribute("Acil stop\r\nKapı kapalı\r\n\r\nBaşlat\r\n", ch, start: 1);
        Assert.Equal([("I0.1", "Acil stop"), ("I0.2", "Kapı kapalı"), ("I0.4", "Başlat")], seq.Select(a => (a.Channel.Address, a.Text)));

        // Adres sütunlu liste (sıra karışık, %, Almanca E/A, fazladan sütun): adrese gider, adresten sonraki ilk hücre işlev
        var byAddress = PlcChannels.Distribute("%Q0.1\tKorna\n E0.5 \tSensör\t-B3\nQ0.3\t-\n", ch, start: 0);
        Assert.Contains(byAddress, a => a.Channel.Address == "Q0.1" && a.Text == "Korna");
        Assert.Contains(byAddress, a => a.Channel.Address == "I0.5" && a.Text == "Sensör");
        Assert.Contains(byAddress, a => a.Channel.Address == "Q0.3" && a.Text.Length == 0); // "-" boşaltır
        Assert.Equal(3, byAddress.Count);

        // Toplu uygulama tek geri alma adımı
        var changed = m.Session.SetPinTexts(seq.Select(a => (a.Channel.Device, a.Channel.PinId, a.Text)));
        Assert.Equal(3, changed);
        Assert.Equal("Kapı kapalı", m.Siemens.PinText("I0.2"));
        m.Session.Undo();
        Assert.Equal(string.Empty, m.Siemens.PinText("I0.1"));
        Assert.Equal(string.Empty, m.Siemens.PinText("I0.4"));
        Assert.Equal(0, m.Session.SetPinTexts([]));
    }

    [Fact]
    public void Tag_names_and_tia_portal_table()
    {
        Assert.Equal("Kapi_kapali_sensoru", PlcChannels.TagName("Kapı kapalı sensörü", "I0.0"));
        Assert.Equal("KULE_KIRMIZI", PlcChannels.TagName("KULE | KIRMIZI", "Q0.0"));
        Assert.Equal("X0_1_kat_lamba", PlcChannels.TagName("1. kat lamba", "X0"));
        Assert.Equal("%I0.0", PlcChannels.SiemensBitAddress("I0.0"));
        Assert.Equal("%Q1.7", PlcChannels.SiemensBitAddress("%q1.7"));
        Assert.Equal("%I2.3", PlcChannels.SiemensBitAddress("E2.3"));
        Assert.Null(PlcChannels.SiemensBitAddress("X0.0"));
        Assert.Null(PlcChannels.SiemensBitAddress("I0.8"));

        var m = Machine();
        m.Siemens.PinTexts["I0.0"] = "Acil stop";
        m.Siemens.PinTexts["I0.1"] = "Acil stop";      // aynı ad → _2
        m.Siemens.PinTexts["Q0.0"] = "Motor | ileri";
        m.Delta.PinTexts["X0.0"] = "Delta girişi";     // TIA'ya gitmez
        var all = PlcChannels.All(m.Session.Document);
        var tia = PlcChannels.TiaTagTable(all, out var skipped);
        Assert.Equal(PlcChannels.TiaSheet, tia.Title);
        Assert.Equal(PlcChannels.TiaHeaders, tia.Headers);
        Assert.Equal(1, skipped);
        Assert.Equal([["Acil_stop", "Default tag table", "Bool", "%I0.0", "Acil stop", "True", "True", "True", "", ""],
                      ["Acil_stop_2", "Default tag table", "Bool", "%I0.1", "Acil stop", "True", "True", "True", "", ""],
                      ["Motor_ileri", "Default tag table", "Bool", "%Q0.0", "Motor ileri", "True", "True", "True", "", ""]],
            tia.Rows.Select(r => r.ToArray()));

        var symbols = PlcChannels.SymbolList(all);
        Assert.Contains(symbols.Rows, r => r[0] == "Delta_girisi" && r[1] == "X0.0" && r[4] == "A2" && r[5] == "Giriş");
        Assert.Equal(4, symbols.Rows.Count);
        Assert.True(PlcChannels.SymbolList(all, onlyNamed: false).Rows.Count > 30); // yedekler dahil

        // PLC G/Ç raporunda işlev sütunu pin yazısı
        var io = Core.Reports.ProjectReports.PlcIoList(m.Session.Document, m.Session.Network, Catalog);
        Assert.Contains(io.Rows, r => r[0] == "A1" && r[1] == "Q0.0" && r[3] == "Motor ileri");
    }

    [Fact]
    public void Recovery_copy_survives_a_crash_and_is_cleared_after_save()
    {
        var dir = Path.Combine(Path.GetTempPath(), "myg-recovery-" + Guid.NewGuid().ToString("N"));
        try
        {
            var crashed = new RecoveryStore(dir, Serilog.Core.Logger.None);
            var doc = ProjectDocument.CreateNew("Kurtar");
            crashed.Write(doc, @"D:\Projeler\Kurtar.myge");
            crashed.Write(doc, @"D:\Projeler\Kurtar.myge"); // üzerine yazar, tek kopya

            // Yeni açılış: başka oturum, önceki kopyayı görür
            var next = new RecoveryStore(dir, Serilog.Core.Logger.None);
            var orphan = Assert.Single(next.Orphans());
            Assert.Equal("Kurtar", orphan.ProjectName);
            Assert.Equal(@"D:\Projeler\Kurtar.myge", orphan.OriginalPath);
            Assert.Equal("Kurtar", ProjectSerializer.Deserialize(File.ReadAllText(orphan.File)).Project.Name);
            Assert.Empty(crashed.Orphans()); // kendi kopyasını kurtarma diye önermez

            next.Discard(orphan);
            Assert.Empty(next.Orphans());

            next.Write(doc, null);
            next.Clear(); // kaydedildi / normal kapanış
            Assert.Empty(Directory.GetFiles(dir));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void Pdf_has_page_bookmarks_and_clickable_cross_references()
    {
        var p = new DuzHatSirlama();
        using var stream = new MemoryStream();
        new PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, stream, new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome });
        stream.Position = 0;
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Equal(p.Doc.Pages.Count, pdf.PageCount);

        var outlines = pdf.Internals.Catalog.Elements.GetDictionary("/Outlines");
        Assert.NotNull(outlines);
        Assert.Equal("/UseOutlines", pdf.Internals.Catalog.Elements.GetName("/PageMode"));

        var links = 0;
        for (var i = 0; i < pdf.PageCount; i++)
        {
            var page = pdf.Pages[i];
            var annots = page.Elements.GetArray("/Annots");
            if (annots is null)
            {
                continue;
            }
            foreach (var item in annots.Elements)
            {
                var a = (item as PdfSharp.Pdf.Advanced.PdfReference)?.Value as PdfDictionary ?? item as PdfDictionary;
                if (a?.Elements.GetName("/Subtype") != "/Link")
                {
                    continue;
                }
                var r = a.Elements.GetRectangle("/Rect");
                // Bağlantı kutusu sayfanın içinde ve yazı boyunda (birkaç mm)
                Assert.InRange(r.X1, 0, page.Width.Point);
                Assert.InRange(r.Y2, 0, page.Height.Point);
                Assert.InRange(r.Width, 1, 60);
                Assert.InRange(r.Height, 1, 30);
                links++;
            }
        }
        Assert.True(links > 10, $"çapraz referans bağlantısı: {links}");
    }

    [Fact]
    public void Commissioning_checklist_lists_named_channels_with_test_method_and_spares()
    {
        var m = Machine();
        m.Session.SetPinTexts([(m.Siemens, "I0.0", "Acil stop"), (m.Siemens, "Q0.0", "Motor | ileri"), (m.Delta, "X0.3", "Kapı kapalı")]);
        var table = PlcChannels.CommissioningList(m.Session.Document, m.Session.Network, out var spares);
        Assert.Equal(PlcChannels.TestHeaders, table.Headers);
        // A1 çıkışları ile A2 girişleri karşılıklı olduğu için otomatik kablolandı: yazısız ama bağlı kanallar da listede
        Assert.Equal(3, table.Rows.Count(r => r[4] != "(işlev yazılmamış)"));
        Assert.All(table.Rows.Where(r => r[4] == "(işlev yazılmamış)"), r => Assert.NotEmpty(r[5]));
        var acil = table.Rows[0];
        Assert.Equal(["", "A1", "I0.0", "Giriş", "Acil stop"], acil.Take(5));
        Assert.StartsWith("Sinyali ver → I0.0", acil[7]);
        Assert.StartsWith("/2.", acil[6]);
        Assert.Contains(table.Rows, r => r[2] == "Q0.0" && r[4] == "Motor ileri" && r[7].StartsWith("Q0.0 zorla", StringComparison.Ordinal));
        Assert.Contains(spares, s => s.Device == "A1" && s.Addresses.StartsWith("I0.1, I0.2", StringComparison.Ordinal));
        Assert.DoesNotContain(spares.SelectMany(s => s.Addresses.Split(", ").Select(a => (s.Device, a))), x => table.Rows.Any(r => r[1] == x.Device && r[2] == x.a));
        Assert.Contains(spares, s => s.Device == "A2" && !s.Addresses.Contains("X0.3", StringComparison.Ordinal));

        // Çok satırlı liste birden fazla sayfaya bölünür, her sayfa A4 yatay
        var many = new Core.Reports.ReportTable(table.Title, table.Headers,
            Enumerable.Range(0, 70).Select(i => (IReadOnlyList<string>)["", "A1", $"I{i / 8}.{i % 8}", "Giriş", $"Sinyal {i} çok uzun bir açıklama yazısı kesilmeli mi bakalım", "-S1:13", "/2.1", "Sinyali ver", ""]).ToList());
        using var ms = new MemoryStream();
        ChecklistPdf.Write(many, m.Session.Document.Project, "Devreye alma G/Ç test listesi", spares, ms);
        if (Environment.GetEnvironmentVariable("MYG_CHECKLIST_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllBytes(outPath, ms.ToArray());
        }
        ms.Position = 0;
        using var pdf = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
        Assert.InRange(pdf.PageCount, 3, 5);
        Assert.True(pdf.Pages[0].Width.Millimeter > pdf.Pages[0].Height.Millimeter);
    }

    [Fact]
    public void Pdf_report_pages_are_appended_with_table_of_contents_and_project_is_unchanged()
    {
        var p = new DuzHatSirlama();
        var before = p.Doc.Pages.Count;
        var built = Core.Reports.ReportPages.Build(p.Doc, p.Session.Network, p.Catalog);
        Assert.StartsWith("İçindekiler", built[0].Page.Name);
        Assert.Contains(built, x => x.Page.Name.StartsWith("Malzeme listesi", StringComparison.Ordinal));
        Assert.Contains(built, x => x.Page.Name.StartsWith("Klemens planı", StringComparison.Ordinal));
        Assert.Contains(built, x => x.Page.Name.StartsWith("PLC G/Ç listesi", StringComparison.Ordinal));
        Assert.DoesNotContain(built, x => x.Page.Name.StartsWith("Kablo planı", StringComparison.Ordinal)); // kablo yok → sayfa yok
        var toc = built[0].Slice.Table;
        Assert.Equal(before + built.Count, toc.Rows.Count); // her sayfa (raporlar dahil) içindekilerde
        Assert.Equal(built[^1].Page.Name, toc.Rows[^1][1]);
        Assert.Equal((before + built.Count).ToString(System.Globalization.CultureInfo.InvariantCulture), toc.Rows[^1][0]);
        Assert.All(built, x => Assert.True(x.Page.Format == PageFormat.A4 && x.Page.Height > x.Page.Width)); // A4 dikey

        using var ms = new MemoryStream();
        new PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, ms,
            new PdfExportOptions { Colors = Core.Rendering.ColorScheme.Monochrome, IncludeReports = true });
        if (Environment.GetEnvironmentVariable("MYG_REPORTS_OUT") is { Length: > 0 } outPath)
        {
            File.WriteAllBytes(outPath, ms.ToArray());
        }
        Assert.Equal(before, p.Doc.Pages.Count); // geçici sayfalar kaldırıldı
        ms.Position = 0;
        using var pdf = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
        Assert.Equal(before + built.Count, pdf.PageCount);

        // Tek sayfa aktarımında rapor eklenmez
        using var one = new MemoryStream();
        new PdfExporter(p.Catalog, Serilog.Core.Logger.None).Export(p.Doc, one, new PdfExportOptions { PageIndices = [1], IncludeReports = true });
        one.Position = 0;
        using var single = PdfReader.Open(one, PdfDocumentOpenMode.Import);
        Assert.Equal(1, single.PageCount);
    }
}
