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
        // Dar sayfada (A4 dikey rapor sayfası) yazılar biraz küçülür
        var ts = Math.Clamp(k, 0.8, 1.0);

        // Tek satırlık hücre (from..to sütunları): sığmayan yazı küçülür, yine sığmazsa "…" ile kesilir
        void T(string text, int from, int to, int r, double height = LabelHeight, TextAlign align = TextAlign.Left, double? at = null)
        {
            var x = at ?? (align == TextAlign.Right ? Xs(to) - Pad : Xs(from) + Pad);
            var width = align == TextAlign.Right ? x - Xs(from) - Pad : Xs(to) - x - Pad;
            var (lines, h, _) = Layout(text, height * ts, width, 1);
            if (lines.Count > 0)
            {
                sink.DrawText(lines[0], new(x, Y(r) + row / 2), h, DrawingStyles.Black, align);
            }
        }

        // Çok satırlı hücre (r0..r1 satırları): kelime sınırından alt satıra iner; alta yaslıysa yukarı doğru uzar
        void W(string text, int from, int to, int r0, int r1, double height, bool bottom = false)
        {
            var width = (X[to] - X[from]) * k - 2 * Pad;
            var (lines, h, scale) = Layout(text, height * ts, width, r1 - r0 + 1);
            var pitch = row * scale;
            var top = bottom ? Y(r1 + 1) - lines.Count * pitch : Y(r0);
            for (var i = 0; i < lines.Count; i++)
            {
                sink.DrawText(lines[i], new(Xs(from) + Pad, top + i * pitch + pitch / 2), h, DrawingStyles.Black);
            }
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
            T(revisions[r].Change, 0, 1, r);
            T(revisions[r].Date, 1, 2, r);
            T(revisions[r].Name, 2, 3, r);
        }
        T(L("Değişiklik"), 0, 1, 3);
        T(L("Tarih"), 1, 2, 3);
        T(L("İsim"), 2, 3, 3);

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
            T(people[r].Label, 3, 4, r);
            T(people[r].Value, 4, 5, r);
        }

        // Proje açıklaması (yoksa proje adı); alt satırda Değiştirildi / Şununla değiştirildi
        H(5, 7, 3);
        V(6, 3, 4);
        var description = F(TitleBlockFields.Description);
        W(description.Length > 0 ? description : F(TitleBlockFields.Project), 5, 7, 0, 2, BigHeight, bottom: true);
        // Sayfanın son değiştiği revizyon (revizyon izleme damgası)
        T(page.RevisionMark.Length > 0 ? $"{L("Değiştirildi")}: Rev. {page.RevisionMark}" : L("Değiştirildi"), 5, 6, 3);
        T(L("Şununla değiştirildi"), 6, 7, 3);

        // Firma, sayfa açıklaması
        V(7);
        V(8);
        W(F(TitleBlockFields.Company), 7, 8, 0, 3, BigHeight);
        W(page.Name, 8, 9, 0, 3, BigHeight);

        // Proje no: alt yarının sağında; üst yarıda makine adı (EPLAN'da boş hücre)
        V(9);
        H(9, 11, 2);
        V(10, 2, 4);
        W(F(TitleBlockFields.Machine) is var machine && machine != F(TitleBlockFields.Project) ? machine : string.Empty, 9, 11, 0, 1, LabelHeight);
        W(F(TitleBlockFields.ProjectNumber), 10, 11, 2, 3, LabelHeight);

        // = / + / Sayfa n / Sayfa n / toplam
        V(11);
        for (var r = 1; r <= 3; r++)
        {
            H(11, 12, r);
        }
        T("=", 11, 12, 0);
        T(F(TitleBlockFields.Plant), 11, 12, 0, at: Xs(11) + Pad + 3);
        T("+", 11, 12, 1);
        T(F(TitleBlockFields.Location), 11, 12, 1, at: Xs(11) + Pad + 3);
        var sayfaX = k < 1 ? Xs(11) + Pad : Xs(11) + Pad + (X[12] - X[11]) * k * 0.65;
        T(L("Sayfa"), 11, 12, 2, at: sayfaX);
        T(Num(pageNumber), 11, 12, 2, align: TextAlign.Right);
        T(L("Sayfa"), 11, 12, 3, at: sayfaX);
        T($"{pageNumber} / {doc.Pages.Count}", 11, 12, 3, align: TextAlign.Right);
    }

    /// <summary>
    /// Yazıyı hücreye yerleştirir: kelime sınırından satırlara böler, satırlar yetmezse en çok %70'e kadar küçültür,
    /// yine sığmazsa son satırı "…" ile bitirir.
    /// </summary>
    private static (List<string> Lines, double Height, double Scale) Layout(string text, double height, double width, int rows)
    {
        for (var percent = 100; ; percent -= 5)
        {
            var scale = percent / 100.0;
            var h = height * scale;
            var lines = Wrap(text, h, width);
            // Küçülen yazıda satır aralığı da küçüldüğü için aynı yüksekliğe daha çok satır sığar
            var max = rows == 1 ? 1 : (int)(rows / scale + 1e-9);
            if (lines.Count <= max)
            {
                return (lines, h, scale);
            }
            if (percent <= 70)
            {
                var last = string.Join(' ', lines.Skip(max - 1));
                while (last.Length > 0 && TextWidth(last + "…", h) > width)
                {
                    last = last[..^1];
                }
                return ([.. lines.Take(max - 1), last.TrimEnd() + "…"], h, scale);
            }
        }
    }

    private static List<string> Wrap(string text, double height, double width)
    {
        List<string> lines = [];
        var line = string.Empty;
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var joined = line.Length > 0 ? $"{line} {word}" : word;
            if (TextWidth(joined, height) <= width)
            {
                line = joined;
                continue;
            }
            if (line.Length > 0)
            {
                lines.Add(line);
            }
            // Tek başına sığmayan kelime harften bölünür
            line = word;
            while (line.Length > 1 && TextWidth(line, height) > width)
            {
                var n = line.Length - 1;
                while (n > 1 && TextWidth(line[..n], height) > width)
                {
                    n--;
                }
                lines.Add(line[..n]);
                line = line[n..];
            }
        }
        if (line.Length > 0)
        {
            lines.Add(line);
        }
        return lines;
    }

    /// <summary>Yaklaşık yazı genişliği; büyük harfler ortalama karakter oranından geniştir.</summary>
    internal static double TextWidth(string text, double height) =>
        height * text.Sum(c => c is 'M' or 'W' ? 0.92 : char.IsUpper(c) ? 0.72 : GeometryConstants.AverageCharWidthRatio);
}
