using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Rendering;

/// <summary>
/// Çizim nesnelerini hedeften bağımsız temel şekillere dönüştürür.
/// Ekran (WPF) ve PDF çıktısı aynı kompozisyonu kullanır; böylece çıktı ekranla birebir aynıdır.
/// </summary>
public sealed partial class SceneComposer(ISymbolCatalog catalog, Func<string, Resources.ProjectResource?>? resources = null)
{
    /// <summary>Proje ağı: kablo/potansiyel renkleri ve sayfa bağlantısı çapraz referansları için. Yoksa varsayılan renk.</summary>
    public Network.ProjectNetwork? Network { get; set; }

    public ColorScheme Colors { get; set; } = ColorScheme.Default;

    /// <summary>Bilgi alanlarının değerleri için proje. Yoksa alan anahtarı yazılır.</summary>
    public Pages.ProjectDocument? Document { get; set; }

    /// <summary>Projenin yazı ayarları (yoksa varsayılan).</summary>
    public Pages.TextSettings Text => Document?.Settings?.Text ?? DefaultText;

    private static readonly Pages.TextSettings DefaultText = new();

    /// <summary>Tanımlayıcı metinlerin yerleşimi (çizim ve fareyle tutma aynı hesabı kullanır).</summary>
    public AnnotationLayout Layout => new(catalog, Network, Text, Document);

    /// <summary>Bilgi alanı: proje bilgisinden değer; logo alanında resim. Gizli alan yalnızca editörde, soluk.</summary>
    private void ComposeField(FieldObject f, ISceneSink sink, SceneComposerOptions options)
    {
        if (!f.Visible && !options.ShowHiddenFields)
        {
            return;
        }
        var color = f.Visible ? Colors.Text : DrawingStyles.MidGray;
        var page = Document?.Pages.FirstOrDefault(p => p.Objects.Contains(f));
        var value = Document is null ? $"{{{f.Field}}}" : Pages.TitleBlockFields.ResolveField(Document, page, f.Field);
        if (f.IsLogo)
        {
            var box = Editing.ObjectBounds.FieldBounds(f, Document);
            if (!string.IsNullOrWhiteSpace(value) && f.Visible)
            {
                sink.DrawImage(value, box);
            }
            else if (options.ShowHiddenFields)
            {
                // Logo yok veya gizli: editörde yer tutucu
                sink.DrawRectangle(box, new StrokeStyle(DrawingStyles.MidGray, DrawingStyles.ThinLine, Dashed: true));
                sink.DrawText("LOGO", box.Center, Math.Min(5, f.Height / 4), DrawingStyles.MidGray, TextAlign.Center);
            }
            return;
        }
        var text = f.Compose(value);
        if (value.Length == 0 && options.ShowHiddenFields)
        {
            // Boş alan editörde görünür (adıyla ya da "[boş]"); çıktıda yalnız etiket kalır
            text = f.ShowLabel && f.Label.Length > 0 ? f.Compose("[boş]") : $"[{Pages.TitleBlockFields.LabelOf(f.Field)}]";
            color = DrawingStyles.MidGray;
        }
        f.RenderedText = text;
        sink.DrawText(text, f.Anchor, f.Height, color, f.Align, f.Bold);
    }

