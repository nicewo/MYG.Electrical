using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>Kablo kanalı ölçüsü (görünen yüz × derinlik, mm).</summary>
public readonly record struct DuctSize(double Face, double Depth)
{
    public string Label => $"{Face.ToString("0.#", CultureInfo.InvariantCulture)}x{Depth.ToString("0.#", CultureInfo.InvariantCulture)}";

    /// <summary>"40x60", "40 x 60" veya "40×60" yazımını çözer.</summary>
    public static bool TryParse(string? text, out DuctSize size)
    {
        size = default;
        var parts = (text ?? string.Empty).Replace(',', '.').Split(['x', 'X', '×', '*'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2
            && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var face) && face > 0
            && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var depth) && depth > 0)
        {
            size = new DuctSize(face, depth);
            return true;
        }
        return false;
    }
}

/// <summary>
/// Pano yerleşim sayfasının geometrisi: ölçek, kağıt ↔ gerçek ölçü dönüşümü, pano/ray/kanal nesnelerinin üretimi.
/// Nesne konum ve boyutları kağıt mm'sidir; gerçek mm = kağıt × <see cref="Page.PanelScale"/>.
/// </summary>
public static class PanelGeometry
{
    /// <summary>Gerçek ızgara (mm). Yakalama aralığı kağıtta bu değerin ölçeğe bölümüdür.</summary>
    public const double GridMm = 5;

    /// <summary>Ray ve kanal stok boyu (mm).</summary>
    public const double StockLengthMm = 2000;

    /// <summary>Kesim payı (mm, her parçada).</summary>
    public const double KerfMm = 2;

    public const double RailWidthMm = 35;

    /// <summary>
    /// Kullanılabilir ölçekler (1:n): ISO 5455 ana dizisi ve ara değerler, çizim kağıdı mümkün olduğunca
    /// doldursun diye sık. Hepsi için <see cref="Origin"/> ızgaranın katıdır (6·n tam sayı).
    /// </summary>
    public static readonly double[] Scales = [1, 1.5, 2, 2.5, 3, 4, 5, 6, 7.5, 8, 10, 12.5, 15, 20, 25, 30];

    /// <summary>Otomatik seçimde A4'te kalınacak en küçük ölçek (bundan küçük çizim okunmaz, A3'e geçilir).</summary>
    public const double MaxAutoScaleA4 = 25;

    /// <summary>Sık kullanılan kablo kanalı ölçüleri.</summary>
    public static readonly DuctSize[] CommonDucts =
    [
        new(20, 20), new(25, 25), new(25, 40), new(40, 40), new(40, 60), new(60, 60), new(60, 80), new(60, 100), new(80, 80), new(80, 100), new(100, 100),
    ];

    public static readonly DuctSize DefaultDuct = new(40, 60);

    /// <summary>Panonun sol üst köşesi (kağıt mm): ölçü çizgilerine yer kalır, 5'in katıdır.</summary>
    public static readonly Point2D Origin = new(30, 30);

    public static bool IsPanelPage(Page page) => page.Type == PageType.PanelLayout;

    /// <summary>Kapak/ön yüz yerleşimi sayfası.</summary>
    public static bool IsFrontPage(Page page) => page.Type == PageType.PanelLayout && page.PanelFront;

    public static PanelEnclosureObject? Enclosure(Page page) => page.Objects.OfType<PanelEnclosureObject>().FirstOrDefault();

    public static double Scale(Page page) => page.PanelScale > 0 ? page.PanelScale : 1;

    public static double ToReal(Page page, double paper) => paper * Scale(page);

    public static double ToPaper(Page page, double real) => real / Scale(page);

    /// <summary>Bu sayfada kağıt üzerindeki yakalama aralığı (gerçek 5 mm).</summary>
    public static double GridPaper(Page page) => GridMm / Scale(page);

    public static string ScaleText(double scale) => $"1:{scale.ToString("0.#", CultureInfo.InvariantCulture)}";

    /// <summary>Pano dikey uzunsa (yükseklik &gt; genişlik) kağıt dikey, değilse yatay.</summary>
    public static PageOrientation OrientationFor(double widthMm, double heightMm) =>
        heightMm > widthMm ? PageOrientation.Portrait : PageOrientation.Landscape;

