using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Editing;

/// <summary>Nesnelerin global sınırları ve isabet testleri.</summary>
public static class ObjectBounds
{
    private const double SymbolFallbackHalfSize = 5.0;

    public static Rect2D Get(DrawingObject obj, ISymbolCatalog catalog) => obj switch
    {
        LineObject l => Rect2D.FromPoints(l.Start, l.End),
        RectangleObject r => r.Bounds,
        PanelBox p => p.Bounds,
        PanelDimensionObject d => Rect2D.FromPoints(d.Start, d.End).Inflate(2),
        PanelLinkObject k => Rect2D.FromPoints(k.Start, k.End).Inflate(1),
        CableObject c => CableBounds(c),
        ImageObject i => i.Bounds,
        TextObject t => TextBounds(t),
        FieldObject f => FieldBounds(f, null),
        JunctionObject j => JunctionBounds(j),
        SinglePinObject c => ConnectorBounds(c),
        SymbolObject s => SymbolBounds(s, catalog),
        _ => Rect2D.Empty,
    };

    /// <summary>Kablo etiketinin yaklaşık alanı (bitiş ucunda iki satır).</summary>
    private static Rect2D CableLabel(CableObject c)
    {
        var right = c.End.X >= c.Start.X;
        const double w = 30, h = 7;
        return right ? new Rect2D(c.End.X + 1, c.End.Y - 3, w, h) : new Rect2D(c.End.X - 1 - w, c.End.Y - 3, w, h);
    }

    private static Rect2D CableBounds(CableObject c) => Rect2D.FromPoints(c.Start, c.End).Union(CableLabel(c));

    public static Rect2D SymbolBounds(SymbolObject s, ISymbolCatalog catalog)
    {
        var local = catalog.Find(s.SymbolId)?.LocalBounds
            ?? new Rect2D(-SymbolFallbackHalfSize, -SymbolFallbackHalfSize, 2 * SymbolFallbackHalfSize, 2 * SymbolFallbackHalfSize);
        return CoordinateTransform.TransformBounds(local, s.Position, s.Rotation, s.Scale);
    }

    /// <summary>Junction: noktanın kendisi + aktif yönlerdeki kısa gösterge çizgileri.</summary>
    public static Rect2D JunctionBounds(JunctionObject j)
    {
        var r = Math.Max(j.Size / 2, Rendering.DrawingStyles.JunctionStubLength / 2);
        return new Rect2D(j.X - r, j.Y - r, 2 * r, 2 * r);
    }

    /// <summary>Potansiyel / sayfa bağlantısı: işaret + ad metni (yaklaşık).</summary>
    public static Rect2D ConnectorBounds(SinglePinObject c)
    {
        if (c is PageLinkObject link)
        {
            return PageLinkBounds(link);
        }
        var textWidth = Math.Max(2, c.Name.Length) * Rendering.ConnectorGeometry.NameHeight * GeometryConstants.AverageCharWidthRatio;
        var local = c switch
        {
            PotentialObject => new Rect2D(-Math.Max(2.5, textWidth / 2), -Rendering.ConnectorGeometry.PotentialHeight - Rendering.ConnectorGeometry.NameHeight - 1,
                Math.Max(5, textWidth), Rendering.ConnectorGeometry.PotentialHeight + Rendering.ConnectorGeometry.NameHeight + 1),
            _ => new Rect2D(-1, -1, 2 + Math.Max(2, c.Name.Length) * Rendering.DrawingStyles.PinTextHeight * GeometryConstants.AverageCharWidthRatio + 1, DevicePinObject.LeadLength + 1),
        };
        // Metin döndürülmez; sınır yaklaşık olarak işaretle birlikte döner.
        return CoordinateTransform.TransformBounds(local, c.Anchor, c.Rotation);
    }

    /// <summary>Sayfa bağlantısı: ok + yazının çizildiği taraf. Metin dönmediği için global hesaplanır.</summary>
    private static Rect2D PageLinkBounds(PageLinkObject link)
    {
        // Karşı uç referansı burada bilinmiyor: yazının büyüdüğü yöne pay bırakılır
        const double refMargin = 8;
        var arrow = Rendering.PageLinkLayout.ArrowBounds(link, false);
        var result = arrow;
        var centerX = (arrow.Left + arrow.Right) / 2;
        foreach (var eplan in new[] { false, true })
        {
            // Çizim boyundan biraz büyük (NameHeight) alınır: sayfaya sığma payı değişmesin
            var size = new Pages.TextSettings { LinkHeight = Rendering.ConnectorGeometry.NameHeight };
            var name = Rendering.PageLinkLayout.Texts(link, [], size, eplan)[0];
            var b = name.Bounds;
            var centered = Math.Abs((b.Left + b.Right) / 2 - centerX) < 0.01;
            var left = centered ? refMargin / 2 : name.Align == Rendering.TextAlign.Right ? refMargin : 0;
            var right = centered ? refMargin / 2 : name.Align == Rendering.TextAlign.Right ? 0 : refMargin;
            result = result.Union(Rect2D.FromPoints(new(b.Left - left, b.Top), new(b.Right + right, b.Bottom)));
        }
        return result;
    }

