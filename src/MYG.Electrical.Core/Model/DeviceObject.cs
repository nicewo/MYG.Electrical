using System.Text.Json.Serialization;
using MYG.Electrical.Core.Geometry;

namespace MYG.Electrical.Core.Model;

/// <summary>Bağlantı noktaları olan elektrik cihazı (kontaktör, sigorta, motor...).</summary>
public sealed class DeviceObject : SymbolObject
{
    /// <summary>Cihaz tanımlayıcısı, ör. -K1, -F3.</summary>
    public string Reference { get; set; } = string.Empty;

    /// <summary>Bu yerleşimin işlev metni (ör. PLC kanalı "Konveyör çalışıyor"). Cihaz açıklamasından ayrıdır.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Pinlerin şemada görünen adları (bağlantı tanımı). Anahtar sembol pin kimliği, değer görünen ad:
    /// ör. ikinci NO kontak için {"13": "23", "14": "24"}, PLC kanalı için {"1": "I0.3"}.
    /// Kablo bağlantıları pin kimliğiyle tutulduğu için yeniden adlandırma bağlantıyı bozmaz.
    /// </summary>
    public Dictionary<string, string> PinDesignations { get; set; } = [];

    /// <summary>Pinin şemada görünen adı.</summary>
    public string PinLabel(string pinId) =>
        PinDesignations.TryGetValue(pinId, out var label) && !string.IsNullOrWhiteSpace(label) ? label : pinId;

    /// <summary>
    /// Pin işlev yazıları (EPLAN PLC kutusundaki gibi: X0 pininin altında "PANO ACİL STOP"). Anahtar pin kimliği.
    /// Yerleşime aittir: aynı PLC her projede farklı işlevlerle kullanılır. Kutunun içine, pinin yanına büyük yazılır.
    /// </summary>
    public Dictionary<string, string> PinTexts { get; set; } = [];

    /// <summary>Pinin işlev yazısı; yoksa boş.</summary>
    public string PinText(string pinId) => PinTexts.TryGetValue(pinId, out var t) ? t : string.Empty;

    /// <summary>Klemensin blok içindeki numarası (-X1:<b>3</b>); klemens değilse boş.</summary>
    public string TerminalNumber { get; set; } = string.Empty;

    /// <summary>Etiket bloğunun (etiket, işlev metni, çapraz referans) sembole göre konumu.</summary>
    public LabelPlacement LabelPlacement { get; set; }

    /// <summary>Etiket bloğunun seçilen konumdan kaydırması (mm, sayfa yönünde); sürükleyerek verilir, cihazla birlikte taşınır.</summary>
    public double LabelOffsetX { get; set; }

    public double LabelOffsetY { get; set; }

    /// <summary>Etiket konumu elle verildi: otomatik etiket düzeni bu cihaza dokunmaz.</summary>
    public bool LabelManual { get; set; }

    /// <summary>Pin numaraları görünsün mü (bu yerleşim için).</summary>
    public bool PinLabelsVisible { get; set; } = true;

    /// <summary>Pin numaraları bağlantı ucunun öbür yanına yazılır (çakışmayı önlemek için).</summary>
    public bool PinLabelsFlipped { get; set; }

    /// <summary>
    /// Etiket bloğunda cihaz kaydının marka/model ve sipariş numarası da yazılsın mı (EPLAN kara kutu gibi).
    /// null: otomatik — etiket kutunun köşesindeyse yazılır.
    /// </summary>
    public bool? LabelPartInfo { get; set; }

    [JsonIgnore]
    public Point2D LabelOffset
    {
        get => new(LabelOffsetX, LabelOffsetY);
        set => (LabelOffsetX, LabelOffsetY) = (value.X, value.Y);
    }

    /// <summary>Sembolün lokal koordinatlarındaki bağlantı noktaları.</summary>
    public List<ConnectionPoint> ConnectionPoints { get; set; } = [];

    [JsonIgnore]
    public override bool AffectsWiring => true;

    /// <summary>Bağlantı noktalarının güncel global konum ve yönleri.</summary>
    public IEnumerable<GlobalPin> GetGlobalPins()
    {
        foreach (var cp in ConnectionPoints)
        {
            var p = LocalToGlobal(new Point2D(cp.X, cp.Y));
            yield return new GlobalPin(Id, cp.Id, p, CoordinateTransform.RotateDirection(cp.Direction, Rotation));
        }
    }

    public override DrawingObject CloneWithNewId() => new DeviceObject
    {
        SymbolId = SymbolId,
        X = X,
        Y = Y,
        Rotation = Rotation,
        Scale = Scale,
        Reference = Reference,
        Description = Description,
        PinDesignations = new Dictionary<string, string>(PinDesignations),
        PinTexts = new Dictionary<string, string>(PinTexts),
        TerminalNumber = TerminalNumber,
        LabelPlacement = LabelPlacement,
        LabelOffsetX = LabelOffsetX,
        LabelOffsetY = LabelOffsetY,
        LabelManual = LabelManual,
        PinLabelsVisible = PinLabelsVisible,
        PinLabelsFlipped = PinLabelsFlipped,
        LabelPartInfo = LabelPartInfo,
        ConnectionPoints = ConnectionPoints.Select(c => c.Clone()).ToList(),
    };
}

/// <summary>Cihaz etiket bloğunun konumu. Otomatik: sembolün tanımladığı varsayılan (çoğunlukla sağ).</summary>
public enum LabelPlacement
{
    Auto,
    Right,
    Left,
    Top,
    Bottom,
    Hidden,

    /// <summary>Cihaz kutusunun içinde, sol üst köşede (EPLAN PLC/kara kutu gibi).</summary>
    Corner,
}
