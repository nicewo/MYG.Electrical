using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Rendering;

/// <summary>
/// EPLAN çıktısı gibi sayfa çerçevesi: tam genişlik 0–9 kolon şeridi, 4 satırlık 14 mm antet ve köşelerde önceki /
/// sonraki sayfa numarası. Hücre konumları EPLAN A4 çıktısından (297 mm) ölçüldü, sayfa genişliğine orantılanır.
/// Her şey siyah, ince çizgi — siyah-beyaz baskıda EPLAN çıktısından ayırt edilmez.
/// </summary>
internal static class EplanFrame
{
    private const double LabelHeight = 1.6;
    private const double ValueHeight = 1.8;
    private const double BigHeight = 2.5;
    private const double Pad = 0.8;
    private const double RefWidth = 297.0;

    // Ölçülen hücre sınırları (A4, mm): revizyon 3 sütun | tarih etiket/değer | proje açıklaması (alt satırda
    // Değiştirildi / Şununla değiştirildi) | firma | sayfa açıklaması | proje no (alt yarıda sağda) | = + Sayfa
    private static readonly double[] X = [0, 14, 28.2, 42.4, 50.8, 70.6, 100.3, 130.2, 162.5, 212.1, 233.7, 261.6, 297];

    private static readonly StrokeStyle Line = DrawingStyles.Thin;

    public static void Compose(ProjectDocument doc, Page page, int pageNumber, ISceneSink sink)
    {
        var frame = PageLayout.Frame(page, FrameStyle.Eplan);
        sink.DrawRectangle(frame, Line);
        ComposeColumns(frame, sink);
        var tb = PageLayout.TitleBlock(page, FrameStyle.Eplan);
        ComposeTitleBlock(doc, page, pageNumber, tb, sink);

        // Önceki / sonraki sayfa numarası antetin hemen üstünde, köşelerde
        var y = tb.Top - 1.6;
        if (pageNumber > 1)
        {
            sink.DrawText(Num(pageNumber - 1), new(frame.Left + 0.8, y), 2.2, DrawingStyles.Black);
        }
        if (pageNumber < doc.Pages.Count)
        {
            sink.DrawText(Num(pageNumber + 1), new(frame.Right - 0.8, y), 2.2, DrawingStyles.Black, TextAlign.Right);
        }
    }

    private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

    private static void ComposeColumns(Rect2D frame, ISceneSink sink)
    {
        var h = PageLayout.EplanColumnStripHeight;
        sink.DrawLine(new(frame.Left, frame.Top + h), new(frame.Right, frame.Top + h), Line);
        var w = frame.Width / PageLayout.ColumnCount;
        for (var i = 0; i < PageLayout.ColumnCount; i++)
        {
            var x = frame.Left + i * w;
            if (i > 0)
            {
                sink.DrawLine(new(x, frame.Top), new(x, frame.Top + h), Line);
            }
            sink.DrawText(Num(i), new(x + w / 2, frame.Top + h / 2), LabelHeight, DrawingStyles.Black, TextAlign.Center);
        }
    }