    /// <summary>Metin sınırı tahmini: (X,Y) hizalamaya göre sol / orta / sağ uç, dikeyde orta.</summary>
    public static Rect2D TextBounds(TextObject t)
    {
        // Çok satırlı metin de hesaba katılır
        var local = Rendering.AnnotationLayout.TextBounds(t.Text, Point2D.Zero, t.Height, t.Align, t.Bold);
        return CoordinateTransform.TransformBounds(local, t.Anchor, t.Rotation);
    }

    /// <summary>
    /// Bilgi alanı sınırı. Metin uzunluğu proje bilinmiyorsa en az etiket adı kadar sayılır; logo alanı
    /// yüksekliği kadar kare bir kutudur.
    /// </summary>
    public static Rect2D FieldBounds(FieldObject f, Pages.ProjectDocument? doc)
    {
        if (f.IsLogo)
        {
            return new Rect2D(f.X + AlignedLeft(f.Align, f.Height), f.Y - f.Height / 2, f.Height, f.Height);
        }
        var value = doc is null ? string.Empty : Pages.TitleBlockFields.ResolveField(doc, null, f.Field);
        var text = doc is null && f.RenderedText is { Length: > 0 } rendered
            ? rendered
            : f.Compose(value.Length > 0 ? value : $"[{Pages.TitleBlockFields.LabelOf(f.Field)}]");
        var width = Math.Max(4, text.Length) * f.Height * GeometryConstants.AverageCharWidthRatio * (f.Bold ? 1.08 : 1);
        return new Rect2D(f.X + AlignedLeft(f.Align, width), f.Y - f.Height / 2, width, f.Height);
    }

    private static double AlignedLeft(Rendering.TextAlign align, double width) => align switch
    {
        Rendering.TextAlign.Center => -width / 2,
        Rendering.TextAlign.Right => -width,
        _ => 0,
    };

    /// <summary>Noktanın nesneye isabet edip etmediği (tolerans mm).</summary>
    public static bool HitTest(DrawingObject obj, Point2D p, double tolerance, ISymbolCatalog catalog) => obj switch
    {
        LineObject l => CoordinateTransform.DistanceToSegment(p, l.Start, l.End) <= tolerance + l.Thickness / 2,
        RectangleObject r => HitRectangleOutline(r.Bounds, p, tolerance),
        PanelEnclosureObject e => HitRectangleOutline(e.Bounds, p, tolerance),
        PanelDimensionObject d => CoordinateTransform.DistanceToSegment(p, d.Start, d.End) <= tolerance + 1,
        PanelLinkObject k => CoordinateTransform.DistanceToSegment(p, k.Start, k.End) <= tolerance + 0.5,
        CableObject c => CoordinateTransform.DistanceToSegment(p, c.Start, c.End) <= tolerance + 0.5 || CableLabel(c).Inflate(tolerance).Contains(p),
        JunctionObject j => JunctionBounds(j).Inflate(tolerance).Contains(p),
        _ => Get(obj, catalog).Inflate(tolerance).Contains(p),
    };

    /// <summary>Nesne alana değiyor mu (kesişme seçimi).</summary>
    public static bool Touches(DrawingObject obj, Rect2D area, ISymbolCatalog catalog) => obj switch
    {
        LineObject l => LabelArranger.ClippedLength(area, l.Start, l.End) > 0 || area.Contains(l.Start),
        RectangleObject r => area.Contains(r.Bounds) || Edges(r.Bounds).Any(e => LabelArranger.ClippedLength(area, e.A, e.B) > 0),
        PanelEnclosureObject e => area.Contains(e.Bounds) || Edges(e.Bounds).Any(x => LabelArranger.ClippedLength(area, x.A, x.B) > 0),
        _ => area.IntersectsWith(Get(obj, catalog)),
    };

    private static IEnumerable<(Point2D A, Point2D B)> Edges(Rect2D r)
    {
        yield return (new(r.Left, r.Top), new(r.Right, r.Top));
        yield return (new(r.Right, r.Top), new(r.Right, r.Bottom));
        yield return (new(r.Left, r.Bottom), new(r.Right, r.Bottom));
        yield return (new(r.Left, r.Top), new(r.Left, r.Bottom));
    }

    private static bool HitRectangleOutline(Rect2D r, Point2D p, double tol)
    {
        if (!r.Inflate(tol).Contains(p))
        {
            return false;
        }
        var inner = r.Inflate(-tol);
        return inner.Width <= 0 || inner.Height <= 0 || !inner.Contains(p);
    }
}