    public void ComposeObject(DrawingObject obj, ISceneSink sink, SceneComposerOptions options)
    {
        switch (obj)
        {
            case LineObject l:
                sink.DrawLine(l.Start, l.End, new StrokeStyle(DrawingStyles.Black, l.Thickness));
                break;
            case RectangleObject r:
                sink.DrawRectangle(r.Bounds, new StrokeStyle(r.Dashed ? Colors.Frame : DrawingStyles.Black, r.Thickness, r.Dashed));
                if (r.IsDeviceBox)
                {
                    ComposeDesignBox(r, sink, options);
                }
                break;
            case ImageObject img:
                ComposeImage(img, sink);
                break;
            case TextObject t:
                sink.DrawText(t.Text, t.Anchor, t.Height, Colors.Text, t.Align, t.Bold, t.Rotation);
                break;
            case FieldObject f:
                ComposeField(f, sink, options);
                break;
            case PotentialObject pot:
                ComposePotential(pot, sink, options);
                break;
            case PageLinkObject link:
                ComposePageLink(link, sink, options);
                break;
            case DevicePinObject pin:
                ComposeDevicePin(pin, sink, options);
                break;
            case JunctionObject j:
                ComposeJunction(j, sink, options);
                break;
            case PanelEnclosureObject pe:
                ComposePanelEnclosure(pe, sink);
                break;
            case PanelRailObject pr:
                ComposePanelRail(pr, sink);
                ComposePlateHoles(pr, sink);
                break;
            case PanelDuctObject pd:
                ComposePanelDuct(pd, sink);
                ComposePlateHoles(pd, sink);
                break;
            case PanelDeviceObject pv:
                ComposePanelDevice(pv, sink);
                ComposeDoorCutout(pv, sink);
                ComposePlateHoles(pv, sink);
                break;
            case PanelLinkObject link:
                ComposePanelLink(link, sink);
                break;
            case CableObject cable:
                ComposeCable(cable, sink);
                break;
            case PanelDimensionObject dim:
                DrawPanelDimension(sink, dim.Start, dim.End, 0, FormatMm(dim.ValueMm));
                break;
            case DeviceObject d:
                ComposeSymbol(d, sink);
                ComposeDeviceAnnotations(d, sink, options);
                break;
            case SymbolObject s:
                ComposeSymbol(s, sink);
                break;
        }
        if (obj is PanelBox marked && Document?.PanelMarks.TryGetValue(obj.Id, out var severity) == true)
        {
            // Pano denetimi bulgusu: hata kırmızı, uyarı turuncu çerçeve
            var color = severity == Cabinet.PanelIssueSeverity.Error ? 0xFFE53935u : 0xFFFB8C00u;
            sink.DrawRectangle(marked.Bounds.Inflate(0.8), new StrokeStyle(color, 0.6));
        }
    }

    /// <summary>
    /// Tasarım aşamasındaki cihaz kutusu: köşede cihaz tanımı ve açıklaması (basılır). Tanım yoksa kesikli kutuda soluk
    /// "-A?" yer tutucusu ve ipucu yalnızca editörde görünür.
    /// </summary>
    private void ComposeDesignBox(RectangleObject r, ISceneSink sink, SceneComposerOptions options)
    {
        var lines = Layout.DesignBoxLabel(r);
        if (r.DeviceReference.Length > 0)
        {
            sink.DrawText(lines[0].Text, lines[0].Position, lines[0].Height, Colors.Reference, TextAlign.Left, true);
        }
        else if (r.Dashed && options.ShowHiddenFields && r.Bounds is { Width: >= 12, Height: >= 6 })
        {
            sink.DrawText(lines[0].Text, lines[0].Position, lines[0].Height, DrawingStyles.MidGray, TextAlign.Left, true);
            if (r.DeviceDescription.Length == 0 && r.Bounds is { Width: >= 40, Height: >= 12 })
            {
                sink.DrawText("Tanım ve açıklamaya çift tıklayın · pinleri ekleyip 'Seçimden cihaz oluştur'",
                    lines[1].Position, 1.8, DrawingStyles.MidGray, TextAlign.Left);
            }
        }
        if (r.DeviceDescription.Length > 0)
        {
            sink.DrawText(lines[1].Text, lines[1].Position, lines[1].Height, Colors.Text, TextAlign.Left, false);
        }
    }

    public void ComposeObjects(IEnumerable<DrawingObject> objects, ISceneSink sink, SceneComposerOptions options)
    {
        foreach (var o in objects)
        {
            ComposeObject(o, sink, options);
        }
    }

