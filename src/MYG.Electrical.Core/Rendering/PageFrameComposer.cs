using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Rendering;

/// <summary>Sayfa çerçevesi, kolon numaraları ve anteti çizer.</summary>
public static class PageFrameComposer
{
    private const double LabelHeight = 1.8;
    private const double ValueHeight = 3.2;
    private const double CellPadding = 1.2;

    /// <summary>Sayfanın çerçevesi, kolon şeridi ve anteti (proje ayarındaki biçimle).</summary>
    public static void Compose(ProjectDocument doc, Page page, ISceneSink sink, ColorScheme? colors = null)
    {
        var index = doc.Pages.IndexOf(page);
        var number = index < 0 ? 1 : index + 1;
        if (colors is not null && !ReferenceEquals(colors, ColorScheme.Monochrome))
        {
            sink = new FrameColorSink(sink, colors);
        }
        if (doc.Settings.Frame == FrameStyle.Eplan)
        {
            EplanFrame.Compose(doc, page, number, sink);
            return;
        }
        ComposeClassic(doc.Project, page, number, doc.Pages.Count, sink, OutputText.Of(doc));
    }

    private static void ComposeClassic(ProjectInfo info, Page page, int pageNumber, int pageCount, ISceneSink sink, OutputLanguage lang)
    {
        var frame = PageLayout.Frame(page, FrameStyle.Classic);
        sink.DrawRectangle(frame, DrawingStyles.Frame);

        // Kapak içeriği sayfanın kendi nesneleridir (tasarlanabilir kapak, şablon); kolon şeridi yalnız şemada
        if (page.Type != PageType.Cover)
        {
            ComposeColumns(frame, sink);
        }
        ComposeTitleBlock(info, page, pageNumber, pageCount, sink, lang);
    }

    private static void ComposeColumns(Rect2D frame, ISceneSink sink)
    {
        var strip = new Rect2D(frame.Left, frame.Top, frame.Width, PageLayout.ColumnStripHeight);
        sink.DrawLine(new(strip.Left, strip.Bottom), new(strip.Right, strip.Bottom), DrawingStyles.Thin);
        var w = strip.Width / PageLayout.ColumnCount;
        for (var i = 0; i < PageLayout.ColumnCount; i++)
        {
            var x = strip.Left + i * w;
            if (i > 0)
            {
                sink.DrawLine(new(x, strip.Top), new(x, strip.Bottom), DrawingStyles.Thin);
            }
            sink.DrawText(i.ToString(CultureInfo.InvariantCulture), new(x + w / 2, strip.Center.Y), LabelHeight + 0.6, DrawingStyles.DarkGray, TextAlign.Center);
        }
    }

    private static void ComposeTitleBlock(ProjectInfo info, Page page, int pageNumber, int pageCount, ISceneSink sink, OutputLanguage lang)
    {
        var tb = PageLayout.TitleBlock(page, FrameStyle.Classic);
        sink.DrawRectangle(tb, DrawingStyles.Frame);

        string F(string key) => TitleBlockFields.Resolve(info, page, key);
        var pageText = string.Create(CultureInfo.InvariantCulture, $"{pageNumber} / {pageCount}");

        // (ağırlık, üst hücre, alt hücre) — alt hücre null ise tek satırlık büyük hücre
        (double Weight, (string Label, string Value) Top, (string Label, string Value)? Bottom)[] columns =
        [
            (3.0, (OutputText.T(lang, "Firma"), F(TitleBlockFields.Company)), null),
            (4.0, (OutputText.T(lang, "Proje"), F(TitleBlockFields.Project)), (OutputText.T(lang, "Makine"), F(TitleBlockFields.Machine))),
            (5.0, (OutputText.T(lang, "Sayfa Başlığı"), F(TitleBlockFields.PageTitle)), null),
            (3.0, (OutputText.T(lang, "Müşteri"), F(TitleBlockFields.Customer)), (OutputText.T(lang, "Proje No"), F(TitleBlockFields.ProjectNumber))),
            (3.0, (OutputText.T(lang, "Düzenleyen"), F(TitleBlockFields.PreparedBy)), (OutputText.T(lang, "Kontrol"), F(TitleBlockFields.CheckedBy))),
            (2.2, (OutputText.T(lang, "Tarih"), F(TitleBlockFields.Date)), (OutputText.T(lang, "Rev."), page.RevisionMark.Length > 0 ? page.RevisionMark : F(TitleBlockFields.Revision))),
            (1.6, (OutputText.T(lang, "Sayfa"), pageText), null),
        ];

        var totalWeight = columns.Sum(c => c.Weight);
        var x = tb.Left;
        foreach (var (weight, top, bottom) in columns)
        {
            var w = tb.Width * weight / totalWeight;
            if (x > tb.Left)
            {
                sink.DrawLine(new(x, tb.Top), new(x, tb.Bottom), DrawingStyles.Thin);
            }
            if (bottom is { } b)
            {
                var half = tb.Height / 2;
                sink.DrawLine(new(x, tb.Top + half), new(x + w, tb.Top + half), DrawingStyles.Thin);
                Cell(new Rect2D(x, tb.Top, w, half), top, ValueHeight, sink);
                Cell(new Rect2D(x, tb.Top + half, w, half), b, ValueHeight, sink);
            }
            else
            {
                Cell(new Rect2D(x, tb.Top, w, tb.Height), top, ValueHeight * 1.4, sink);
            }
            x += w;
        }
    }

    private static void Cell(Rect2D r, (string Label, string Value) field, double valueHeight, ISceneSink sink)
    {
        sink.DrawText(field.Label, new(r.Left + CellPadding, r.Top + CellPadding + LabelHeight / 2), LabelHeight, DrawingStyles.MidGray);
        var maxChars = Math.Max(1, (int)((r.Width - 2 * CellPadding) / (valueHeight * Geometry.GeometryConstants.AverageCharWidthRatio)));
        var value = field.Value.Length > maxChars ? field.Value[..maxChars] : field.Value;
        sink.DrawText(value, new(r.Left + CellPadding, r.Top + (r.Height + LabelHeight) / 2 + CellPadding / 2), valueHeight, DrawingStyles.Black);
    }
}
