using System.Text.Json.Serialization;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;

namespace MYG.Electrical.Core.Model;

/// <summary>DIN ray profili (TS35).</summary>
public enum RailProfile
{
    /// <summary>TS35 × 7,5 mm (standart).</summary>
    Ts35x75,

    /// <summary>TS35 × 15 mm (derin).</summary>
    Ts35x15,
}

/// <summary>
/// Pano yerleşim sayfasının dikdörtgen nesnelerinin ortak tabanı. Konum ve boyutlar KAĞIT mm'sidir
/// (gerçek ölçü = kağıt × sayfa ölçeği); gerçek ölçüler sayfa ölçeğiyle birlikte
/// <see cref="Cabinet.PanelGeometry"/> üzerinden okunur.
/// </summary>
public abstract class PanelBox : DrawingObject
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }

    [JsonIgnore]
    public Rect2D Bounds => new(X, Y, Width, Height);

    [JsonIgnore]
    public double Right => X + Width;

    [JsonIgnore]
    public double Bottom => Y + Height;

    public override Point2D Anchor => Bounds.Center;
    public override Point2D SnapPoint => new(X, Y);

    public override void Move(double dx, double dy)
    {
        X += dx;
        Y += dy;
    }

    /// <summary>90° döndürmede en/boy yer değiştirir (merkez sabit).</summary>
    protected void RotateBy(double value)
    {
        if (CoordinateTransform.NormalizeRotation(value) % 180 == 0)
        {
            return;
        }
        var c = Anchor;
        (Width, Height) = (Height, Width);
        X = c.X - Width / 2;
        Y = c.Y - Height / 2;
    }

    protected T CopyBox<T>(T target) where T : PanelBox
    {
        target.X = X;
        target.Y = Y;
        target.Width = Width;
        target.Height = Height;
        return target;
    }
}

/// <summary>Pano (kasa) ve montaj plakası. Sayfada tek olur; gerçek ölçüler mm olarak burada saklanır.</summary>
public sealed class PanelEnclosureObject : PanelBox
{
    public string Name { get; set; } = "Pano";

    /// <summary>Gerçek dış ölçüler (mm). Kağıt boyutu = gerçek / sayfa ölçeği.</summary>
    public double RealWidthMm { get; set; }
    public double RealHeightMm { get; set; }
    public double DepthMm { get; set; }

    /// <summary>Montaj plakasının pano kenarından içeri payı (mm, her kenarda).</summary>
    public double PlateInsetMm { get; set; } = 30;

    /// <summary>Kağıt mm / gerçek mm (1 / ölçek).</summary>
    [JsonIgnore]
    public double PaperPerMm => RealWidthMm > 0 ? Width / RealWidthMm : 0;

    [JsonIgnore]
    public double PlateWidthMm => Math.Max(0, RealWidthMm - 2 * PlateInsetMm);

    [JsonIgnore]
    public double PlateHeightMm => Math.Max(0, RealHeightMm - 2 * PlateInsetMm);

    /// <summary>Montaj plakası (kağıt mm).</summary>
    [JsonIgnore]
    public Rect2D PlateBounds
    {
        get
        {
            var inset = PlateInsetMm * PaperPerMm;
            return new Rect2D(X + inset, Y + inset, Math.Max(0, Width - 2 * inset), Math.Max(0, Height - 2 * inset));
        }
    }

    public override DrawingObject CloneWithNewId() => CopyBox(new PanelEnclosureObject
    {
        Name = Name, RealWidthMm = RealWidthMm, RealHeightMm = RealHeightMm, DepthMm = DepthMm, PlateInsetMm = PlateInsetMm,
    });
}

/// <summary>DIN ray (TS35). Kısa kenar ray genişliğidir (35 mm / ölçek), uzun kenar uzunluk.</summary>
public sealed class PanelRailObject : PanelBox, IRotatable
{
    public RailProfile Profile { get; set; } = RailProfile.Ts35x75;

    double IRotatable.Rotation
    {
        get => 0;
        set => RotateBy(value);
    }

    [JsonIgnore]
    public bool IsHorizontal => Width >= Height;

    [JsonIgnore]
    public string ProfileText => Profile == RailProfile.Ts35x15 ? "TS35 x 15" : "TS35 x 7,5";

    public override DrawingObject CloneWithNewId() => CopyBox(new PanelRailObject { Profile = Profile });
}

/// <summary>Kablo kanalı. Önden görünüşte görünen yüz <see cref="FaceMm"/> (ör. 40x60'ta 40), derinlik <see cref="DepthMm"/>.</summary>
public sealed class PanelDuctObject : PanelBox, IRotatable
{
    public double FaceMm { get; set; } = 40;
    public double DepthMm { get; set; } = 60;