    private void ComposeImage(ImageObject img, ISceneSink sink)
    {
        var id = string.IsNullOrEmpty(img.RenderResourceId) ? img.SourceResourceId : img.RenderResourceId;
        if (resources?.Invoke(id) is { Data.Length: > 0 } res && sink.DrawImageData(res.Id, res.Data, img.Bounds))
        {
            return;
        }
        // Kaynak yok veya resim çözülemedi: çarpılı yer tutucu
        var missing = new StrokeStyle(DrawingStyles.PinMarker, DrawingStyles.ThinLine, Dashed: true);
        var b = img.Bounds;
        sink.DrawRectangle(b, missing);
        sink.DrawLine(new(b.Left, b.Top), new(b.Right, b.Bottom), missing);
        sink.DrawLine(new(b.Right, b.Top), new(b.Left, b.Bottom), missing);
    }

    private void ComposeJunction(JunctionObject j, ISceneSink sink, SceneComposerOptions options)
    {
        if (options.ShowConnectionPoints)
        {
            // Yalnızca editörde: hangi yönlere bağlantı yapılabildiğini gösteren kısa çizgiler
            var stub = new StrokeStyle(DrawingStyles.PinMarker, DrawingStyles.ThinLine);
            foreach (var d in j.ActiveDirections)
            {
                var end = d switch
                {
                    PinDirection.Left => new Point2D(-DrawingStyles.JunctionStubLength, 0),
                    PinDirection.Right => new Point2D(DrawingStyles.JunctionStubLength, 0),
                    PinDirection.Up => new Point2D(0, -DrawingStyles.JunctionStubLength),
                    _ => new Point2D(0, DrawingStyles.JunctionStubLength),
                };
                sink.DrawLine(j.Anchor, j.Anchor + end, stub);
            }
        }
        // Kablo eki görünümü proje genelinde tek seçimdir: Y bağlantı ya da dolu nokta (nesnenin kendi Visible'ı bakılmaz)
        if (Document?.Settings?.Display is { EplanJunctions: true } && TeeArms(j) is { } arms)
        {
            // EPLAN T düğümü: daldan ana hatta eğik çizgi (kablo rengiyle)
            var color = Colors.ForPotential(Network?.PotentialOf(new PinRef(j.Id, j.ActiveDirections[0].ToString()))?.Kind);
            sink.DrawLine(j.Anchor + arms.Branch * TeeKink, j.Anchor + arms.Main * TeeKink, new StrokeStyle(color, DrawingStyles.WireLine));
            return;
        }
        if (j.Shape != JunctionShape.Angle)
        {
            sink.DrawEllipse(j.Anchor, j.Size / 2, j.Size / 2, null, Colors.Text);
        }
    }

    /// <summary>Kabloları potansiyel rengine göre çizer; kabloya numara girilmişse yanına yazar.</summary>
    public void ComposeWires(Pages.Page? page, IEnumerable<WireConnection> wires, ISceneSink sink)
    {
        var layout = Layout;
        if (page is not null)
        {
            ComposeBridges(page, sink);
        }
        var eplanTees = layout.Display.EplanJunctions && page is not null;
        foreach (var w in wires)
        {
            var color = Colors.ForPotential(Network?.PotentialOf(w)?.Kind);
            var (start, end) = (w.Start, w.End);
            if (eplanTees)
            {
                // EPLAN T düğümü: dal kablosu düğüme eğik çizgiyle bağlanır, son 1,5 mm'si çizilmez
                start = ShortenAtTee(page!, w.From, start, end);
                end = ShortenAtTee(page!, w.To, end, start);
            }
            sink.DrawLine(start, end, new StrokeStyle(color, DrawingStyles.WireLine));
            var wireData = page?.FindWireData(w.From, w.To);
            var label = page is null ? wireData?.Number ?? string.Empty : layout.WireText(page, w, wireData);
            if (label.Length > 0)
            {
                var data = wireData ?? new Devices.WireData { A = w.From, B = w.To };
                var t = layout.WireNumber(w, data, text: label);
                sink.DrawText(t.Text, t.Position, t.Height, Colors.Text, t.Align);
                if (layout.Display.WireNumberTick)
                {
                    var p = AnnotationLayout.WirePoint(w, data);
                    sink.DrawLine(p + new Point2D(-0.9, -0.9), p + new Point2D(0.9, 0.9), new StrokeStyle(color, DrawingStyles.ThinLine));
                }
            }
            if (layout.Display.ShowWireColor && page is not null && Network is not null && Network.WireColor(page, w) is { Length: > 0 } wireColor)
            {
                // Renk numaranın karşı yanında (yatayda altta, dikeyde solda), küçük yazıyla
                var data = wireData ?? new Devices.WireData { A = w.From, B = w.To };
                var c = layout.WireNumber(w, data, flipped: !data.NumberFlipped, text: wireColor);
                sink.DrawText(c.Text, c.Position, c.Height * 0.85, Colors.Text, c.Align);
            }
        }
    }