    /// <summary>
    /// Kağıt ve ölçek: önce A4 (yazıcıdan çıkar), panonun sığdığı en büyük çizim (en küçük ölçek sayısı).
    /// 1:25'ten küçülmesi gerekirse A3, A2, A1 denenir. Kağıt yönü panonun şekline göre (<see cref="OrientationFor"/>).
    /// </summary>
    public static (PageFormat Format, double Scale) ChooseLayout(double widthMm, double heightMm, FrameStyle frame)
    {
        PageFormat[] formats = [PageFormat.A4, PageFormat.A3, PageFormat.A2, PageFormat.A1];
        var orientation = OrientationFor(widthMm, heightMm);
        foreach (var format in formats)
        {
            var probe = Page.Create("", PageType.PanelLayout, format, orientation);
            var limit = format == PageFormat.A4 ? MaxAutoScaleA4 : Scales[^1];
            if (BestScale(probe, widthMm, heightMm, frame) is { } scale && scale <= limit)
            {
                return (format, scale);
            }
        }
        return (PageFormat.A1, Scales[^1]);
    }

    /// <summary>Bu sayfada panonun sığdığı en büyük çizimin ölçeği; hiçbirinde sığmıyorsa null.</summary>
    public static double? BestScale(Page page, double widthMm, double heightMm, FrameStyle frame)
    {
        var (availW, availH) = Available(page, frame);
        foreach (var scale in Scales)
        {
            if (widthMm / scale <= availW && heightMm / scale <= availH)
            {
                return scale;
            }
        }
        return null;
    }

    /// <summary>Pano için kağıtta kalan yer (kağıt mm): sol/üstte ölçü çizgisi payı, sağ/altta ölçü yazısı payı.</summary>
    private static (double W, double H) Available(Page page, FrameStyle frame)
    {
        var area = PageLayout.DrawingArea(page, frame);
        return (area.Right - Origin.X - 15, area.Bottom - Origin.Y - 14);
    }

    /// <summary>Yeni pano yerleşim sayfası: ölçek ve kağıt boyu seçilir, pano nesnesi eklenir (henüz projeye değil).</summary>
    public static Page CreatePage(string name, double widthMm, double heightMm, double depthMm, FrameStyle frame)
    {
        var (format, scale) = ChooseLayout(widthMm, heightMm, frame);
        var page = Page.Create(name, PageType.PanelLayout, format, OrientationFor(widthMm, heightMm));
        page.PanelScale = scale;
        page.Objects.Add(CreateEnclosure(scale, widthMm, heightMm, depthMm));
        return page;
    }

    public static PanelEnclosureObject CreateEnclosure(double scale, double widthMm, double heightMm, double depthMm)
    {
        // Küçük kasalarda plaka payı 30 mm'den az olabilir (en çok kısa kenarın %15'i)
        var inset = Math.Min(30, Math.Floor(Math.Min(widthMm, heightMm) * 0.15 / 5) * 5);
        return new PanelEnclosureObject
        {
            Name = "Pano",
            X = Origin.X,
            Y = Origin.Y,
            Width = widthMm / scale,
            Height = heightMm / scale,
            RealWidthMm = widthMm,
            RealHeightMm = heightMm,
            DepthMm = depthMm,
            PlateInsetMm = Math.Max(0, inset),
        };
    }

    /// <summary>İki tıklamadan ray: baskın eksende, ray genişliğinde, ızgaraya oturmuş.</summary>
    public static PanelRailObject? CreateRail(Page page, Point2D a, Point2D b, RailProfile profile)
    {
        var (rect, horizontal) = Band(a, b, ToPaper(page, RailWidthMm));
        if (rect is not { } r || (horizontal ? r.Width : r.Height) < ToPaper(page, 10))
        {
            return null;
        }
        return new PanelRailObject { X = r.X, Y = r.Y, Width = r.Width, Height = r.Height, Profile = profile };
    }

