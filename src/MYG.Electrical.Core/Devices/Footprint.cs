namespace MYG.Electrical.Core.Devices;

/// <summary>Cihazın pano içindeki montaj şekli.</summary>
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

    public bool IsValid => Width > 0 && Height > 0;

    public Footprint Clone() => new() { Width = Width, Height = Height, Depth = Depth, Mount = Mount, Verify = Verify };

    /// <summary>İki ölçü kaydı aynı mı (ikisi de yoksa aynı sayılır).</summary>
    public static bool Same(Footprint? a, Footprint? b) =>
        a is null || b is null
            ? a is null && b is null
            : a.Width == b.Width && a.Height == b.Height && a.Depth == b.Depth && a.Mount == b.Mount && a.Verify == b.Verify;

    public static string MountText(MountType m) => m switch
    {
        MountType.DinRail => "DIN ray",
        MountType.Plate => "Plaka",
        _ => "Kapak",
    };
}
