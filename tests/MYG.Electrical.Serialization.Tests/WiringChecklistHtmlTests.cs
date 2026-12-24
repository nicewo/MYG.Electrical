using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Teknisyen için telefon HTML'i: satır sayısı, HTML kaçırma, boş liste, çıktı dili.</summary>
public class WiringChecklistHtmlTests
{
    private static ReportTable Table(params string[][] rows) => new("Kablolama listesi",
        ["Kablo no", "Nereden", "Nereye", "Kesit", "Renk", "Boy (mm)", "Yüksük", "Demet"],
        rows.Select(r => (IReadOnlyList<string>)r).ToList());

    private static int Count(string html, string needle) => html.Split(needle).Length - 1;

    [Fact]
    public void One_row_element_per_wire_and_page_is_self_contained()
    {
        var html = WiringChecklistHtml.Build(Table(
            ["W1", "-Q1:2", "-K1:A1", "1,5", "BK", "420", "1,5 BK", "Plaka"],
            ["", "-K1:A2", "-X1:3 (2×)", "1,5*", "", "", "1,5 BK", "Yerleşmemiş"]), "Pano 1", "B", "P-100");
        Assert.Equal(2, Count(html, "class=\"row\""));
        Assert.Contains("data-label=\"W1\"", html);
        Assert.Contains("data-label=\"#2\"", html);
        Assert.Contains("Rev. B", html);
        Assert.Contains("localStorage", html);
        Assert.Contains("myg-wiring:P-100:B", html);
        Assert.DoesNotContain("http://", html);
        Assert.DoesNotContain("https://", html);
    }

    [Fact]
    public void Texts_are_html_escaped()
    {
        var html = WiringChecklistHtml.Build(Table(
            ["<b>1</b>", "-K<1>:A1", "-X&1:\"2\"", "1,5", "BK", "", "", "Plaka"]), "Pano <script>alert(1)</script>", "A\"", "id</script><x>");
        Assert.DoesNotContain("<b>1</b>", html);
        Assert.DoesNotContain("-K<1>", html);
        Assert.DoesNotContain("<script>alert(1)", html);
        Assert.Contains("&lt;b&gt;1&lt;/b&gt;", html);
        Assert.Contains("-K&lt;1&gt;:A1", html);
        Assert.Contains("-X&amp;1:&quot;2&quot;", html);
        // Proje kimliği betiğe JSON olarak girer; "</script>" betiği kapatamaz
        Assert.Equal(1, Count(html, "</script>"));
        Assert.Equal(1, Count(html, "<script>"));
    }

    [Fact]
    public void Empty_list_shows_message_and_zero_rows()
    {
        var html = WiringChecklistHtml.Build(Table(), "Pano", "A", "P");
        Assert.Equal(0, Count(html, "class=\"row\""));
        Assert.Contains("Listede kablo yok.", html);
        Assert.Contains("\"total\":0", html);
    }

    [Fact]
    public void English_output_uses_translated_headers_and_ui_texts()
    {
        var table = OutputText.Translate(Table(["W1", "-Q1:2", "-K1:A1", "1,5", "BK", "420", "1,5 BK", "Plaka"]), OutputLanguage.English);
        var html = WiringChecklistHtml.Build(table, "Panel", "A", "P", OutputLanguage.English);
        Assert.Contains("<html lang=\"en\">", html);
        Assert.Contains("Wiring list", html);
        Assert.DoesNotContain("Kablolama listesi", html);
        Assert.Contains("Remaining only", html);
        Assert.Contains("Group by device", html);
        Assert.Contains("Plate", html);
    }
}