    /// <summary>İki tıklamadan kablo kanalı (görünen yüz kalınlığında şerit).</summary>
    public static PanelDuctObject? CreateDuct(Page page, Point2D a, Point2D b, DuctSize size)
    {
        var (rect, horizontal) = Band(a, b, ToPaper(page, size.Face));
        if (rect is not { } r || (horizontal ? r.Width : r.Height) < ToPaper(page, 10))
        {
            return null;
        }
        return new PanelDuctObject { X = r.X, Y = r.Y, Width = r.Width, Height = r.Height, FaceMm = size.Face, DepthMm = size.Depth };
    }

    /// <summary>İki tıklamadan ölçü (yatay ya da düşey); sıfır uzunlukta null.</summary>
    public static PanelDimensionObject? CreateDimension(Page page, Point2D a, Point2D b)
    {
        var horizontal = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
        var end = horizontal ? new Point2D(b.X, a.Y) : new Point2D(a.X, b.Y);
        var length = horizontal ? Math.Abs(end.X - a.X) : Math.Abs(end.Y - a.Y);
        if (length < 1e-6)
        {
            return null;
        }
        return new PanelDimensionObject { X1 = a.X, Y1 = a.Y, X2 = end.X, Y2 = end.Y, ValueMm = Math.Round(ToReal(page, length)) };
    }

    /// <summary>
    /// Fare iki noktası arasında baskın eksende uzanan, verilen kalınlıkta şerit. Şeridin merkezi ilk tıklamanın
    /// enine konumundadır (ray/kanal çizgisi fare hizasından geçer).
    /// </summary>
    private static (Rect2D? Rect, bool Horizontal) Band(Point2D a, Point2D b, double thickness)
    {
        var horizontal = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
        if (horizontal)
        {
            var x = Math.Min(a.X, b.X);
            var w = Math.Abs(b.X - a.X);
            return (w > 0 ? new Rect2D(x, a.Y - thickness / 2, w, thickness) : null, true);
        }
        var y = Math.Min(a.Y, b.Y);
        var h = Math.Abs(b.Y - a.Y);
        return (h > 0 ? new Rect2D(a.X - thickness / 2, y, thickness, h) : null, false);
    }

    /// <summary>Gerçek uzunluk (mm, yuvarlanmış) — rayın/kanalın uzun kenarı.</summary>
    public static double RealLength(Page page, PanelBox box) => Math.Round(ToReal(page, Math.Max(box.Width, box.Height)));

    /// <summary>
    /// Sayfa ölçeğini değiştirir: pano başlangıcı sabit kalır, bütün pano nesneleri (ve gerçek ölçüleri) yeniden
    /// boyutlanır. Geri alınabilir komutla kullanılır.
    /// </summary>
    public static void Rescale(Page page, double fromScale, double toScale)
    {
        if (fromScale <= 0 || toScale <= 0 || fromScale == toScale)
        {
            page.PanelScale = toScale;
            return;
        }
        var k = fromScale / toScale;
        var o = Origin;
        double Map(double v, double origin) => Math.Round(origin + (v - origin) * k, 6);
        foreach (var obj in page.Objects)
        {
            switch (obj)
            {
                case PanelBox box:
                    box.X = Map(box.X, o.X);
                    box.Y = Map(box.Y, o.Y);
                    box.Width = Math.Round(box.Width * k, 6);
                    box.Height = Math.Round(box.Height * k, 6);
                    break;
                case PanelDimensionObject d:
                    d.X1 = Map(d.X1, o.X);
                    d.Y1 = Map(d.Y1, o.Y);
                    d.X2 = Map(d.X2, o.X);
                    d.Y2 = Map(d.Y2, o.Y);
                    break;
            }
        }
        page.PanelScale = toScale;
    }

    /// <summary>Pano seçilen ölçekte sayfaya sığıyor mu (ölçek değiştirmeden önce kontrol).</summary>
    public static bool Fits(Page page, double scale, FrameStyle frame)
    {
        if (Enclosure(page) is not { } e)
        {
            return true;
        }
        var (w, h) = Available(page, frame);
        return e.RealWidthMm / scale <= w && e.RealHeightMm / scale <= h;
    }
}
