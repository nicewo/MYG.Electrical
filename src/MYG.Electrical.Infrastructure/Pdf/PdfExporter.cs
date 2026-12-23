using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Serilog;

namespace MYG.Electrical.Infrastructure.Pdf;

/// <summary>
/// Projeyi vektörel PDF'e aktarır. Ekran görüntüsü kullanılmaz; aynı <see cref="SceneComposer"/>
/// kompozisyonu PDF hedefine ayrı bir renderer (<see cref="PdfSceneSink"/>) ile çizilir.
/// </summary>
public sealed class PdfExporter(ISymbolCatalog catalog, ILogger logger)
{
    private readonly AutoWireEngine _wireEngine = new();

    /// <returns>Kullanıcıya gösterilecek uyarılar (ör. sayfa dışına taşan nesneler).</returns>
    public IReadOnlyList<string> Export(ProjectDocument document, string path, PdfExportOptions? options = null)
    {
        using var stream = File.Create(path);
        var warnings = Export(document, stream, options);
        logger.Information("PDF oluşturuldu: {Path} ({Warnings} uyarı)", path, warnings.Count);
        return warnings;
    }

    /// <returns>Kullanıcıya gösterilecek uyarılar (ör. sayfa dışına taşan nesneler).</returns>
    public IReadOnlyList<string> Export(ProjectDocument document, Stream output, PdfExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new PdfExportOptions();
        PdfFontResolver.EnsureInstalled();

        var indices = options.PageIndices ?? Enumerable.Range(0, document.Pages.Count).ToList();
        if (indices.Count == 0)
        {
            throw new InvalidOperationException("Dışa aktarılacak sayfa yok.");
        }
        if (indices.Any(i => i < 0 || i >= document.Pages.Count))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Geçersiz sayfa numarası.");
        }
        var warnings = new List<string>();

        var network = Core.Network.ProjectNetwork.Build(document, catalog, _wireEngine);
        var composer = new SceneComposer(catalog, document.FindResource) { Network = network, Colors = options.Colors, Document = document };
        using var pdf = new PdfDocument();
        pdf.Info.Title = document.Project.Name;
        pdf.Info.Author = document.Project.PreparedBy;
        pdf.Info.Subject = document.Project.MachineName;
        pdf.Info.Creator = "MYG Electrical";

        var links = new List<(PdfPage Page, List<(XRect Rect, int TargetPage)> Links)>();
        foreach (var index in indices)
        {
            var page = document.Pages[index];
            var outside = page.Objects.Count(o => !page.Bounds.Contains(ObjectBounds.Get(o, catalog)));
            if (outside > 0)
            {
                warnings.Add($"{index + 1}. sayfa '{page.Name}': {outside} nesne sayfa sınırının dışına taşıyor, PDF'te kesilecek.");
            }
            var (paperW, paperH) = options.TargetFormat is { } fmt
                ? PageSizes.Get(fmt, page.Orientation)
                : (page.Width, page.Height);
            var scale = Math.Min(paperW / page.Width, paperH / page.Height);

            var pdfPage = pdf.AddPage();
            pdfPage.Width = XUnit.FromMillimeter(paperW);
            pdfPage.Height = XUnit.FromMillimeter(paperH);
            // Yer imi: PDF okuyucunun kenar çubuğunda sayfa listesi (sahada tablette hızlı gezinme)
            pdf.Outlines.Add(BookmarkTitle(index, page), pdfPage, opened: false);

            using var gfx = XGraphics.FromPdfPage(pdfPage);
            gfx.ScaleTransform(GeometryConstants.PointPerMm);
            gfx.TranslateTransform((paperW - page.Width * scale) / 2, (paperH - page.Height * scale) / 2);
            gfx.ScaleTransform(scale);

            var sink = new PdfSceneSink(gfx, logger, document.Settings.Text.FontFamily);
            PageFrameComposer.Compose(document, page, sink, options.Colors);
            composer.ComposeWires(page, network.Wires[page], sink);
            composer.PanelScale = page.PanelScale;
            composer.ComposeObjects(page.Objects, sink, SceneComposerOptions.Print);
            links.Add((pdfPage, sink.Links));
        }

        // Çapraz referans bağlantıları: hedef sayfa dışa aktarılan sayfalar arasındaysa tıklanabilir
        var pdfNumber = indices.Select((docIndex, i) => (docIndex, i)).ToDictionary(x => x.docIndex + 1, x => x.i + 1);
        foreach (var (pdfPage, pageLinks) in links)
        {
            var heightPt = pdfPage.Height.Point;
            foreach (var (rect, target) in pageLinks)
            {
                if (pdfNumber.TryGetValue(target, out var number))
                {
                    // PDF koordinatı: köken sol alt
                    pdfPage.AddDocumentLink(new PdfRectangle(new XPoint(rect.Left, heightPt - rect.Bottom), new XPoint(rect.Right, heightPt - rect.Top)), number);
                }
            }
        }

        if (indices.Count > 1)
        {
            pdf.PageMode = PdfPageMode.UseOutlines;
        }
        pdf.Save(output);
        return warnings;
    }

    /// <summary>Yer imi başlığı: "3 — Motorlar" (sayfa numarası proje sırası).</summary>
    public static string BookmarkTitle(int index, Page page) =>
        string.IsNullOrWhiteSpace(page.Name) ? $"{index + 1}" : $"{index + 1} — {page.Name.Trim()}";
}