    double IRotatable.Rotation
    {
        get => 0;
        set => RotateBy(value);
    }

    [JsonIgnore]
    public bool IsHorizontal => Width >= Height;

    [JsonIgnore]
    public string SizeText => $"{FaceMm:0.#}x{DepthMm:0.#}";

    public override DrawingObject CloneWithNewId() => CopyBox(new PanelDuctObject { FaceMm = FaceMm, DepthMm = DepthMm });
}

/// <summary>Panoya yerleştirilmiş cihaz: şemadaki cihazın (etiket) fiziksel karşılığı.</summary>
public sealed class PanelDeviceObject : PanelBox, IRotatable
{
    /// <summary>Şemadaki cihaz etiketi (ör. -Q1); <see cref="DeviceRecord.Reference"/> ile eşleşir.</summary>
    public string Reference { get; set; } = string.Empty;

    /// <summary>Çizimde ikinci satır: model veya açıklama.</summary>
    public string Caption { get; set; } = string.Empty;

    public MountType Mount { get; set; } = MountType.DinRail;

    /// <summary>Montaj yüzeyinden yukarı yükseklik (mm).</summary>
    public double DepthMm { get; set; }

    /// <summary>Cihaz 90° çevrilmiş mi (düşey raya takılı ya da döndürülmüş): genişlik/yükseklik yer değiştirmiştir.</summary>
    public bool Turned { get; set; }

    double IRotatable.Rotation
    {
        get => 0;
        set
        {
            if (CoordinateTransform.NormalizeRotation(value) % 180 != 0)
            {
                Turned = !Turned;
            }
            RotateBy(value);
        }
    }

    /// <summary>İstenen yöne getirir (yatay rayda çevrilmemiş, düşey rayda çevrilmiş); merkez değişebilir, çağıran konumlar.</summary>
    public void Face(bool turned)
    {
        if (Turned == turned)
        {
            return;
        }
        (Width, Height) = (Height, Width);
        Turned = turned;
    }

    public override DrawingObject CloneWithNewId() => CopyBox(new PanelDeviceObject
    {
        Reference = Reference, Caption = Caption, Mount = Mount, DepthMm = DepthMm, Turned = Turned,
    });
}

/// <summary>İki nokta arası ölçü (yatay ya da düşey). Değer gerçek mm'dir ve ölçek değişince korunur.</summary>
public sealed class PanelDimensionObject : DrawingObject
{
    public double X1 { get; set; }
    public double Y1 { get; set; }
    public double X2 { get; set; }
    public double Y2 { get; set; }

    /// <summary>Gösterilen gerçek ölçü (mm).</summary>
    public double ValueMm { get; set; }

    [JsonIgnore]
    public Point2D Start => new(X1, Y1);

    [JsonIgnore]
    public Point2D End => new(X2, Y2);

    [JsonIgnore]
    public bool IsHorizontal => Math.Abs(X2 - X1) >= Math.Abs(Y2 - Y1);

    public override Point2D Anchor => new((X1 + X2) / 2, (Y1 + Y2) / 2);
    public override Point2D SnapPoint => Start;

    public override void Move(double dx, double dy)
    {
        X1 += dx;
        Y1 += dy;
        X2 += dx;
        Y2 += dy;
    }

    public override DrawingObject CloneWithNewId() => new PanelDimensionObject { X1 = X1, Y1 = Y1, X2 = X2, Y2 = Y2, ValueMm = ValueMm };
}

/// <summary>
/// Şemadaki bağlantıyı pano sayfasında gösteren çizgi (iki cihaz merkezi arası). "Bağlantıları göster" ile üretilir,
/// cihazlar taşınınca yeniden üretilir; yerleşimin parçası değildir.
/// </summary>
public sealed class PanelLinkObject : DrawingObject
{
    public double X1 { get; set; }
    public double Y1 { get; set; }
    public double X2 { get; set; }
    public double Y2 { get; set; }

    /// <summary>İki cihaz arasındaki kablo sayısı.</summary>
    public int Count { get; set; } = 1;

    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;

    [JsonIgnore]
    public Point2D Start => new(X1, Y1);

    [JsonIgnore]
    public Point2D End => new(X2, Y2);

    public override Point2D Anchor => new((X1 + X2) / 2, (Y1 + Y2) / 2);
    public override Point2D SnapPoint => Start;

    public override void Move(double dx, double dy)
    {
        X1 += dx;
        Y1 += dy;
        X2 += dx;
        Y2 += dy;
    }

    public override DrawingObject CloneWithNewId() => new PanelLinkObject { X1 = X1, Y1 = Y1, X2 = X2, Y2 = Y2, Count = Count, From = From, To = To };
}
