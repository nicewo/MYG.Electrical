using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Rendering;

/// <summary>Yerleşimi hesaplanmış tek satır metin.</summary>
public readonly record struct PlacedText(string Text, Point2D Position, double Height, TextAlign Align, bool Bold)
{
    public Rect2D Bounds => AnnotationLayout.TextBounds(Text, Position, Height, Align, Bold);
}

/// <summary>Cihaz etiket bloğu: satırlar ve kapladığı alan.</summary>
public sealed record DeviceLabelLayout(IReadOnlyList<PlacedText> Lines, Rect2D Bounds, LabelPlacement Placement);

/// <summary>
/// Tanımlayıcı metinlerin (cihaz etiketi, pin numaraları, kablo numarası) yerleşimi. Çizim, fareyle tutma ve otomatik
/// etiket düzeni aynı hesabı kullanır; böylece ekranda görülen yer ile tutulan/çakışma için ölçülen yer aynıdır.
/// </summary>
public sealed class AnnotationLayout(ISymbolCatalog catalog, Network.ProjectNetwork? network, TextSettings? text = null, ProjectDocument? document = null)
{
    /// <summary>Etiket bloğu ile sembol arası boşluk; pin numaralarına yer bırakır.</summary>
    public const double ReferenceGap = 5.0;

    /// <summary>Üst/alt konumda sembol ile blok arası boşluk.</summary>
    public const double VerticalGap = 2.0;

    private const double PinLabelOffset = 1.0;

    /// <summary>Kablo numarasının çizgiden uzaklığı (yazı boyu 2,2 mm iken).</summary>
    private const double WireNumberGap = 0.5;

    public TextSettings Text { get; } = text ?? new TextSettings();

    public ISymbolCatalog Catalog => catalog;

    /// <summary>Metnin kapladığı alan (tahmini genişlik; kalın yazı biraz geniştir). Y metnin dikey ortasıdır.</summary>
    public static Rect2D TextBounds(string text, Point2D position, double height, TextAlign align, bool bold)
    {
        var width = Math.Max(1, text.Length) * height * GeometryConstants.AverageCharWidthRatio * (bold ? 1.08 : 1);
        var left = align switch
        {
            TextAlign.Center => position.X - width / 2,
            TextAlign.Right => position.X - width,
            _ => position.X,
        };
        return new Rect2D(left, position.Y - height / 2, width, height);
    }

    /// <summary>Cihazın şu an kullandığı konum: "Otomatik" ise sembolün varsayılanı.</summary>
    public LabelPlacement EffectivePlacement(DeviceObject d) => d.LabelPlacement != LabelPlacement.Auto
        ? d.LabelPlacement
        : DefaultPlacement(d);

    /// <summary>Sembolün tanımladığı varsayılan konum (sembol içinde gösteriliyorsa Gizli).</summary>
    public LabelPlacement DefaultPlacement(DeviceObject d) => TerminalStrips.IsTerminal(d) ? LabelPlacement.Left : (catalog.Find(d.SymbolId)?.ReferencePosition ?? ReferencePosition.Right) switch
    {
        ReferencePosition.Left => LabelPlacement.Left,
        ReferencePosition.Top => LabelPlacement.Top,
        ReferencePosition.InSymbol => LabelPlacement.Hidden,
        _ => LabelPlacement.Right,
    };