    /// <summary>EPLAN T düğümünün dal kolu uzunluğu (mm).</summary>
    private const double TeeKink = 1.5;

    /// <summary>T düğümünün dalı (karşısı açık olmayan yön) ve eğik çizginin gideceği ana kol.</summary>
    private static (PinDirection BranchDirection, Point2D Branch, Point2D Main)? TeeArms(JunctionObject j)
    {
        if (j.Shape != JunctionShape.Tee)
        {
            return null;
        }
        var dirs = j.ActiveDirections;
        var branch = dirs.First(d => !dirs.Contains(CoordinateTransform.RotateDirection(d, 180)));
        var main = dirs.First(d => d != branch);
        return (branch, DirectionVector(branch), DirectionVector(main));
    }

    /// <summary>Kablo ucu bir EPLAN T düğümünün dalındaysa ucu dal boyunca kısaltır (eğik çizgi oraya bağlanır).</summary>
    private static Point2D ShortenAtTee(Pages.Page page, PinRef end, Point2D at, Point2D other)
    {
        if (page.Find(end.OwnerId) is JunctionObject j && TeeArms(j) is { } arms
            && end.PinId == arms.BranchDirection.ToString() && at.DistanceTo(other) > TeeKink * 2)
        {
            return at + arms.Branch * TeeKink;
        }
        return at;
    }

    private static Point2D DirectionVector(PinDirection d) => d switch
    {
        PinDirection.Left => new(-1, 0),
        PinDirection.Right => new(1, 0),
        PinDirection.Up => new(0, -1),
        _ => new(0, 1),
    };

    /// <summary>Klemens köprüleri: iki klemensin alt ucunda nokta, aralarında çizgi (potansiyel rengiyle).</summary>
    public void ComposeBridges(Pages.Page page, ISceneSink sink)
    {
        foreach (var b in page.TerminalBridges)
        {
            if (page.Find(b.A) is not DeviceObject a || page.Find(b.B) is not DeviceObject c)
            {
                continue;
            }
            var color = a.ConnectionPoints.Count > 0
                ? Colors.ForPotential(Network?.PotentialOf(new PinRef(a.Id, a.ConnectionPoints[0].Id))?.Kind)
                : Colors.Symbol;
            var p = Devices.TerminalStrips.BridgePoint(a);
            var q = Devices.TerminalStrips.BridgePoint(c);
            sink.DrawLine(p, q, new StrokeStyle(color, DrawingStyles.WireLine));
            sink.DrawEllipse(p, 0.6, 0.6, null, color);
            sink.DrawEllipse(q, 0.6, 0.6, null, color);
        }
    }

    /// <summary>Ağ bilgisi olmadan (tek renk) kablo çizimi.</summary>
    public static void ComposeWires(IEnumerable<WireConnection> wires, ISceneSink sink) =>
        new SceneComposer(new Symbols.SymbolCatalog([])).ComposeWires(null, wires, sink);