    private static void ComposeTitleBlock(ProjectDocument doc, Page page, int pageNumber, Rect2D tb, ISceneSink sink)
    {
        var info = doc.Project;
        string L(string turkish) => OutputText.T(doc, turkish);
        string F(string key) => TitleBlockFields.Resolve(info, page, key);
        var k = tb.Width / RefWidth;
        double Xs(int i) => tb.Left + X[i] * k;
        var row = tb.Height / 4;
        double Y(int r) => tb.Top + r * row;
        void H(int from, int to, int r) => sink.DrawLine(new(Xs(from), Y(r)), new(Xs(to), Y(r)), Line);
        void V(int i, int r0 = 0, int r1 = 4) => sink.DrawLine(new(Xs(i), Y(r0)), new(Xs(i), Y(r1)), Line);
        // Dar sayfada (A4 dikey rapor sayfası) yazılar biraz küçülür ve her yazı kendi hücresine sığdırılır
        var ts = Math.Clamp(k, 0.8, 1.0);
        var edges = X.Select(v => tb.Left + v * k).Append(tb.Right).Distinct().Order().ToList();
        void T(string text, double x, int r, double height = ValueHeight, TextAlign align = TextAlign.Left)
        {
            var h = height * ts;
            var cell = align == TextAlign.Right
                ? x - edges.Where(e => e < x - 0.1).DefaultIfEmpty(tb.Left).Max()
                : edges.Where(e => e > x + 0.1).DefaultIfEmpty(tb.Right).Min() - x;
            var max = k >= 1 ? (align == TextAlign.Right ? 60 : 200) : Math.Max(2, cell - Pad + 1.5);
            sink.DrawText(Fit(text, h, max), new(x, Y(r) + row / 2), h, DrawingStyles.Black, align);
        }

        sink.DrawRectangle(tb, Line);

        // Revizyon tablosu: 3 boş/dolu satır + başlık satırı
        for (var i = 1; i <= 3; i++)
        {
            V(i);
        }
        for (var r = 1; r <= 3; r++)
        {
            H(0, 3, r);
        }
        var revisions = info.Revisions.TakeLast(3).ToList();
        for (var r = 0; r < revisions.Count; r++)
        {
            T(revisions[r].Change, Xs(0) + Pad, r, LabelHeight);
            T(revisions[r].Date, Xs(1) + Pad, r, LabelHeight);
            T(revisions[r].Name, Xs(2) + Pad, r, LabelHeight);
        }
        T(L("Değişiklik"), Xs(0) + Pad, 3, LabelHeight);
        T(L("Tarih"), Xs(1) + Pad, 3, LabelHeight);
        T(L("İsim"), Xs(2) + Pad, 3, LabelHeight);

        // Tarih / Düzenleyen / Kontrol eden / Orijin
        V(4);
        V(5);
        for (var r = 1; r <= 3; r++)
        {
            H(3, 5, r);
        }
        (string Label, string Value)[] people =
        [
            (L("Tarih"), F(TitleBlockFields.Date)), (L("Düzenleyen"), F(TitleBlockFields.PreparedBy)),
            (L("Kontrol eden"), F(TitleBlockFields.CheckedBy)), (L("Orijin"), F(TitleBlockFields.Origin)),
        ];
        for (var r = 0; r < people.Length; r++)
        {
            T(people[r].Label, Xs(3) + Pad, r, LabelHeight);
            T(people[r].Value, Xs(4) + Pad, r, LabelHeight);
        }

        // Proje açıklaması (yoksa proje adı); alt satırda Değiştirildi / Şununla değiştirildi
        H(5, 7, 3);
        V(6, 3, 4);
        var description = F(TitleBlockFields.Description);
        T(description.Length > 0 ? description : F(TitleBlockFields.Project), Xs(5) + Pad, 2, BigHeight);
        // Sayfanın son değiştiği revizyon (revizyon izleme damgası)
        T(page.RevisionMark.Length > 0 ? $"{L("Değiştirildi")}: Rev. {page.RevisionMark}" : L("Değiştirildi"), Xs(5) + Pad, 3, LabelHeight);
        T(L("Şununla değiştirildi"), Xs(6) + Pad, 3, LabelHeight);

        // Firma (iki satıra bölünür), sayfa açıklaması
        V(7);
        V(8);
        var company = SplitTwo(F(TitleBlockFields.Company), (X[8] - X[7]) * k - 2 * Pad, BigHeight * ts);
        T(company.First, Xs(7) + Pad, 0, BigHeight);
        T(company.Second, Xs(7) + Pad, 1, BigHeight);
        T(page.Name, Xs(8) + Pad, 0, BigHeight);

        // Proje no: alt yarının sağında; üst yarıda makine adı (EPLAN'da boş hücre)
        V(9);
        H(9, 11, 2);
        V(10, 2, 4);
        T(F(TitleBlockFields.Machine) is var machine && machine != F(TitleBlockFields.Project) ? machine : string.Empty, Xs(9) + Pad, 0, LabelHeight);
        T(F(TitleBlockFields.ProjectNumber), Xs(10) + Pad, 2, LabelHeight);

        // = / + / Sayfa n / Sayfa n / toplam
        V(11);
        for (var r = 1; r <= 3; r++)
        {
            H(11, 12, r);
        }
        var right = Xs(12) - Pad;
        T("=", Xs(11) + Pad, 0, LabelHeight);
        T(F(TitleBlockFields.Plant), Xs(11) + Pad + 3, 0, LabelHeight);
        T("+", Xs(11) + Pad, 1, LabelHeight);
        T(F(TitleBlockFields.Location), Xs(11) + Pad + 3, 1, LabelHeight);
        var sayfaX = k < 1 ? Xs(11) + Pad : Xs(11) + Pad + (X[12] - X[11]) * k * 0.65;
        T(L("Sayfa"), sayfaX, 2, LabelHeight);
        T(Num(pageNumber), right, 2, LabelHeight, TextAlign.Right);
        T(L("Sayfa"), sayfaX, 3, LabelHeight);
        T($"{pageNumber} / {doc.Pages.Count}", right, 3, LabelHeight, TextAlign.Right);
    }

    /// <summary>Hücreye sığmayanı keser (yaklaşık karakter genişliğiyle).</summary>
    private static string Fit(string text, double height, double maxWidth)
    {
        var max = Math.Max(1, (int)(maxWidth / (height * GeometryConstants.AverageCharWidthRatio)));
        return text.Length > max ? text[..max] : text;
    }

    /// <summary>Firma unvanını hücre genişliğine göre iki satıra böler (kelime sınırından).</summary>
    private static (string First, string Second) SplitTwo(string text, double width, double height)
    {
        var perLine = Math.Max(4, (int)(width / (height * GeometryConstants.AverageCharWidthRatio)));
        if (text.Length <= perLine)
        {
            return (text, string.Empty);
        }
        var cut = text.LastIndexOf(' ', Math.Min(perLine, text.Length - 1));
        return cut <= 0 ? (text[..perLine], text[perLine..].Trim()) : (text[..cut], text[(cut + 1)..].Trim());
    }
}