    /// <summary>
    /// Etiket bloğunun yerleşimi. <paramref name="placement"/> verilirse o konum için (otomatik düzen adayları),
    /// verilmezse cihazın kendi konumu ve kaydırmasıyla hesaplanır. Etiket yoksa veya gizliyse null.
    /// </summary>
    public DeviceLabelLayout? DeviceLabel(DeviceObject d, LabelPlacement? placement = null)
    {
        if (string.IsNullOrWhiteSpace(d.Reference))
        {
            return null;
        }
        var where = placement ?? EffectivePlacement(d);
        if (where is LabelPlacement.Hidden or LabelPlacement.Auto)
        {
            return null;
        }
        var terminal = TerminalStrips.IsTerminal(d);
        if (terminal && !TerminalStrips.IsRowStart(PageOf(d), d))
        {
            return null; // blok adı sırada yalnızca ilk klemensin yanında
        }
        var lines = new List<(string Text, double Height, bool Bold)> { (d.Reference, Text.ReferenceHeight, true) };
        if (!terminal && !string.IsNullOrWhiteSpace(d.Description))
        {
            // İşlev metni (EPLAN "işlev tanımı"): PLC kanalının görevi, cihazın adı...
            lines.Add((d.Description, Text.DescriptionHeight, false));
        }
        if (!terminal)
        {
            lines.AddRange(CrossReferenceLines(d).Select(t => (t, Text.CrossReferenceHeight, false)));
        }

        var bounds = Editing.ObjectBounds.SymbolBounds(d, catalog);
        // Satır aralığı: etiketten sonra yarım mm, küçük satırlar arasında yazı boyunun %30'u
        static double Step((string Text, double Height, bool Bold) line) => line.Bold ? line.Height + 0.5 : line.Height * 1.3;
        var total = lines.Take(lines.Count - 1).Sum(Step);
        Point2D start;
        TextAlign align;
        switch (where)
        {
            case LabelPlacement.Left:
                start = new Point2D(bounds.Left - ReferenceGap, bounds.Center.Y);
                align = TextAlign.Right;
                break;
            case LabelPlacement.Top:
                start = new Point2D(bounds.Center.X, bounds.Top - VerticalGap - lines[^1].Height / 2 - total);
                align = TextAlign.Center;
                break;
            case LabelPlacement.Bottom:
                start = new Point2D(bounds.Center.X, bounds.Bottom + VerticalGap + lines[0].Height / 2);
                align = TextAlign.Center;
                break;
            default:
                start = new Point2D(bounds.Right + ReferenceGap, bounds.Center.Y);
                align = TextAlign.Left;
                break;
        }
        if (placement is null)
        {
            start += d.LabelOffset;
        }
        var placed = new List<PlacedText>(lines.Count);
        var y = start.Y;
        foreach (var line in lines)
        {
            placed.Add(new PlacedText(line.Text, new Point2D(start.X, y), line.Height, align, line.Bold));
            y += Step(line);
        }
        var box = placed.Skip(1).Aggregate(placed[0].Bounds, (r, t) => r.Union(t.Bounds));
        return new DeviceLabelLayout(placed, box, where);
    }

    /// <summary>Nesnenin bulunduğu sayfa (proje verilmediyse null).</summary>
    private Page? PageOf(DrawingObject o) => document?.Pages.FirstOrDefault(p => p.Objects.Contains(o));

    /// <summary>
    /// Çapraz referans: ana fonksiyonun (bobin, PLC CPU...) etiketi altında parçalarının listesi (kontak aynası),
    /// kontak/parçanın etiketinin altında ana fonksiyonun sayfa.kolon konumu.
    /// </summary>
    public IReadOnlyList<string> CrossReferenceLines(DeviceObject d)
    {
        if (network is null || catalog.Find(d.SymbolId) is not { } def)
        {
            return [];
        }
        if (def.Role == SymbolRole.Main)
        {
            return Network.CrossReferences.ContactMirror(network, catalog, d);
        }
        if (def.Role == SymbolRole.Contact)
        {
            var main = Network.CrossReferences.MainLocation(network, catalog, d);
            return main.Length > 0 ? [main] : [];
        }
        return [];
    }

    /// <summary>
    /// Pin numaraları: pinin baktığı yönün tersine (sembolün içine doğru) ve bağlantı ucunun yanına. Ters çevrilince
    /// ucun öbür yanına yazılır. Gizliyse boş.
    /// </summary>
    public IEnumerable<PlacedText> PinLabels(DeviceObject d, bool? flipped = null)
    {
        if (!d.PinLabelsVisible)
        {
            yield break;
        }
        var flip = flipped ?? d.PinLabelsFlipped;
        if (TerminalStrips.IsTerminal(d))
        {
            // Klemenste bağlantı ucu adları yerine klemens numarası: dairenin üst yanında
            if (d.TerminalNumber.Length > 0)
            {
                yield return flip
                    ? new PlacedText(d.TerminalNumber, d.LocalToGlobal(new Point2D(-2, -2.5)), Text.PinHeight, TextAlign.Right, false)
                    : new PlacedText(d.TerminalNumber, d.LocalToGlobal(new Point2D(2, -2.5)), Text.PinHeight, TextAlign.Left, false);
            }
            yield break;
        }
        foreach (var pin in d.GetGlobalPins())
        {
            if (!string.IsNullOrEmpty(pin.PinId))
            {
                yield return PinLabel(d.PinLabel(pin.PinId), pin, Text.PinHeight, flip, bold: false);
            }
        }
    }

