using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Reports;

/// <summary>Rapor sayfasının içeriği: tablonun bir dilimi ve sütun genişlikleri (mm).</summary>
public sealed record ReportSlice(ReportTable Table, int Start, int Count, IReadOnlyList<double> Widths, int Part, int Parts);

/// <summary>
/// PDF'in sonuna eklenen rapor sayfaları (EPLAN "değerlendirme sayfaları"): içindekiler, malzeme listesi, klemens planı,
/// kablo planı, PLC G/Ç listesi. Her sayfa projenin çerçeve/antetiyle basılır; uzun tablolar sayfalara bölünür, her
/// sayfada sütun başlığı tekrarlanır. Boş raporlar sayfa üretmez.
/// </summary>
public static class ReportPages
{
    public const double RowHeight = 4.8;
    public const double HeaderHeight = 6.5;
    public const double TitleHeight = 9;
    public const double TextHeight = 2.2;
    private const double CharWidth = 0.56; // Arial ortalama karakter genişliği / yazı yüksekliği

    /// <summary>Sayfa başına satır.</summary>
    public static int RowsPerPage(Rect2D area) => Math.Max(5, (int)((area.Height - TitleHeight - HeaderHeight - 4) / RowHeight));

    /// <summary>
    /// Rapor sayfaları (içindekiler başta). Sayfalar A4 dikey, ad "Klemens planı (2/3)" gibi; döndürülen sayfalar
    /// projeye eklenmez — PDF aktarımı geçici olarak sona ekler.
    /// </summary>
    public static IReadOnlyList<(Page Page, ReportSlice Slice)> Build(ProjectDocument doc, ProjectNetwork network, ISymbolCatalog catalog)
    {
        // Listeler EPLAN değerlendirme sayfaları gibi A4 dikey: okunması ve klasöre takılması kolay
        const PageFormat format = PageFormat.A4;
        const PageOrientation orientation = PageOrientation.Portrait;
        var (w, h) = PageSizes.Get(format, orientation);
        Page NewPage(string name) => new() { Name = name, Type = PageType.Schematic, Format = format, Orientation = orientation, Width = w, Height = h };
        var area = Area(NewPage(""), doc);
        var perPage = RowsPerPage(area);

        var tables = new[]
        {
            ProjectReports.BillOfMaterials(doc),
            ProjectReports.TerminalPlan(doc, network, catalog),
            ProjectReports.CablePlan(doc, network),
            ProjectReports.PlcIoList(doc, network, catalog),
            // Pano yerleşimi olan projede teknisyenin bağlantı listesi
            doc.Pages.Any(Cabinet.PanelGeometry.IsPanelPage) ? Cabinet.WiringList.Table(doc, network) : new ReportTable("", [], []),
        }.Where(t => t.Rows.Count > 0).Select(t => OutputText.Translate(t, doc)).ToList();

        var body = new List<(Page, ReportSlice)>();
        foreach (var t in tables)
        {
            body.AddRange(Slices(t, area.Width, perPage).Select(s => (NewPage(Name(t.Title, s)), s)));
        }

        // İçindekiler: mevcut sayfalar + kendisi + rapor sayfaları (kendi sayfa sayısı satır sayısına bağlı)
        var tocPages = 1;
        while (doc.Pages.Count + tocPages + body.Count > tocPages * perPage)
        {
            tocPages++;
        }
        var first = doc.Pages.Count + 1;
        var rows = new List<IReadOnlyList<string>>();
        for (var i = 0; i < doc.Pages.Count; i++)
        {
            rows.Add([Num(i + 1), doc.Pages[i].Name, TypeName(doc.Pages[i])]);
        }
        for (var i = 0; i < tocPages; i++)
        {
            var tocTitle = OutputText.T(doc, "İçindekiler");
            rows.Add([Num(first + i), tocPages == 1 ? tocTitle : $"{tocTitle} ({i + 1}/{tocPages})", "Rapor"]);
        }
        for (var i = 0; i < body.Count; i++)
        {
            rows.Add([Num(first + tocPages + i), body[i].Item1.Name, "Rapor"]);
        }
        var toc = OutputText.Translate(new ReportTable("İçindekiler", ["Sayfa", "Sayfa adı", "Tür"], rows), doc);
        var tocSlices = Slices(toc, area.Width, perPage).Select(s => (NewPage(Name(toc.Title, s)), s)).ToList();
        return [.. tocSlices, .. body];
    }

    private static string Name(string title, ReportSlice s) => s.Parts == 1 ? title : $"{title} ({s.Part}/{s.Parts})";

    private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

