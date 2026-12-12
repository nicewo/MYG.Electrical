using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Rendering;

/// <summary>Yerleşimi hesaplanmış tek satır metin.</summary>
public readonly record struct PlacedText(string Text, Point2D Position, double Height, TextAlign Align, bool Bold, double Rotation = 0)
{
    public Rect2D Bounds => AnnotationLayout.TextBounds(Text, Position, Height, Align, Bold, Rotation);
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

    /// <summary>Projenin çizim biçimi (EPLAN görünümü).</summary>
    public DisplaySettings Display { get; } = document?.Settings?.Display ?? new DisplaySettings();

    /// <summary>Sayfa çerçevesi biçimi (kolon hesabı, çizim alanı).</summary>
    public FrameStyle Frame => document?.Settings?.Frame ?? FrameStyle.Classic;

    /// <summary>Metnin kapladığı alan (tahmini genişlik; kalın yazı biraz geniştir). Y metnin dikey ortasıdır.</summary>
    public static Rect2D TextBounds(string text, Point2D position, double height, TextAlign align, bool bold, double rotation)
    {
        var r = TextBounds(text, position, height, align, bold);
        var angle = TextRotation.Normalize(rotation);
        if (angle == 0)
        {
            return r;
        }
        // Döndürülmüş metnin kapladığı alan: köşeler nokta etrafında döner
        var rad = angle * Math.PI / 180;
        var (cos, sin) = (Math.Cos(rad), Math.Sin(rad));
        Point2D Rot(Point2D p)
        {
            var d = p - position;
            return new Point2D(position.X + d.X * cos - d.Y * sin, position.Y + d.X * sin + d.Y * cos);
        }
        var corners = new[] { Rot(new(r.Left, r.Top)), Rot(new(r.Right, r.Top)), Rot(new(r.Right, r.Bottom)), Rot(new(r.Left, r.Bottom)) };
        return Rect2D.FromPoints(new Point2D(corners.Min(c => c.X), corners.Min(c => c.Y)), new Point2D(corners.Max(c => c.X), corners.Max(c => c.Y)));
    }

    public static Rect2D TextBounds(string text, Point2D position, double height, TextAlign align, bool bold)
    {
        var lines = TextLines.Split(text);
        if (lines.Length > 1)
        {
            // Çok satırlı: en uzun satır genişliği, satırlar 1,2 × boy aralıkla, blok noktaya dikeyde ortalı
            var total = height + (lines.Length - 1) * height * TextLines.Spacing;
            var single = TextBounds(lines.MaxBy(l => l.Length)!, position, height, align, bold);
            return new Rect2D(single.X, position.Y - total / 2, single.Width, total);
        }
        var width = Math.Max(1, text.Length) * height * GeometryConstants.AverageCharWidthRatio * (bold ? 1.08 : 1);
        var left = align switch
        {
            TextAlign.Center => position.X - width / 2,
            TextAlign.Right => position.X - width,
            _ => position.X,
        };
        return new Rect2D(left, position.Y - height / 2, width, height);
    }

    /// <summary>
    /// Tasarım kutusunun köşe yazısı: [0] cihaz tanımı (boşsa "-A?" yer tutucusunun yeri), [1] açıklama (boşsa
    /// tanımın altındaki boş satır). Çizim ve çift tık aynı yerleşimi kullanır.
    /// </summary>
    public IReadOnlyList<PlacedText> DesignBoxLabel(RectangleObject r)
    {
        var b = r.Bounds;
        var x = b.Left + CornerInset;
        var refLine = new PlacedText(r.DeviceReference.Length > 0 ? r.DeviceReference : DesignBoxPlaceholder,
            new Point2D(x, b.Top + CornerInset + Text.ReferenceHeight / 2), Text.ReferenceHeight, TextAlign.Left, true);
        var desc = new PlacedText(r.DeviceDescription.Length > 0 ? r.DeviceDescription : "Açıklama",
            new Point2D(x, refLine.Position.Y + Text.ReferenceHeight / 2 + 0.5 + Text.DescriptionHeight / 2), Text.DescriptionHeight, TextAlign.Left, false);
        return [refLine, desc];
    }

    /// <summary>Tanımı yazılmamış tasarım kutusunda soluk gösterilen yer tutucu.</summary>
    public const string DesignBoxPlaceholder = "-A?";

    /// <summary>Köşe etiketinin kutu kenarından içeri uzaklığı (mm).</summary>
    public const double CornerInset = 1.5;

    /// <summary>
    /// Cihazın kutusu: sembolün en büyük dikdörtgeni (pin uçları dışarıda kalır); dikdörtgen yoksa sembol sınırı.
    /// </summary>
    public Rect2D DeviceFrame(DeviceObject d)
    {
        var rect = catalog.Find(d.SymbolId)?.Primitives.OfType<Symbols.RectPrimitive>().MaxBy(r => r.Width * r.Height);
        return rect is null
            ? Editing.ObjectBounds.SymbolBounds(d, catalog)
            : Geometry.CoordinateTransform.TransformBounds(new Rect2D(rect.X, rect.Y, rect.Width, rect.Height), d.Position, d.Rotation, d.Scale);
    }

    /// <summary>Cihaz kaydından marka + model ve sipariş numarası satırları (boş olanlar yazılmaz).</summary>
    public IEnumerable<string> PartInfoLines(DeviceObject d)
    {
        if (document is null || Devices.DeviceRegistry.Find(document, d.Reference) is not { } rec)
        {
            yield break;
        }
        if (Display.EplanLabels)
        {
            // EPLAN: üretici ve model / sipariş no ayrı satırlarda (SIEMENS / 5SL6116-7YA)
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in new[] { rec.Manufacturer, rec.Model, rec.OrderNumber })
            {
                if (!string.IsNullOrWhiteSpace(v) && seen.Add(v.Trim()))
                {
                    yield return v.Trim();
                }
            }
            yield break;
        }
        var part = string.Join(" ", new[] { rec.Manufacturer, rec.Model }.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()));
        if (part.Length > 0)
        {
            yield return part;
        }
        if (!string.IsNullOrWhiteSpace(rec.OrderNumber) && rec.OrderNumber.Trim() != rec.Model.Trim())
        {
            yield return rec.OrderNumber.Trim();
        }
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
        ReferencePosition.Corner => LabelPlacement.Corner,
        // EPLAN: etiket sembolün solunda, sağa hizalı
        _ => Display.EplanLabels ? LabelPlacement.Left : LabelPlacement.Right,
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
        var lines = new List<(string Text, double Height, bool Bold)> { (d.Reference, Text.ReferenceHeight, !Display.EplanLabels) };
        if (!terminal && !string.IsNullOrWhiteSpace(d.Description))
        {
            // İşlev metni (EPLAN "işlev tanımı"): PLC kanalının görevi, cihazın adı...
            lines.Add((d.Description, Text.DescriptionHeight, false));
        }
        if (!terminal && (d.LabelPartInfo ?? (where == LabelPlacement.Corner || Display.EplanLabels)))
        {
            lines.AddRange(PartInfoLines(d).Select(t => (t, Text.DescriptionHeight, false)));
        }
        if (!terminal && !(Display.GraphicContactMirror && catalog.Find(d.SymbolId)?.Role == SymbolRole.Main))
        {
            // EPLAN'da ana fonksiyonun konumu tanımın hemen altında (-K1 / /17.2 / SIEMENS ...)
            var refs = CrossReferenceLines(d).Select(t => (t, Text.CrossReferenceHeight, false));
            if (Display.EplanLabels)
            {
                lines.InsertRange(1, refs);
            }
            else
            {
                lines.AddRange(refs);
            }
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
            case LabelPlacement.Corner:
                var frame = DeviceFrame(d);
                start = new Point2D(frame.Left + CornerInset, frame.Top + CornerInset + lines[0].Height / 2);
                align = TextAlign.Left;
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

    /// <summary>Grafik kontak aynasının bir satırı: iki uç adı, kontak türü (NC mi) ve konum metni.</summary>
    public readonly record struct MirrorRow(string PinA, string PinB, bool Nc, string Location, string? Text);

    /// <summary>
    /// Grafik kontak aynası (EPLAN): ana fonksiyonun parçaları, her kontak yolu bir satır. Kontak olmayan parça
    /// (PLC kanalı) yalnızca metin satırıdır. Açık değilse veya parça yoksa boş.
    /// </summary>
    public IReadOnlyList<MirrorRow> ContactMirrorRows(DeviceObject main)
    {
        if (!Display.GraphicContactMirror || network is null || catalog.Find(main.SymbolId) is not { Role: SymbolRole.Main })
        {
            return [];
        }
        var rows = new List<MirrorRow>();
        foreach (var part in Network.CrossReferences.Parts(network, catalog, main.Reference)
                     .Where(p => !ReferenceEquals(p.Placement, main) && p.Role == SymbolRole.Contact))
        {
            var loc = part.Location.ToString();
            if (!part.IsContact)
            {
                // Çok uçlu parça (başka sayfadaki PLC G/Ç kutusu): uç listesi yerine yalnız konum
                var labels = part.Placement.ConnectionPoints.Select(cp => part.Placement.PinLabel(cp.Id)).ToList();
                rows.Add(new MirrorRow("", "", false, loc, labels.Count <= 4 ? string.Join(" ", labels) : string.Empty));
                continue;
            }
            var conns = part.Symbol?.InternalConnections ?? [];
            foreach (var c in conns)
            {
                var nc = part.Placement.ConnectionPoints.Any(cp => (cp.Id == c.A || cp.Id == c.B) && cp.Function == PinFunction.ContactNc);
                rows.Add(new MirrorRow(part.Placement.PinLabel(c.A), part.Placement.PinLabel(c.B), nc, loc, null));
            }
        }
        return rows;
    }

    /// <summary>Kontak aynası satır aralığı (mm).</summary>
    public const double MirrorRowStep = 3.5;

    /// <summary>
    /// Kontak aynasının ilk satırının ortası: bobinin (ana fonksiyonun) etiketinin hemen altında; sol uç numaraları
    /// etiketin sol kenarına hizalanır, böylece bobinden aşağı inen iletkenin üstüne binmez. Etiket taşınınca ayna da gelir.
    /// </summary>
    public Point2D? ContactMirrorOrigin(DeviceObject main, IReadOnlyList<MirrorRow> rows)
    {
        if (rows.Count == 0 || DeviceLabel(main) is not { } label)
        {
            return null;
        }
        var h = Text.PinHeight;
        var cw = h * GeometryConstants.AverageCharWidthRatio;
        var y = label.Bounds.Bottom + 0.8 + h / 2;
        if (label.Placement == LabelPlacement.Left)
        {
            // Etiket solda: ayna etiketin sağ kenarına yaslanır, bobinden inen iletkene taşmaz
            var rightExtent = rows.Max(r => r.Text is null
                ? 3.6 + (Math.Max(1, r.PinB.Length) + 1 + r.Location.Length) * cw + 1
                : 2 + r.Location.Length * cw);
            return new Point2D(label.Bounds.Right - rightExtent, y);
        }
        var widest = rows.Max(r => r.Text?.Length ?? r.PinA.Length) * cw;
        return new Point2D(label.Bounds.Left + 3.6 + widest, y);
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
            if (string.IsNullOrEmpty(pin.PinId))
            {
                continue;
            }
            // Çizimden oluşturulan cihaz: adın yeri ve boyu tasarımcının verdiği gibi
            var cp = d.ConnectionPoints.FirstOrDefault(c => c.Id == pin.PinId);
            if (cp is { LabelX: { } lx, LabelY: { } ly })
            {
                yield return new PlacedText(d.PinLabel(pin.PinId), d.LocalToGlobal(new Point2D(lx, ly)),
                    (cp.LabelHeight ?? Text.PinHeight) * d.Scale, cp.LabelAlign ?? TextAlign.Left, false, cp.LabelRotation ?? 0);
                continue;
            }
            yield return PinLabel(d.PinLabel(pin.PinId), pin, Text.PinHeight, flip, bold: false);
        }
    }

    /// <summary>Pin işlev yazısı ile pin arasındaki boşluk (mm): pin numarası bu aralıkta durur.</summary>
    public const double PinFunctionGap = 6.5;

    /// <summary>
    /// Pin işlev yazıları (EPLAN PLC kutusu gibi): üst kenardaki pinin altında, alt kenardakinin üstünde ortalı;
    /// sol/sağ kenardakinin yanında. Kelimeler komşu pine kadar olan genişliğe sığacak şekilde satırlara bölünür
    /// ("|" veya satır sonu ile elle de bölünebilir). Satır başına bir metin döner.
    /// </summary>
    public IEnumerable<PlacedText> PinFunctionTexts(DeviceObject d)
    {
        if (d.PinTexts.Count == 0)
        {
            yield break;
        }
        var h = Text.PinFunctionHeight * d.Scale;
        var step = h * 1.2;
        foreach (var cp in d.ConnectionPoints)
        {
            if (!d.PinTexts.TryGetValue(cp.Id, out var text) || string.IsNullOrWhiteSpace(text))
            {
                continue;
            }
            var vertical = cp.Direction is PinDirection.Up or PinDirection.Down;
            double width;
            if (vertical)
            {
                var gaps = d.ConnectionPoints.Where(o => o != cp && o.Direction == cp.Direction && Math.Abs(o.Y - cp.Y) < 0.1)
                    .Select(o => Math.Abs(o.X - cp.X)).Where(dx => dx > 0.1).ToList();
                width = Math.Clamp((gaps.Count > 0 ? gaps.Min() : 25) - 2, 8, 60);
            }
            else
            {
                width = 22;
            }
            if (vertical && width < 12)
            {
                // Dar kanal (16 kanallı kutu): yazı dik, aşağıdan yukarı okunur; satırlar yan yana sütun
                var opposite = d.ConnectionPoints.Where(o => o.Direction != cp.Direction && Math.Abs(o.X - cp.X) < 0.1
                        && o.Direction is PinDirection.Up or PinDirection.Down)
                    .Select(o => Math.Abs(o.Y - cp.Y)).DefaultIfEmpty(80).Min();
                var length = Math.Max(10, opposite / 2 - PinFunctionGap - 1);
                var columns = WrapLines(text, length, h);
                for (var i = 0; i < columns.Count; i++)
                {
                    var dx = (i - (columns.Count - 1) / 2.0) * step;
                    var local = cp.Direction == PinDirection.Up
                        ? new Point2D(cp.X + dx, cp.Y + PinFunctionGap)
                        : new Point2D(cp.X + dx, cp.Y - PinFunctionGap);
                    yield return new PlacedText(columns[i], d.LocalToGlobal(local), h,
                        cp.Direction == PinDirection.Up ? TextAlign.Right : TextAlign.Left, false, 270);
                }
                continue;
            }
            var lines = WrapLines(text, width, h);
            if (!vertical && lines.Count > 1)
            {
                // Yan kenarda sık dizilmiş uçlar (sürücü kumanda klemensleri): tek satır, komşu ucun yazısına binmesin
                var near = d.ConnectionPoints.Where(o => o != cp && o.Direction == cp.Direction && Math.Abs(o.X - cp.X) < 0.1)
                    .Select(o => Math.Abs(o.Y - cp.Y)).Where(dy => dy > 0.1).DefaultIfEmpty(100).Min();
                if (near < step * 2)
                {
                    lines = [string.Join(" ", lines)];
                }
            }
            for (var i = 0; i < lines.Count; i++)
            {
                var (local, align) = cp.Direction switch
                {
                    PinDirection.Up => (new Point2D(cp.X, cp.Y + PinFunctionGap + h / 2 + i * step), TextAlign.Center),
                    PinDirection.Down => (new Point2D(cp.X, cp.Y - PinFunctionGap - h / 2 - (lines.Count - 1 - i) * step), TextAlign.Center),
                    // Yan kenarda pin adı daha geniş yer kaplar: yazı biraz daha içeride
                    PinDirection.Left => (new Point2D(cp.X + PinFunctionGap + 2.5, cp.Y + (i - (lines.Count - 1) / 2.0) * step), TextAlign.Left),
                    _ => (new Point2D(cp.X - PinFunctionGap - 2.5, cp.Y + (i - (lines.Count - 1) / 2.0) * step), TextAlign.Right),
                };
                yield return new PlacedText(lines[i], d.LocalToGlobal(local), h, align, false);
            }
        }
    }

    /// <summary>Metni genişliğe göre satırlara böler; "|" ve satır sonu zorunlu bölmedir. Tek kelime uzunsa taşar.</summary>
    public static IReadOnlyList<string> WrapLines(string text, double width, double height)
    {
        var max = Math.Max(3, (int)Math.Floor(width / (height * GeometryConstants.AverageCharWidthRatio)));
        var lines = new List<string>();
        foreach (var part in text.Replace("\r", "").Split(['\n', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var current = string.Empty;
            foreach (var word in part.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (current.Length > 0 && current.Length + 1 + word.Length > max)
                {
                    lines.Add(current);
                    current = word;
                }
                else
                {
                    current = current.Length == 0 ? word : current + " " + word;
                }
            }
            if (current.Length > 0)
            {
                lines.Add(current);
            }
        }
        return lines;
    }

    /// <summary>Tasarım pininin bağlantı adı: kullanıcı yeri/boyu yoksa ucun yanında, kalın.</summary>
    public PlacedText DesignPinName(DevicePinObject p)
    {
        var h = p.NameHeight ?? Text.PinHeight;
        var text = string.IsNullOrEmpty(p.Name) ? "?" : p.Name;
        var rotation = TextRotation.Normalize(p.NameRotation);
        var standard = PinLabel(text, p.Pin, h, flipped: false, bold: true);
        var inward = Inward(p);
        Point2D at;
        Point2D want;
        if (rotation is 90 or 270)
        {
            // Dik yazı: üst/alt pinde ucun yanında kutunun içine doğru, sol/sağ pinde yukarı doğru uzar
            if (Math.Abs(inward.Y) > 0.5)
            {
                at = p.Anchor + inward * 0.6 + new Point2D(PinLabelOffset + h / 2, 0);
                want = inward;
            }
            else
            {
                at = standard.Position;
                want = new Point2D(0, -1);
            }
        }
        else
        {
            at = standard.Position;
            want = standard.Align == TextAlign.Right ? new Point2D(-1, 0) : new Point2D(1, 0);
        }
        if (p.NameOffsetX is { } x && p.NameOffsetY is { } y)
        {
            at = p.Anchor + new Point2D(x, y);
        }
        return new PlacedText(text, at, h, AlignToward(rotation, want), true, rotation);
    }

    /// <summary>
    /// Tasarım pininin açıklaması (ör. "ANA PANO ACİL STOP"): varsayılan olarak kutunun içinde, uç çizgisinin devamında.
    /// Dik yazıda uç çizgisinin devamından içeri doğru uzar. Açıklama yoksa null.
    /// </summary>
    public PlacedText? DesignPinDescription(DevicePinObject p)
    {
        if (string.IsNullOrWhiteSpace(p.Description))
        {
            return null;
        }
        var h = p.DescriptionHeight ?? Text.DescriptionHeight;
        var rotation = TextRotation.Normalize(p.DescriptionRotation);
        var inward = Inward(p);
        var align = AlignToward(rotation, inward);
        var at = p.DescriptionOffsetX is { } x && p.DescriptionOffsetY is { } y
            ? p.Anchor + new Point2D(x, y)
            : p.InnerEnd + inward * (align == TextAlign.Center ? 1.0 + h / 2 : 1.0);
        return new PlacedText(p.Description.Trim(), at, h, align, false, rotation);
    }

    /// <summary>Pinden kutunun içine doğru birim yön.</summary>
    private static Point2D Inward(DevicePinObject p) => (p.InnerEnd - p.Anchor) * (1 / DevicePinObject.LeadLength);

    /// <summary>Döndürülmüş metnin <paramref name="want"/> yönüne uzaması için hizalama (dik ise ortalı).</summary>
    private static TextAlign AlignToward(double rotation, Point2D want)
    {
        var rad = rotation * Math.PI / 180;
        var dot = Math.Cos(rad) * want.X + Math.Sin(rad) * want.Y;
        return dot > 0.5 ? TextAlign.Left : dot < -0.5 ? TextAlign.Right : TextAlign.Center;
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
    public PlacedText WireNumber(WireConnection w, WireData data, double? at = null, bool? flipped = null, string? text = null)
    {
        data = text is null ? data : CloneWithNumber(data, text);
        var p = WirePoint(w, data, at);
        var h = Text.WireNumberHeight;
        var flip = flipped ?? data.NumberFlipped;
        if (Display.WireNumberTick)
        {
            // EPLAN: çentiğin sağında; yatayda üstte (ters: altta), dikeyde çentik hizasında (ters: solda)
            if (w.IsHorizontal)
            {
                var dy = h / 2 + WireNumberGap;
                return new PlacedText(data.Number, p + new Point2D(1.0, flip ? dy : -dy), h, TextAlign.Left, false);
            }
            return flip
                ? new PlacedText(data.Number, p + new Point2D(-1.2, 0.6), h, TextAlign.Right, false)
                : new PlacedText(data.Number, p + new Point2D(1.2, 0.6), h, TextAlign.Left, false);
        }
        if (w.IsHorizontal)
        {
            var dy = h / 2 + WireNumberGap;
            return new PlacedText(data.Number, p + new Point2D(0, flip ? dy : -dy), h, TextAlign.Center, false);
        }
        return flip
            ? new PlacedText(data.Number, p + new Point2D(-0.8, 0), h, TextAlign.Right, false)
            : new PlacedText(data.Number, p + new Point2D(0.8, 0), h, TextAlign.Left, false);
    }

    private static WireData CloneWithNumber(WireData data, string text)
    {
        var copy = data.Clone();
        copy.Number = text;
        return copy;
    }

    /// <summary>
    /// Şemada kablonun üstüne yazılacak metin: proje ayarında "şemada tam etiket" açıksa etiket formatı, değilse
    /// kablo numarası. Etiket listesi / yazıcı çıktısı her zaman formatı kullanır.
    /// </summary>
    public string WireText(Page page, WireConnection w, WireData? data)
    {
        var label = document?.Settings?.WireLabel;
        if (label is null || !label.ShowOnSchematic || document is null || Network.WireLabelFormatter.IsNumberOnly(label.Parts))
        {
            return data?.Number ?? string.Empty;
        }
        return Network.WireLabelFormatter.Format(label.Parts, Network.WireLabelContext.Create(document, network, page, w)).Text;
    }

    /// <summary>Numaranın kablo üzerindeki noktası (A ucundan oran).</summary>
    public static Point2D WirePoint(WireConnection w, WireData data, double? at = null)
    {
        var t = Math.Clamp(at ?? data.NumberAt, 0, 1);
        var (a, b) = data.A == w.To && data.B == w.From ? (w.End, w.Start) : (w.Start, w.End);
        return a + (b - a) * t;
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

/// <summary>Çok satırlı metin (Shift+Enter ile girilir): satır aralığı ve bölme.</summary>
public static class TextLines
{
    /// <summary>Satır aralığı, yazı boyunun katı.</summary>
    public const double Spacing = 1.2;

    public static string[] Split(string text) => text.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n');
}

/// <summary>Yazı yönü: 0, 90, 180, 270 derece (saat yönü).</summary>
public static class TextRotation
{
    public static IReadOnlyList<double> Steps { get; } = [0, 90, 180, 270];

    /// <summary>0–360 arasına alır; çok küçük farkları sıfırlar.</summary>
    public static double Normalize(double degrees)
    {
        if (!double.IsFinite(degrees))
        {
            return 0;
        }
        var a = degrees % 360;
        if (a < 0)
        {
            a += 360;
        }
        return Math.Abs(a) < 1e-6 || Math.Abs(a - 360) < 1e-6 ? 0 : a;
    }

    /// <summary>Sıradaki 90° adım (saat yönü).</summary>
    public static double Next(double degrees) => (Math.Round(Normalize(degrees) / 90) * 90 + 90) % 360;
}
