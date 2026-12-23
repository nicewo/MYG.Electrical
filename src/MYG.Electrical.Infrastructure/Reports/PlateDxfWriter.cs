using System.Globalization;
using System.Text;
using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Infrastructure.Reports;

/// <summary>
/// Montaj plakası delik planı DXF (R12 ASCII, mm, gerçek ölçü): PLAKA (dış çerçeve), DELIK (CIRCLE), YAZI (ait olduğu).
/// DXF'te köken plakanın sol-alt köşesi, Y yukarı. Birden fazla plaka yan yana (100 mm arayla).
/// </summary>
public static class PlateDxfWriter
{
    public static string Build(ProjectDocument doc, out int count)
    {
        var holes = PlateDrilling.All(doc, out _);
        count = holes.Count;
        var sb = new StringBuilder();
        void G(int code, string value) => sb.Append(code).Append('\n').Append(value).Append('\n');
        string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        G(0, "SECTION"); G(2, "HEADER"); G(9, "$INSUNITS"); G(70, "4"); G(0, "ENDSEC");
        G(0, "SECTION"); G(2, "TABLES"); G(0, "TABLE"); G(2, "LAYER"); G(70, "3");
        foreach (var (name, color) in new[] { ("PLAKA", 7), ("DELIK", 1), ("YAZI", 3) })
        {
            G(0, "LAYER"); G(2, name); G(70, "0"); G(62, color.ToString(CultureInfo.InvariantCulture)); G(6, "CONTINUOUS");
        }
        G(0, "ENDTAB"); G(0, "ENDSEC");
        G(0, "SECTION"); G(2, "ENTITIES");
        var offset = 0.0;
        foreach (var group in holes.GroupBy(h => h.Enclosure))
        {
            var enc = group.Key;
            var w = enc.PlateWidthMm;
            var h = enc.PlateHeightMm;
            G(0, "POLYLINE"); G(8, "PLAKA"); G(66, "1"); G(70, "1");
            foreach (var (x, y) in new[] { (0.0, 0.0), (w, 0.0), (w, h), (0.0, h) })
            {
                G(0, "VERTEX"); G(8, "PLAKA"); G(10, N(offset + x)); G(20, N(y)); G(30, "0");
            }
            G(0, "SEQEND"); G(8, "PLAKA");
            G(0, "TEXT"); G(8, "YAZI"); G(10, N(offset)); G(20, N(h + 8)); G(30, "0"); G(40, "6"); G(1, $"{group.First().Page.Name} plaka {N(w)} x {N(h)} mm");
            foreach (var hole in group)
            {
                var cy = h - hole.Y;
                G(0, "CIRCLE"); G(8, "DELIK"); G(10, N(offset + hole.X)); G(20, N(cy)); G(30, "0"); G(40, N(hole.Diameter / 2));
            }
            foreach (var owner in group.Where(x => x.Kind == "Cihaz").GroupBy(x => x.Label))
            {
                var first = owner.First();
                G(0, "TEXT"); G(8, "YAZI"); G(10, N(offset + owner.Average(x => x.X))); G(20, N(h - owner.Average(x => x.Y))); G(30, "0"); G(40, "4"); G(1, owner.Key);
            }
            offset += w + 100;
        }
        G(0, "ENDSEC"); G(0, "EOF");
        return sb.ToString();
    }

    public static int Write(ProjectDocument doc, string path)
    {
        var text = Build(doc, out var count);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        return count;
    }
}