    private static string TypeName(Page p) => p.Type switch
    {
        PageType.Cover => "Kapak",
        PageType.PanelLayout => "Pano yerleşimi",
        _ => "Şema",
    };

    /// <summary>Tablonun yazılacağı alan: çizim alanı, kenarlardan 5 mm içeride.</summary>
    public static Rect2D Area(Page page, ProjectDocument doc)
    {
        var a = PageLayout.DrawingArea(page, doc.Settings.Frame);
        return new Rect2D(a.X + 5, a.Y + 3, a.Width - 10, a.Height - 5);
    }

    /// <summary>Sütun genişlikleri içerik uzunluğuna göre (başlık en az, uzun metin en çok 70 karakter), alana yayılır.</summary>
    public static IReadOnlyList<double> Widths(ReportTable table, double width)
    {
        var weights = table.Headers.Select((h, c) =>
        {
            var longest = table.Rows.Select(r => c < r.Count ? r[c].Length : 0).DefaultIfEmpty(0).Max();
            return Math.Clamp(Math.Max(h.Length, longest), 4, 70) + 2.0;
        }).ToList();
        var natural = weights.Sum() * TextHeight * CharWidth;
        var scale = width / natural;
        return weights.Select(x => x * TextHeight * CharWidth * scale).ToList();
    }

    private static List<ReportSlice> Slices(ReportTable table, double width, int perPage)
    {
        var widths = Widths(table, width);
        var parts = Math.Max(1, (int)Math.Ceiling(table.Rows.Count / (double)perPage));
        return Enumerable.Range(0, parts)
            .Select(i => new ReportSlice(table, i * perPage, Math.Min(perPage, table.Rows.Count - i * perPage), widths, i + 1, parts))
            .ToList();
    }

    /// <summary>Tablo dilimini alana çizer: başlık, gri sütun başlığı, ince satır çizgileri, dikey ayraçlar.</summary>
    public static void Compose(ReportSlice slice, Rect2D area, ISceneSink sink, uint textColor = DrawingStyles.Black, OutputLanguage lang = OutputLanguage.Turkish)
    {
        var x0 = area.Left;
        var y = area.Top + TitleHeight - 2.5;
        var title = slice.Parts == 1 ? slice.Table.Title : $"{slice.Table.Title}  ({slice.Part}/{slice.Parts})";
        sink.DrawText(title, new Point2D(x0, y), 4.2, textColor, TextAlign.Left, bold: true);
        sink.DrawText($"{slice.Table.Rows.Count} {OutputText.T(lang, "satır")}", new Point2D(area.Right, y), TextHeight, DrawingStyles.DarkGray, TextAlign.Right);

        var top = area.Top + TitleHeight;
        var total = slice.Widths.Sum();
        sink.DrawRectangle(new Rect2D(x0, top, total, HeaderHeight), null, 0xFFE6E6E6);
        var x = x0;
        for (var c = 0; c < slice.Table.Headers.Count; c++)
        {
            sink.DrawText(Fit(slice.Table.Headers[c], slice.Widths[c]), new Point2D(x + 1, top + HeaderHeight / 2), TextHeight, textColor, TextAlign.Left, bold: true);
            x += slice.Widths[c];
        }
        var thick = new StrokeStyle(DrawingStyles.Black, 0.35);
        var thin = new StrokeStyle(0xFF9E9E9E, 0.13);
        var yRow = top + HeaderHeight;
        sink.DrawLine(new(x0, yRow), new(x0 + total, yRow), thick);
        for (var r = slice.Start; r < slice.Start + slice.Count; r++)
        {
            var row = slice.Table.Rows[r];
            x = x0;
            for (var c = 0; c < slice.Widths.Count && c < row.Count; c++)
            {
                sink.DrawText(Fit(row[c], slice.Widths[c]), new Point2D(x + 1, yRow + RowHeight / 2), TextHeight, textColor);
                x += slice.Widths[c];
            }
            yRow += RowHeight;
            sink.DrawLine(new(x0, yRow), new(x0 + total, yRow), thin);
        }
        x = x0;
        foreach (var w in slice.Widths.Take(slice.Widths.Count - 1))
        {
            x += w;
            sink.DrawLine(new(x, top), new(x, yRow), thin);
        }
        sink.DrawRectangle(new Rect2D(x0, top, total, yRow - top), thick);
    }

    /// <summary>Sütuna sığmayan metin sondan "…" ile kısalır (karakter genişliği tahmini).</summary>
    private static string Fit(string text, double width)
    {
        var max = (int)((width - 1.5) / (TextHeight * CharWidth));
        return text.Length <= max ? text : max <= 1 ? "…" : text[..(max - 1)].TrimEnd() + "…";
    }
}
