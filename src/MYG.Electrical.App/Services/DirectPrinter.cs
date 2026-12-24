using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Printing;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Drawing;
using Page = MYG.Electrical.Core.Pages.Page;
using PageOrientation = MYG.Electrical.Core.Pages.PageOrientation;

namespace MYG.Electrical.App.Services;

/// <summary>
/// Doğrudan yazdırma: her sayfa PDF dışa aktarmayla aynı sahne yolundan (çerçeve + teller + nesneler, baskı seçenekleri)
/// WPF vektörel çizimiyle basılır. Grid, seçim ve ekran yardımcıları çizilmez. Ölçek hesabı <see cref="PrintLayout"/>'tadır.
/// Gerçek yazıcıda denenmedi (donanımda doğrulanmadı).
/// </summary>
public static class DirectPrinter
{
    private const double DipPerMm = 96.0 / 25.4;

    /// <summary>Yazdırma penceresini gösterir ve yazdırır.</summary>
    /// <returns>Kullanıcıya gösterilecek özet (ör. küçültme bilgisi); iptalde null.</returns>
    public static string? Print(ProjectDocument document, ISymbolCatalog catalog, ProjectNetwork network, int activePageIndex,
        ColorScheme colors, Window? owner)
    {
        var count = document.Pages.Count;
        if (count == 0)
        {
            return null;
        }
        var dialog = new PrintDialog
        {
            UserPageRangeEnabled = true,
            CurrentPageEnabled = true,
            MinPage = 1,
            MaxPage = (uint)count,
            PageRange = new PageRange(1, count),
        };
        if (dialog.ShowDialog() != true)
        {
            return null;
        }
        var indices = dialog.PageRangeSelection switch
        {
            PageRangeSelection.CurrentPage => [activePageIndex],
            PageRangeSelection.UserPages => PrintPageRange.FromRange(dialog.PageRange.PageFrom, dialog.PageRange.PageTo, count) ?? [],
            _ => Enumerable.Range(0, count).ToList(),
        };
        if (indices.Count == 0)
        {
            throw new InvalidOperationException("Yazdırılacak sayfa yok.");
        }

        var paper = PaperArea(dialog);
        var fixedDoc = new FixedDocument();
        var notes = new List<string>();
        foreach (var index in indices)
        {
            var page = document.Pages[index];
            var placement = PrintLayout.Place(page.Width, page.Height, paper.Short, paper.Long);
            var sheetW = placement.Landscape ? paper.PaperLong : paper.PaperShort;
            var sheetH = placement.Landscape ? paper.PaperShort : paper.PaperLong;
            var areaW = placement.Landscape ? paper.Long : paper.Short;
            var areaH = placement.Landscape ? paper.Short : paper.Long;
            var marginX = (sheetW - areaW) / 2;
            var marginY = (sheetH - areaH) / 2;

            var visual = new PagePrintElement(document, catalog, network, page, colors, placement, marginX, marginY)
            {
                Width = sheetW * DipPerMm,
                Height = sheetH * DipPerMm,
            };
            var fixedPage = new FixedPage { Width = sheetW * DipPerMm, Height = sheetH * DipPerMm };
            fixedPage.Children.Add(visual);
            var content = new PageContent();
            ((System.Windows.Markup.IAddChild)content).AddChild(fixedPage);
            fixedDoc.Pages.Add(content);

            if (placement.Describe($"{FormatName(page)} sayfa", paper.Name) is { } note)
            {
                notes.Add($"{index + 1}. sayfa: {note}");
            }
        }
        dialog.PrintDocument(fixedDoc.DocumentPaginator, $"MYG Electrical - {document.Project.Name}");
        return notes.Count == 0
            ? $"{indices.Count} sayfa yazıcıya gönderildi."
            : $"{indices.Count} sayfa yazıcıya gönderildi.\n\n• " + string.Join("\n• ", notes);
    }

    private static string FormatName(Page page)
    {
        foreach (var f in Enum.GetValues<PageFormat>())
        {
            var (w, h) = PageSizes.Get(f, page.Orientation);
            if (Math.Abs(w - page.Width) < 1 && Math.Abs(h - page.Height) < 1)
            {
                return f.ToString();
            }
        }
        return "Özel boyutlu";
    }

    /// <summary>Kağıt ve yazdırılabilir alan ölçüleri (mm, dikey yönde kısa/uzun kenar).</summary>
    private readonly record struct PaperInfo(string Name, double PaperShort, double PaperLong, double Short, double Long);

    private static PaperInfo PaperArea(PrintDialog dialog)
    {
        double paperW = 210, paperH = 297;
        string name = "A4";
        var ticket = dialog.PrintTicket;
        if (ticket.PageMediaSize is { Width: { } w, Height: { } h })
        {
            paperW = w / DipPerMm;
            paperH = h / DipPerMm;
            name = DescribePaper(paperW, paperH, ticket.PageMediaSize.PageMediaSizeName);
        }
        var areaW = paperW;
        var areaH = paperH;
        try
        {
            var caps = dialog.PrintQueue?.GetPrintCapabilities(ticket);
            if (caps?.PageImageableArea is { } a && a.ExtentWidth > 0 && a.ExtentHeight > 0)
            {
                areaW = a.ExtentWidth / DipPerMm;
                areaH = a.ExtentHeight / DipPerMm;
            }
        }
        catch (Exception ex) when (ex is PrintQueueException or InvalidOperationException)
        {
            // Yazıcı yeteneği okunamadı: tüm kağıt alanı varsay
        }
        return new PaperInfo(name, Math.Min(paperW, paperH), Math.Max(paperW, paperH),
            Math.Min(areaW, areaH), Math.Max(areaW, areaH));
    }

    private static string DescribePaper(double w, double h, PageMediaSizeName? mediaName)
    {
        var s = Math.Min(w, h);
        var l = Math.Max(w, h);
        foreach (var f in Enum.GetValues<PageFormat>())
        {
            var (fw, fh) = PageSizes.Get(f, PageOrientation.Portrait);
            if (Math.Abs(fw - s) < 3 && Math.Abs(fh - l) < 3)
            {
                return f.ToString();
            }
        }
        return mediaName is { } n && n != PageMediaSizeName.Unknown ? n.ToString() : $"{s:0}×{l:0} mm kağıt";
    }

    /// <summary>Tek sayfayı vektörel çizen öğe; ekran yardımcıları (grid, seçim, bağlantı noktaları) yoktur.</summary>
    private sealed class PagePrintElement(ProjectDocument document, ISymbolCatalog catalog, ProjectNetwork network, Page page,
        ColorScheme colors, PrintPlacement placement, double marginX, double marginY) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            // mm → DIP, sonra yazdırılabilir alan kayması ve sayfa ölçeği
            dc.PushTransform(new ScaleTransform(DipPerMm, DipPerMm));
            dc.PushTransform(new TranslateTransform(marginX + placement.OffsetX, marginY + placement.OffsetY));
            dc.PushTransform(new ScaleTransform(placement.Scale, placement.Scale));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, page.Width, page.Height)));

            var sink = new WpfSceneSink(dc, document.Settings.Text.FontFamily);
            var composer = new SceneComposer(catalog, document.FindResource)
            {
                Network = network,
                Colors = colors,
                Document = document,
                PanelScale = page.PanelScale,
            };
            PageFrameComposer.Compose(document, page, sink, colors);
            if (network.Wires.TryGetValue(page, out var wires))
            {
                composer.ComposeWires(page, wires, sink);
            }
            composer.ComposeObjects(page.Objects, sink, SceneComposerOptions.Print);

            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
    }
}