    private void ComposePotential(PotentialObject p, ISceneSink sink, SceneComposerOptions options)
    {
        var color = Colors.ForPotential(p.PotentialKind);
        var stroke = new StrokeStyle(color, DrawingStyles.SymbolLine);
        var top = p.LocalToGlobal(new(0, -ConnectorGeometry.PotentialHeight));
        sink.DrawLine(p.Anchor, top, stroke);
        sink.DrawLine(p.LocalToGlobal(new(-ConnectorGeometry.PotentialBarHalf, -ConnectorGeometry.PotentialHeight)),
            p.LocalToGlobal(new(ConnectorGeometry.PotentialBarHalf, -ConnectorGeometry.PotentialHeight)), stroke);
        // Ad her zaman yatay ve işaretin dış tarafında okunur
        var h = Text.PotentialNameHeight;
        var outward = p.LocalToGlobal(new(0, -ConnectorGeometry.PotentialHeight - h * 0.8));
        sink.DrawText(p.Name, outward, h, color, TextAlign.Center, bold: true);
        if (options.ShowConnectionPoints)
        {
            var m = DrawingStyles.PinMarkerSize;
            sink.DrawEllipse(p.Anchor, m, m, new StrokeStyle(DrawingStyles.PinMarker, DrawingStyles.ThinLine));
        }
    }

    /// <summary>Tasarım pini: kutuya uzanan uç çizgisi, uçta küçük daire, bağlantı tanımı ve işlev rengi.</summary>
    private void ComposeDevicePin(DevicePinObject p, ISceneSink sink, SceneComposerOptions options)
    {
        var color = p.Function switch
        {
            PinFunction.Input => Colors.Signal,
            PinFunction.Output => Colors.Communication,
            PinFunction.Power or PinFunction.SupplyPositive => Colors.DcPositive,
            PinFunction.SupplyNegative => Colors.DcNegative,
            PinFunction.ProtectiveEarth => Colors.PE,
            _ => Colors.Symbol,
        };
        sink.DrawLine(p.Anchor, p.InnerEnd, new StrokeStyle(Colors.Symbol, DrawingStyles.SymbolLine));
        sink.DrawEllipse(p.Anchor, 0.7, 0.7, new StrokeStyle(color, DrawingStyles.ThinLine), DrawingStyles.White);
        var layout = Layout;
        var label = layout.DesignPinName(p);
        sink.DrawText(label.Text, label.Position, label.Height, color, label.Align, label.Bold, label.Rotation);
        if (layout.DesignPinDescription(p) is { } description)
        {
            sink.DrawText(description.Text, description.Position, description.Height, Colors.Text, description.Align, false, description.Rotation);
        }
        _ = options;
    }

