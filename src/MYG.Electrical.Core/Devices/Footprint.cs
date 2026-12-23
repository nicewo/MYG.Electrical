namespace MYG.Electrical.Core.Devices;

/// <summary>Cihazın pano içindeki montaj şekli.</summary>
/// <summary>Kapak kesim şekli.</summary>
public enum CutoutShape
{
    /// <summary>Girilmemiş: standart tahmin (22 mm buton ailesi, DIN ölçü aletleri) ya da uyarı.</summary>
    None,

    /// <summary>Yuvarlak delik (ör. 22 mm buton/lamba için Ø22,3).</summary>
    Round,

    /// <summary>Dikdörtgen kesim (ölçü aleti, HMI, sıcaklık kontrol cihazı).</summary>
    Rect,
}

public enum MountType
{
    /// <summary>TS35 DIN rayına geçmeli (kontaktör, sigorta, klemens, PLC...).</summary>
    DinRail,

    /// <summary>Montaj plakasına vidalı (sürücü, trafo, güç kaynağı...).</summary>
    Plate,

    /// <summary>Pano kapağına/ön yüze monte (buton, lamba, HMI, ölçü aleti...).</summary>
    Door,
}

/// <summary>
/// Cihazın fiziksel ölçüleri (pano yerleşim sayfası için). Ön görünüş: <see cref="Width"/> yatay,
/// <see cref="Height"/> düşey; <see cref="Depth"/> montaj yüzeyinden yukarı yükseklik. Hepsi mm.
/// </summary>
public sealed class Footprint
{
    public double Width { get; set; }
    public double Height { get; set; }
    public double Depth { get; set; }
    public MountType Mount { get; set; } = MountType.DinRail;

    /// <summary>Ölçü katalogdan doğrulanmadı (yerleşik kütüphanede el ile girilen yaklaşık değer).</summary>
    public bool Verify { get; set; }

    /// <summary>Kapak montajında kesim şekli (katalogdaki "panel cut-out"). Yoksa standart tahmin kullanılır.</summary>
    public CutoutShape Cutout { get; set; }

    /// <summary>Kesim genişliği (yuvarlakta çap), mm.</summary>
    public double CutoutWidth { get; set; }

    /// <summary>Kesim yüksekliği (yuvarlakta kullanılmaz), mm.</summary>
    public double CutoutHeight { get; set; }

    /// <summary>Plakaya vidalı cihazın bağlantı delikleri: yatay ve dikey delik aralığı (mm, merkezden merkeze). Biri 0 ise iki delik.</summary>
    public double HolePitchX { get; set; }

    public double HolePitchY { get; set; }

    /// <summary>Bağlantı deliği çapı (mm); 0 ise proje ayarındaki vida deliği.</summary>
    public double HoleDiameter { get; set; }

    public bool HasHoles => HolePitchX > 0 || HolePitchY > 0;

    public bool IsValid => Width > 0 && Height > 0;

    public Footprint Clone() => new()
    {
        Width = Width, Height = Height, Depth = Depth, Mount = Mount, Verify = Verify,
        Cutout = Cutout, CutoutWidth = CutoutWidth, CutoutHeight = CutoutHeight,
        HolePitchX = HolePitchX, HolePitchY = HolePitchY, HoleDiameter = HoleDiameter,
    };

    /// <summary>İki ölçü kaydı aynı mı (ikisi de yoksa aynı sayılır).</summary>
    public static bool Same(Footprint? a, Footprint? b) =>
        a is null || b is null
            ? a is null && b is null
            : a.Width == b.Width && a.Height == b.Height && a.Depth == b.Depth && a.Mount == b.Mount && a.Verify == b.Verify
              && a.Cutout == b.Cutout && a.CutoutWidth == b.CutoutWidth && a.CutoutHeight == b.CutoutHeight
              && a.HolePitchX == b.HolePitchX && a.HolePitchY == b.HolePitchY && a.HoleDiameter == b.HoleDiameter;

    public static string MountText(MountType m) => m switch
    {
        MountType.DinRail => "DIN ray",
        MountType.Plate => "Plaka",
        _ => "Kapak",
    };
}
