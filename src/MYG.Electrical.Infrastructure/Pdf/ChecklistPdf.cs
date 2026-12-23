using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace MYG.Electrical.Infrastructure.Pdf;

/// <summary>
/// Sahada elle doldurulan kontrol listesi PDF'i (A4 yatay): her satırın başında işaret kutusu, sonda not alanı,
/// başlıkta proje bilgisi, her sayfada sütun başlıkları ve sayfa numarası, sonda yedekler ve imza alanı.
/// İlk kullanım devreye alma G/Ç testi; tablo genel olduğu için başka kontrol listelerinde de kullanılabilir.
/// </summary>
public static class ChecklistPdf
{
    private const double PageW = 297, PageH = 210, Margin = 10, RowH = 7.5, HeaderH = 7, FontSize = 2.9;

    /// <summary>Sütun genişlikleri (mm), <see cref="Core.Plc.PlcChannels.TestHeaders"/> sırasıyla. Toplam 277.</summary>
    private static readonly double[] Widths = [12, 16, 16, 13, 66, 45, 14, 55, 40];

    public static void Write(ReportTable table, ProjectInfo project, string title, IReadOnlyList<(string Device, string Addresses)> spares, Stream output,
        OutputLanguage lang = OutputLanguage.Turkish)
    {
        string L(string turkish) => OutputText.T(lang, turkish);
        table = OutputText.Translate(table, lang);
        title = L(title);
        PdfFontResolver.EnsureInstalled();
        using var pdf = new PdfDocument();
        pdf.Info.Title = $"{project.Name} — {title}";
        pdf.Info.Creator = "MYG Electrical";
        var family = PdfFontResolver.FamilyFor(Core.Pages.TextSettings.DefaultFontFamily);
        var font = new XFont(family, FontSize, XFontStyleEx.Regular);
        var bold = new XFont(family, FontSize, XFontStyleEx.Bold);
        var big = new XFont(family, 5, XFontStyleEx.Bold);
        var pen = new XPen(XColors.Black, 0.2);
        var thin = new XPen(XColors.Gray, 0.1);

        const double top = Margin + 22;
        var perPage = (int)((PageH - top - HeaderH - Margin - 8) / RowH);
        var tail = 12 + (spares.Count == 0 ? 0 : 5 + spares.Count * 4.5); // yedekler + imza
        var pageCount = Math.Max(1, (int)Math.Ceiling(table.Rows.Count / (double)perPage));
        if (table.Rows.Count - (pageCount - 1) * perPage > perPage - tail / RowH)
        {
            pageCount++;
        }

        var row = 0;
        for (var p = 0; p < pageCount; p++)
        {
            var page = pdf.AddPage();
            page.Width = XUnit.FromMillimeter(PageW);
            page.Height = XUnit.FromMillimeter(PageH);
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.ScaleTransform(XUnit.FromMillimeter(1).Point);

            // Başlık
            gfx.DrawString(title, big, XBrushes.Black, new XPoint(Margin, Margin + 5));
            var info = string.Join("   ·   ", new[]
            {
                project.Name, project.MachineName, project.Customer.Length > 0 ? $"{L("Müşteri")}: {project.Customer}" : "",
                project.ProjectNumber.Length > 0 ? $"No: {project.ProjectNumber}" : "", $"Rev. {project.Revision}",
            }.Where(s => s.Length > 0).Distinct());
            gfx.DrawString(info, font, XBrushes.Black, new XPoint(Margin, Margin + 11));
            gfx.DrawString($"{L("Test eden")}: ______________________     {L("Tarih")}: ____ / ____ / ________", font, XBrushes.Black, new XPoint(Margin, Margin + 17));
            gfx.DrawString($"{L("Sayfa")} {p + 1} / {pageCount}", font, XBrushes.Black, new XPoint(PageW - Margin, Margin + 5), XStringFormats.BaseLineRight);

            // Sütun başlıkları
            var y = top;
            gfx.DrawRectangle(new XSolidBrush(XColor.FromGrayScale(0.88)), Margin, y, Widths.Sum(), HeaderH);
            var x = Margin;
            for (var c = 0; c < table.Headers.Count && c < Widths.Length; c++)
            {
                gfx.DrawString(table.Headers[c], bold, XBrushes.Black, new XPoint(x + 1.2, y + HeaderH / 2 + 1), XStringFormats.BaseLineLeft);
                x += Widths[c];
            }
            gfx.DrawRectangle(pen, Margin, y, Widths.Sum(), HeaderH);
            y += HeaderH;

            var end = Math.Min(table.Rows.Count, row + perPage);
            string? lastDevice = p == 0 ? null : table.Rows[row - 1][1];
            for (; row < end; row++)
            {
                var cells = table.Rows[row];
                // Cihaz değişince kalın ayırıcı çizgi
                if (lastDevice is not null && cells[1] != lastDevice)
                {
                    gfx.DrawLine(new XPen(XColors.Black, 0.45), Margin, y, Margin + Widths.Sum(), y);
                }
                lastDevice = cells[1];
                x = Margin;
                // İşaret kutusu
                gfx.DrawRectangle(pen, x + (Widths[0] - 4.5) / 2, y + (RowH - 4.5) / 2, 4.5, 4.5);
                x += Widths[0];
                for (var c = 1; c < cells.Count && c < Widths.Length; c++)
                {
                    var text = Fit(gfx, cells[c], c == 2 ? bold : font, Widths[c] - 2.4);
                    gfx.DrawString(text, c == 2 ? bold : font, XBrushes.Black, new XPoint(x + 1.2, y + RowH / 2 + 1), XStringFormats.BaseLineLeft);
                    x += Widths[c];
                }
                y += RowH;
                gfx.DrawLine(thin, Margin, y, Margin + Widths.Sum(), y);
            }
            // Dikey ızgara
            x = Margin;
            foreach (var w in Widths)
            {
                gfx.DrawLine(thin, x, top, x, y);
                x += w;
            }
            gfx.DrawLine(thin, x, top, x, y);
            gfx.DrawRectangle(pen, Margin, top, Widths.Sum(), y - top);

            if (p == pageCount - 1)
            {
                y += 6;
                if (spares.Count > 0)
                {
                    gfx.DrawString(L("Yedek (boş) kanallar — kablo bağlı olmamalı:"), bold, XBrushes.Black, new XPoint(Margin, y));
                    foreach (var (device, addresses) in spares)
                    {
                        y += 4.5;
                        gfx.DrawString(Fit(gfx, $"{device}: {addresses}", font, Widths.Sum()), font, XBrushes.Black, new XPoint(Margin + 3, y));
                    }
                    y += 7;
                }
                // Sonuç: işaret kutuları çizilir (yazı tipinde ☐ olmayabilir)
                var sx = Margin;
                void Put(string text)
                {
                    gfx.DrawString(text, font, XBrushes.Black, new XPoint(sx, y));
                    sx += gfx.MeasureString(text, font).Width + 2;
                }
                void Box()
                {
                    gfx.DrawRectangle(pen, sx, y - 3.2, 3.6, 3.6);
                    sx += 5;
                }
                Put($"{L("Toplam")} {table.Rows.Count} {L("kanal")}.     {L("Sonuç")}:");
                Box();
                Put(L("Tümü tamam") + "   ");
                Box();
                Put($"{L("Eksik var (Not sütununa bakın)")}          {L("İmza")}: ______________________");
            }
            gfx.DrawString("MYG Electrical", font, XBrushes.Gray, new XPoint(PageW - Margin, PageH - Margin + 4), XStringFormats.BaseLineRight);
        }
        pdf.Save(output);
    }

    /// <summary>Sığmayan yazı sondan kısaltılır ("…").</summary>
    private static string Fit(XGraphics gfx, string text, XFont font, double width)
    {
        if (gfx.MeasureString(text, font).Width <= width)
        {
            return text;
        }
        var lo = 0;
        var hi = text.Length;
        while (lo < hi)
        {
            var mid = (lo + hi + 1) / 2;
            if (gfx.MeasureString(text[..mid] + "…", font).Width <= width)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return text[..lo].TrimEnd() + "…";
    }
}