    private void ComposePageLink(PageLinkObject link, ISceneSink sink, SceneComposerOptions options)
    {
        var color = Colors.ForPotential(Network?.PotentialOf(link.Pin.Ref)?.Kind);
        var stroke = new StrokeStyle(color, DrawingStyles.SymbolLine);
        const double len = ConnectorGeometry.LinkArrowLength, half = ConnectorGeometry.LinkArrowHalf;
        var targets = Network?.LinkDisplayTargets(link) ?? [];
        var textPos = link.LocalToGlobal(new(len + 1.5, 0));
        var align = link.Direction switch
        {
            PinDirection.Right => TextAlign.Right, // dönmüş: ok sola bakar
            PinDirection.Up or PinDirection.Down => TextAlign.Left,
            _ => TextAlign.Left,
        };
        if (link.Direction is PinDirection.Up or PinDirection.Down)
        {
            textPos += new Point2D(1.5, 0);
        }
        var h = Text.LinkHeight;
        if (Document?.Settings?.Display is { EplanPageLinks: true })
        {
            // EPLAN: dolu üçgen, akış yönüne (sağa / aşağı) bakar; metin "5.9 / AD"
            var outward = link.LocalToGlobal(new(1, 0)) - link.Anchor;
            var tipAtEnd = outward.X > 0.5 || outward.Y > 0.5;
            var (tip, b1, b2) = tipAtEnd
                ? (link.LocalToGlobal(new(len, 0)), link.LocalToGlobal(new(0, -half * 0.75)), link.LocalToGlobal(new(0, half * 0.75)))
                : (link.Anchor, link.LocalToGlobal(new(len, -half * 0.75)), link.LocalToGlobal(new(len, half * 0.75)));
            sink.DrawPolygon([tip, b1, b2], closed: true, stroke, color);
            // EPLAN çıktısındaki gibi her iki yanda "AD / 5.9": ad büyük, konum küçük. Gelen bağlantıda (sol kenar)
            // yazı okun sağında, iletkenin üzerinde durur (EPLAN'da iletken yazının içinden geçer).
            var refs = string.Join(" ", targets.Select(t => "/ " + t.ToString().TrimStart('/')));
            var rh = Text.CrossReferenceHeight;
            double W(string t, double height) => t.Length * height * GeometryConstants.AverageCharWidthRatio;
            var start = align == TextAlign.Right ? link.Anchor + new Point2D(0.6, 0) : textPos;
            sink.DrawText(link.Name, start, h, Colors.Reference, TextAlign.Left);
            if (refs.Length > 0)
            {
                sink.DrawText(refs, start + new Point2D(W(link.Name, h) + h * 0.6, 0), rh, Colors.CrossReference, TextAlign.Left);
            }
        }
        else
        {
            sink.DrawPolygon(
            [
                link.LocalToGlobal(new(0, -half)), link.LocalToGlobal(new(len - half, -half)), link.LocalToGlobal(new(len, 0)),
                link.LocalToGlobal(new(len - half, half)), link.LocalToGlobal(new(0, half)),
            ], closed: true, stroke);
            var text = targets.Count == 0 ? link.Name : $"{link.Name}  {string.Join(" ", targets)}";
            sink.DrawText(text, textPos, h, Colors.Text, align);
        }
        if (options.ShowConnectionPoints)
        {
            var m = DrawingStyles.PinMarkerSize;
            sink.DrawEllipse(link.Anchor, m, m, new StrokeStyle(DrawingStyles.PinMarker, DrawingStyles.ThinLine));
        }
    }

    private void ComposeSymbol(SymbolObject s, ISceneSink sink)
    {
        if (catalog.Find(s.SymbolId) is not { } def)
        {
            // Bilinmeyen sembol: yer tutucu kutu
            sink.DrawRectangle(Editing.ObjectBounds.SymbolBounds(s, catalog), new StrokeStyle(DrawingStyles.PinMarker, DrawingStyles.ThinLine, true));
            return;
        }

        foreach (var prim in def.Primitives)
        {
            var stroke = new StrokeStyle(Colors.Symbol, DrawingStyles.SymbolLine * s.Scale, prim.Dashed);
            switch (prim)
            {
                case LinePrimitive l:
                    sink.DrawLine(s.LocalToGlobal(new(l.X1, l.Y1)), s.LocalToGlobal(new(l.X2, l.Y2)), stroke);
                    break;
                case RectPrimitive r:
                    var rect = CoordinateTransform.TransformBounds(new Rect2D(r.X, r.Y, r.Width, r.Height), s.Position, s.Rotation, s.Scale);
                    sink.DrawRectangle(rect, stroke, r.Filled ? Colors.Symbol : null);
                    break;
                case CirclePrimitive c:
                    var radius = c.Radius * s.Scale;
                    sink.DrawEllipse(s.LocalToGlobal(new(c.CenterX, c.CenterY)), radius, radius, stroke, c.Filled ? Colors.Symbol : null);
                    break;
                case ArcPrimitive a:
                    sink.DrawArc(s.LocalToGlobal(new(a.CenterX, a.CenterY)), a.Radius * s.Scale, a.StartAngle + s.Rotation, a.SweepAngle, stroke);
                    break;
                case PolygonPrimitive poly:
                    var pts = poly.Vertices().Select(v => s.LocalToGlobal(v)).ToList();
                    sink.DrawPolygon(pts, poly.Closed, stroke, poly.Filled ? stroke.Color : null);
                    break;
                case ImagePrimitive img:
                    var box = CoordinateTransform.TransformBounds(new Rect2D(img.X, img.Y, img.Width, img.Height), s.Position, s.Rotation, s.Scale);
                    if (img.Bytes() is not { Length: > 0 } data || !sink.DrawImageData(img.CacheKey, data, box))
                    {
                        sink.DrawRectangle(box, new StrokeStyle(DrawingStyles.MidGray, DrawingStyles.ThinLine, Dashed: true));
                    }
                    break;
                case TextPrimitive t:
                    var text = s is DeviceObject device && t.Text.Contains('{') ? ResolveFields(t.Text, device) : t.Text;
                    sink.DrawText(text, s.LocalToGlobal(new(t.X, t.Y)), t.Height * s.Scale, Colors.Symbol,
                        t.LeftAligned ? TextAlign.Left : t.RightAligned ? TextAlign.Right : TextAlign.Center, false, t.Rotation);
                    break;
            }
        }
    }