    /// <summary>Tek pin numarasının yeri (tasarım pinleri de kullanır).</summary>
    public static PlacedText PinLabel(string text, GlobalPin pin, double height, bool flipped, bool bold)
    {
        // Yükseklik 2 mm iken pinden 2,2 mm içeride; yazı büyüdükçe orantılı uzaklaşır
        var along = 0.2 + height;
        var p = pin.Position;
        return pin.Direction switch
        {
            PinDirection.Up => flipped
                ? new PlacedText(text, p + new Point2D(-PinLabelOffset, along), height, TextAlign.Right, bold)
                : new PlacedText(text, p + new Point2D(PinLabelOffset, along), height, TextAlign.Left, bold),
            PinDirection.Down => flipped
                ? new PlacedText(text, p + new Point2D(-PinLabelOffset, -along), height, TextAlign.Right, bold)
                : new PlacedText(text, p + new Point2D(PinLabelOffset, -along), height, TextAlign.Left, bold),
            PinDirection.Left => flipped
                ? new PlacedText(text, p + new Point2D(PinLabelOffset, along), height, TextAlign.Left, bold)
                : new PlacedText(text, p + new Point2D(PinLabelOffset, -along), height, TextAlign.Left, bold),
            _ => flipped
                ? new PlacedText(text, p + new Point2D(-PinLabelOffset, along), height, TextAlign.Right, bold)
                : new PlacedText(text, p + new Point2D(-along - PinLabelOffset, -along), height, TextAlign.Left, bold),
        };
    }

    /// <summary>
    /// Kablo numarasının yeri. Konum kablonun A ucundan orandır (kablo yönü yeniden hesaplanınca da aynı yerde kalır);
    /// yatay kabloda üstte (ters: altta), dikeyde sağda (ters: solda).
    /// </summary>
    public PlacedText WireNumber(WireConnection w, WireData data, double? at = null, bool? flipped = null)
    {
        var t = Math.Clamp(at ?? data.NumberAt, 0, 1);
        var (a, b) = data.A == w.To && data.B == w.From ? (w.End, w.Start) : (w.Start, w.End);
        var p = a + (b - a) * t;
        var h = Text.WireNumberHeight;
        var flip = flipped ?? data.NumberFlipped;
        if (w.IsHorizontal)
        {
            var dy = h / 2 + WireNumberGap;
            return new PlacedText(data.Number, p + new Point2D(0, flip ? dy : -dy), h, TextAlign.Center, false);
        }
        return flip
            ? new PlacedText(data.Number, p + new Point2D(-0.8, 0), h, TextAlign.Right, false)
            : new PlacedText(data.Number, p + new Point2D(0.8, 0), h, TextAlign.Left, false);
    }

    /// <summary>Fare noktasının kablo üzerindeki karşılığı: A ucundan oran ve hangi yanda olduğu.</summary>
    public static (double At, bool Flipped) WireNumberFromPoint(WireConnection w, WireData data, Point2D point)
    {
        var (a, b) = data.A == w.To && data.B == w.From ? (w.End, w.Start) : (w.Start, w.End);
        var d = b - a;
        var len2 = d.X * d.X + d.Y * d.Y;
        var t = len2 <= 0 ? 0.5 : ((point.X - a.X) * d.X + (point.Y - a.Y) * d.Y) / len2;
        t = Math.Clamp(Math.Round(t, 3), 0.05, 0.95);
        var flipped = w.IsHorizontal ? point.Y > a.Y + d.Y * t : point.X < a.X + d.X * t;
        return (t, flipped);
    }
}
