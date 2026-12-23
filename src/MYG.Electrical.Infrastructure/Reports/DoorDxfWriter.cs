using System.Globalization;
using System.Text;
using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Infrastructure.Reports;

/// <summary>
/// Kapak delik/kesim planı DXF (AutoCAD R12 ASCII, birim mm, gerçek ölçü): lazer/CNC/punch için. Her kapak ayrı
/// konumda (yan yana, 100 mm arayla). Katmanlar: KAPAK (dış çerçeve), DELIK (yuvarlak delikler, CIRCLE),
/// KESIM (dikdörtgen kesimler, kapalı POLYLINE), YAZI (cihaz etiketi ve ölçü; kesimde kullanılmaz).
/// DXF'te Y yukarı doğrudur: kapağın sol-alt köşesi (0,0).
/// </summary>
public static class DoorDxfWriter
{
    private const double DoorGap = 100;

    public static string Build(ProjectDocument doc, out int count)
    {
        var cutouts = DoorCutouts.All(doc, out _);
        count = cutouts.Count;
        var sb = new StringBuilder();
        void G(int code, string value) => sb.Append(code).Append('\n').Append(value).Append('\n');
        string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        G(0, "SECTION"); G(2, "HEADER");
        G(9, "$INSUNITS"); G(70, "4"); // mm
        G(0, "ENDSEC");
        G(0, "SECTION"); G(2, "TABLES");
        G(0, "TABLE"); G(2, "LAYER"); G(70, "4");
        foreach (var (name, color) in new[] { ("KAPAK", 7), ("DELIK", 1), ("KESIM", 1), ("YAZI", 3) })
        {
            G(0, "LAYER"); G(2, name); G(70, "0"); G(62, color.ToString(CultureInfo.InvariantCulture)); G(6, "CONTINUOUS");
        }
        G(0, "ENDTAB");
        G(0, "ENDSEC");
        G(0, "SECTION"); G(2, "ENTITIES");

        var offset = 0.0;
        foreach (var group in cutouts.GroupBy(c => c.Door))
        {
            var door = group.Key;
            var w = door.RealWidthMm;
            var h = door.RealHeightMm;
            void Poly(string layer, params (double X, double Y)[] pts)
            {
                G(0, "POLYLINE"); G(8, layer); G(66, "1"); G(70, "1");
                foreach (var (x, y) in pts)
                {
                    G(0, "VERTEX"); G(8, layer); G(10, N(offset + x)); G(20, N(y)); G(30, "0");
                }
                G(0, "SEQEND"); G(8, layer);
            }
            void Text(double x, double y, double height, string text)
            {
                G(0, "TEXT"); G(8, "YAZI"); G(10, N(offset + x)); G(20, N(y)); G(30, "0"); G(40, N(height)); G(1, text);
            }
            Poly("KAPAK", (0, 0), (w, 0), (w, h), (0, h));
            Text(0, h + 8, 6, $"{group.First().Page.Name} {N(w)} x {N(h)} mm");
            foreach (var c in group)
            {
                var cx = c.X;
                var cy = h - c.Y; // DXF: Y yukarı
                if (c.Shape == CutoutShape.Round)
                {
                    G(0, "CIRCLE"); G(8, "DELIK"); G(10, N(offset + cx)); G(20, N(cy)); G(30, "0"); G(40, N(c.Width / 2));
                }
                else
                {
                    var (hw, hh) = (c.Width / 2, c.Height / 2);
                    Poly("KESIM", (cx - hw, cy - hh), (cx + hw, cy - hh), (cx + hw, cy + hh), (cx - hw, cy + hh));
                }
                var below = (c.Shape == CutoutShape.Round ? c.Width : c.Height) / 2 + 4;
                Text(cx - 6, cy - below, 2.5, $"{c.Device.Reference} {c.SizeText.Replace("Ø", "%%c", StringComparison.Ordinal)}");
            }
            offset += w + DoorGap;
        }
        G(0, "ENDSEC");
        G(0, "EOF");
        return sb.ToString();
    }

    /// <summary>DXF'i yazar; kesim sayısını döndürür.</summary>
    public static int Write(ProjectDocument doc, string path)
    {
        var text = Build(doc, out var count);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        return count;
    }
}