    private void ComposeDeviceAnnotations(DeviceObject d, ISceneSink sink, SceneComposerOptions options)
    {
        var layout = Layout;
        if (layout.DeviceLabel(d) is { } label)
        {
            for (var i = 0; i < label.Lines.Count; i++)
            {
                var line = label.Lines[i];
                // Etiket, işlev metni ve çapraz referans ayrı renklerde (EPLAN: mavi, siyah, yeşil)
                var color = i == 0 ? Colors.Reference : line.Height == Text.DescriptionHeight && i == 1 && !string.IsNullOrWhiteSpace(d.Description)
                    ? Colors.Text : Colors.CrossReference;
                sink.DrawText(line.Text, line.Position, line.Height, color, line.Align, line.Bold);
            }
        }
        ComposeContactMirror(d, layout, sink);
        if (options.ShowConnectionPoints)
        {
            var m = DrawingStyles.PinMarkerSize;
            foreach (var pin in d.GetGlobalPins())
            {
                sink.DrawEllipse(pin.Position, m, m, new StrokeStyle(DrawingStyles.PinMarker, DrawingStyles.ThinLine));
            }
        }
        if (options.ShowPinLabels)
        {
            foreach (var t in layout.PinLabels(d))
            {
                sink.DrawText(t.Text, t.Position, t.Height, Colors.PinText, t.Align, false, t.Rotation);
            }
        }
        foreach (var t in layout.PinFunctionTexts(d))
        {
            sink.DrawText(t.Text, t.Position, t.Height, Colors.Text, t.Align, false, t.Rotation);
        }
    }

