using MYG.Electrical.Core.Geometry;

namespace MYG.Electrical.Core.Model;

/// <summary>Damar adlandırma: renkli (HD 308 S2 / IEC 60445 sırası) ya da numaralı (1, 2, 3… + GNYE).</summary>
public enum CableCoreScheme
{
    Colors,
    Numbers,
}

/// <summary>
/// Çok damarlı kablo (EPLAN "kablo tanımı"): tellerin üzerine çapraz çizilen çizgi. Çizginin kestiği her tel kablonun
/// bir damarı olur; damar rengi/numarası kesme sırasına göre verilir (PE teli yeşil-sarı). Etiket çizginin bitiş
/// ucunda: "-W1" ve altında "ÖLFLEX 110 4G2,5 · 25 m".
/// </summary>
public sealed class CableObject : DrawingObject
{
    public double X1 { get; set; }
    public double Y1 { get; set; }
    public double X2 { get; set; }
    public double Y2 { get; set; }

    /// <summary>Kablo etiketi, ör. "-W1".</summary>
    public string Reference { get; set; } = "-W1";

    /// <summary>Kablo tipi / ürün, ör. "ÖLFLEX CLASSIC 110", "NYAF", "LiYCY".</summary>
    public string CableType { get; set; } = string.Empty;

    /// <summary>Damar sayısı (yeşil-sarı dahil).</summary>
    public int Cores { get; set; } = 4;

    /// <summary>Yeşil-sarı (PE) damarlı mı: "4G2,5" (var) / "4x2,5" (yok).</summary>
    public bool HasPe { get; set; } = true;

    /// <summary>Kesit (mm²), ör. "2,5".</summary>
    public string CrossSection { get; set; } = "1,5";

    /// <summary>Uzunluk (m), boş olabilir.</summary>
    public string Length { get; set; } = string.Empty;

    /// <summary>Ekranlı (blendajlı) kablo: LiYCY, motor kablosu ÖLFLEX CY.</summary>
    public bool Shielded { get; set; }

    public CableCoreScheme CoreScheme { get; set; } = CableCoreScheme.Colors;

    /// <summary>Kablonun gittiği yerler, ör. "Pano -X2" → "Motor -M1".</summary>
    public string FromText { get; set; } = string.Empty;
    public string ToText { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Point2D Start => new(X1, Y1);
    public Point2D End => new(X2, Y2);

    /// <summary>Kesit/damar yazımı: "4G2,5", "3x1,5", ekranlıda "4G2,5 CY".</summary>
    public string Specification
    {
        get
        {
            var cs = CrossSection.Trim().Replace("mm²", string.Empty, StringComparison.Ordinal).Replace("mm2", string.Empty, StringComparison.Ordinal).Trim();
            var spec = cs.Length == 0 ? $"{Cores}{(HasPe ? "G" : "x")}" : $"{Cores}{(HasPe ? "G" : "x")}{cs}";
            return Shielded ? spec + " CY" : spec;
        }
    }

    public override Point2D Anchor => new((X1 + X2) / 2, (Y1 + Y2) / 2);
    public override Point2D SnapPoint => Start;

    public override void Move(double dx, double dy)
    {
        X1 += dx; Y1 += dy; X2 += dx; Y2 += dy;
    }

    public override DrawingObject CloneWithNewId() => new CableObject
    {
        X1 = X1, Y1 = Y1, X2 = X2, Y2 = Y2, Reference = Reference, CableType = CableType, Cores = Cores, HasPe = HasPe,
        CrossSection = CrossSection, Length = Length, Shielded = Shielded, CoreScheme = CoreScheme, FromText = FromText,
        ToText = ToText, Description = Description,
    };
}
