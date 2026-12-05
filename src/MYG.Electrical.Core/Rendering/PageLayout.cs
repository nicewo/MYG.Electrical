using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Rendering;

/// <summary>
/// Sayfa çerçevesi ve antet ölçüleri. İki biçim: Klasik (ISO 5457 / 7200 esinli, cilt paylı, 24 mm antet) ve
/// EPLAN (kenardan 5 mm, tam genişlik kolon şeridi, 14 mm antet — EPLAN çıktılarındaki gibi).
/// </summary>
public static class PageLayout
{
    public const double BindingMargin = 20.0;
    public const double Margin = 10.0;
    public const double TitleBlockHeight = 24.0;
    public const double ColumnCount = 10;
    public const double ColumnStripHeight = 5.0;

    public const double EplanMargin = 5.0;
    public const double EplanTitleBlockHeight = 14.0;
    public const double EplanColumnStripHeight = 4.0;

    public static double TitleBlockHeightOf(FrameStyle style) => style == FrameStyle.Eplan ? EplanTitleBlockHeight : TitleBlockHeight;

    public static double ColumnStripHeightOf(FrameStyle style) => style == FrameStyle.Eplan ? EplanColumnStripHeight : ColumnStripHeight;

    public static Rect2D Frame(Page page, FrameStyle style) => style == FrameStyle.Eplan
        ? new(EplanMargin, EplanMargin, page.Width - 2 * EplanMargin, page.Height - 2 * EplanMargin)
        : new(BindingMargin, Margin, page.Width - BindingMargin - Margin, page.Height - 2 * Margin);

    public static Rect2D TitleBlock(Page page, FrameStyle style)
    {
        var f = Frame(page, style);
        var h = TitleBlockHeightOf(style);
        return new Rect2D(f.Left, f.Bottom - h, f.Width, h);
    }

    /// <summary>X konumunun bulunduğu kolon (çerçevedeki şeritte 0–9 olarak yazılan).</summary>
    public static int ColumnAt(Page page, double x, FrameStyle style)
    {
        var f = Frame(page, style);
        var width = f.Width / ColumnCount;
        return (int)Math.Clamp(Math.Floor((x - f.Left) / width), 0, ColumnCount - 1);
    }

    /// <summary>Çizim yapılabilir alan (çerçeve içi, antet ve kolon şeridi hariç).</summary>
    public static Rect2D DrawingArea(Page page, FrameStyle style)
    {
        var f = Frame(page, style);
        var strip = ColumnStripHeightOf(style);
        return new Rect2D(f.Left, f.Top + strip, f.Width, f.Height - TitleBlockHeightOf(style) - strip);
    }
}