    /// <summary>
    /// Grafik kontak aynası: bobinin etiketinin altında her kontak yolu için küçük kontak resmi,
    /// iki yanında uç numaraları ve yeşil /sayfa.kolon konumu.
    /// </summary>
    private void ComposeContactMirror(DeviceObject d, AnnotationLayout layout, ISceneSink sink)
    {
        var rows = layout.ContactMirrorRows(d);
        if (layout.ContactMirrorOrigin(d, rows) is not { } origin)
        {
            return;
        }
        var h = Text.PinHeight;
        var stroke = new StrokeStyle(Colors.Symbol, DrawingStyles.ThinLine);
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var c = origin + new Point2D(0, i * AnnotationLayout.MirrorRowStep);
            if (row.Text is { } text)
            {
                sink.DrawText(text, c + new Point2D(-3, 0), h, Colors.PinText, TextAlign.Right);
                sink.DrawText(row.Location, c + new Point2D(-2, 0), h, Colors.CrossReference, TextAlign.Left);
                continue;
            }
            // Yatay mini kontak: sol uç, bıçak, sağ uç (NC'de sabit kontak çentiği)
            sink.DrawLine(c + new Point2D(-3, 0), c + new Point2D(-1, 0), stroke);
            sink.DrawLine(c + new Point2D(1, 0), c + new Point2D(3, 0), stroke);
            if (row.Nc)
            {
                sink.DrawLine(c + new Point2D(1, 0), c + new Point2D(1, 1.2), stroke);
                sink.DrawLine(c + new Point2D(-1, 0), c + new Point2D(1.4, 1.2), stroke);
            }
            else
            {
                sink.DrawLine(c + new Point2D(-1, 0), c + new Point2D(1.2, -1.2), stroke);
            }
            sink.DrawText(row.PinA, c + new Point2D(-3.6, 0), h, Colors.PinText, TextAlign.Right);
            sink.DrawText(row.PinB, c + new Point2D(3.6, 0), h, Colors.PinText, TextAlign.Left);
            var after = 3.6 + Math.Max(1, row.PinB.Length) * h * GeometryConstants.AverageCharWidthRatio + 1;
            sink.DrawText(row.Location, c + new Point2D(after, 0), h, Colors.CrossReference, TextAlign.Left);
        }
    }

    /// <summary>Sembol metnindeki {Reference}, {Description}, {Pin:id}, {CrossReference} alanlarını doldurur.</summary>
    private string ResolveFields(string text, DeviceObject d) =>
        FieldPattern.Replace(text, m => m.Groups[1].Value switch
        {
            "Reference" => d.Reference,
            "Description" => d.Description,
            "Pin" when m.Groups[2].Success => d.PinLabel(m.Groups[2].Value),
            "CrossReference" => string.Join(" ", CrossReferenceLines(d)),
            _ => m.Value,
        });

    private static readonly System.Text.RegularExpressions.Regex FieldPattern =
        new(@"\{(Reference|Description|Pin|CrossReference)(?::([^}]+))?\}", System.Text.RegularExpressions.RegexOptions.Compiled);

    private IReadOnlyList<string> CrossReferenceLines(DeviceObject d) => Layout.CrossReferenceLines(d);

    /// <summary>
    /// Kablo tanımı: tellerin üzerinden geçen ince çizgi, bitiş ucunda "-W1" ve "tip 4G2,5 · 25 m"; her kesişmede damar
    /// adı (BN, BK, GNYE ya da 1, 2…). Yedek damar sayısı etikette "(+1 yedek)".
    /// </summary>
    private void ComposeCable(CableObject cable, ISceneSink sink)
    {
        sink.DrawLine(cable.Start, cable.End, new StrokeStyle(Colors.Text, 0.25));
        var right = cable.End.X >= cable.Start.X;
        var align = right ? TextAlign.Left : TextAlign.Right;
        var x = cable.End.X + (right ? 1.2 : -1.2);
        var y = cable.End.Y;
        var t = Text;
        sink.DrawText(cable.Reference, new Point2D(x, y), t.ReferenceHeight, Colors.Reference, align, bold: true);
        IReadOnlyList<Network.CableCore> cores = [];
        var page = Document?.Pages.FirstOrDefault(p => p.Objects.Contains(cable));
        if (Network is not null && Document is not null && page is not null)
        {
            cores = Core.Network.CableCores.Of(Document, Network, page, cable);
        }
        var spare = cores.Count(c => c.IsSpare);
        var line = string.Join("  ", new[]
        {
            string.Join(' ', new[] { cable.CableType.Trim(), cable.Specification }.Where(s => s.Length > 0)),
            cable.Length.Trim().Length > 0 ? $"{cable.Length.Trim()} m" : "",
            spare > 0 ? $"(+{spare} {Pages.OutputText.T(Document, "yedek")})" : "",
        }.Where(s => s.Length > 0));
        sink.DrawText(line, new Point2D(x, y + t.ReferenceHeight + 0.6), t.DescriptionHeight, Colors.Text, align);
        foreach (var core in cores.Where(c => c.At is not null))
        {
            var at = core.At!.Value;
            var color = core.Name == "?" ? Colors.Error : Colors.PinText;
            sink.DrawText(core.Name, new Point2D(at.X + 0.7, at.Y - t.PinHeight / 2 - 0.7), t.PinHeight, color);
        }
    }
}
