using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Rendering;

/// <summary>Sayfa bağlantısı okunun yazı yeri. Çizim ve ölçüm aynı hesabı kullanır.</summary>
public static class PageLinkLayout
{
    /// <summary>Yazı bloğu ile ok arası boşluk (mm).</summary>
    private const double Gap = 1.5;

    /// <summary>İletkenin üstüne kaldırılan yazının çizgiden boşluğu (mm).</summary>
    private const double WireClearance = 0.6;

    /// <summary>Okun kapladığı alan. EPLAN üçgeni daha dardır.</summary>
    public static Rect2D ArrowBounds(PageLinkObject link, bool eplan)
    {
        var half = ConnectorGeometry.LinkArrowHalf * (eplan ? 0.75 : 1);
        return Rect2D.FromPoints(
            link.LocalToGlobal(new(0, -half)),
            link.LocalToGlobal(new(ConnectorGeometry.LinkArrowLength, half)));
    }

    /// <summary>
    /// Yazılar: EPLAN görünümünde ad ve (varsa) "/ sayfa.kolon" ayrı; diğer görünümde tek satır "ad  referanslar".
    /// İlk öğe her zaman adı içerir.
    /// </summary>
    public static IReadOnlyList<PlacedText> Texts(PageLinkObject link, IReadOnlyList<string> refs, TextSettings text, bool eplan)
    {
        var h = text.LinkHeight;
        var rh = text.CrossReferenceHeight;
        static double W(string t, double height) => t.Length * height * GeometryConstants.AverageCharWidthRatio;

        var name = link.Name;
        var suffix = string.Empty;
        if (eplan)
        {
            suffix = string.Join(" ", refs.Select(t => "/ " + t.TrimStart('/')));
        }
        else if (refs.Count > 0)
        {
            name = $"{name}  {string.Join(" ", refs)}";
        }

        var spacing = h * 0.6;
        var suffixWidth = suffix.Length > 0 ? spacing + W(suffix, rh) : 0;
        var width = W(name, h) + suffixWidth;
        var halfHeight = (suffix.Length > 0 ? Math.Max(h, rh) : h) / 2;

        var box = ArrowBounds(link, eplan);
        var anchor = link.Anchor;
        var centerX = (box.Left + box.Right) / 2;
        var centerY = (box.Top + box.Bottom) / 2;
        var wire = link.Direction;
        var side = link.TextSide;
        if (side == PageLinkTextSide.Auto)
        {
            side = wire switch
            {
                PinDirection.Left => PageLinkTextSide.Right,
                PinDirection.Right => PageLinkTextSide.Left,
                _ => PageLinkTextSide.Auto, // dikey kablo: okun ucunun sağ yanında
            };
        }

        // Kablonun tarafı elle seçildiyse yazı iletkenin yanına/üstüne alınır
        var liftedY = anchor.Y - halfHeight - WireClearance;
        var besideWireX = anchor.X + Gap;
        var (left, y) = side switch
        {
            PageLinkTextSide.Right => (box.Right + Gap, wire == PinDirection.Right ? liftedY : centerY),
            PageLinkTextSide.Left => (box.Left - Gap - width, wire == PinDirection.Left ? liftedY : centerY),
            PageLinkTextSide.Above => (wire == PinDirection.Up ? besideWireX : centerX - width / 2, box.Top - Gap - halfHeight),
            PageLinkTextSide.Below => (wire == PinDirection.Down ? besideWireX : centerX - width / 2, box.Bottom + Gap + halfHeight),
            _ => (besideWireX, link.LocalToGlobal(new(ConnectorGeometry.LinkArrowLength + Gap, 0)).Y),
        };

        // Solda blok sağ ucundan hizalanır: gerçek yazı genişliği tahminden farklı olsa da oka binmez
        var alignRight = side == PageLinkTextSide.Left;
        var align = alignRight ? TextAlign.Right : TextAlign.Left;
        var nameX = alignRight ? left + width - suffixWidth : left;
        var result = new List<PlacedText> { new(name, new Point2D(nameX, y), h, align, false) };
        if (suffix.Length > 0)
        {
            var suffixX = alignRight ? left + width : left + W(name, h) + spacing;
            result.Add(new PlacedText(suffix, new Point2D(suffixX, y), rh, align, false));
        }
        return result;
    }
}
