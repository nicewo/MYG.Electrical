namespace MYG.Electrical.Drawing;

/// <summary>Çizim alanındaki aktif araç.</summary>
public enum EditorTool
{
    Select,
    Line,
    Rectangle,
    Text,
    Symbol,

    /// <summary>Dirsek (90° dönüş) bağlantı noktası.</summary>
    Angle,

    /// <summary>T bağlantı noktası (3 yön).</summary>
    Tee,

    /// <summary>Çapraz düğüm (4 yön) — yalnızca bilerek seçildiğinde.</summary>
    Cross,

    /// <summary>Hazırlanmış resmi tıklanan noktaya (sol üst köşe) yerleştirir.</summary>
    Image,

    /// <summary>Potansiyel tanımı (L1, +24V...).</summary>
    Potential,

    /// <summary>Sayfalar arası bağlantı (kesme noktası).</summary>
    PageLink,

    /// <summary>Cihaz tasarımı: bağlantı noktası (güç/giriş/çıkış pini), ardışık adlandırma.</summary>
    DevicePin,

    /// <summary>Cihaz tasarımı: kesikli cihaz/PLC kutusu (iki köşe).</summary>
    DeviceBox,

    /// <summary>Çok damarlı kablo tanımı: tellerin üzerinden çapraz çizgi (iki nokta); kestiği teller damar olur.</summary>
    Cable,

    /// <summary>Pano yerleşimi: DIN ray (iki nokta).</summary>
    PanelRail,

    /// <summary>Pano yerleşimi: kablo kanalı (iki nokta).</summary>
    PanelDuct,

    /// <summary>Pano yerleşimi: ölçü (iki nokta, yatay/düşey).</summary>
    PanelDimension,

    /// <summary>Pano yerleşimi: sıradaki cihazı tıklanan yere (raya oturarak) yerleştirir.</summary>
    PanelDevice,
}

public static class EditorToolExtensions
{
    /// <summary>Tıklayınca nesne yerleştiren (önizlemesi olan) araçlar.</summary>
    public static bool IsPlacementTool(this EditorTool tool) =>
        tool is EditorTool.Symbol or EditorTool.Angle or EditorTool.Tee or EditorTool.Cross or EditorTool.Image
            or EditorTool.Potential or EditorTool.PageLink or EditorTool.DevicePin or EditorTool.PanelDevice;

    public static Core.Model.JunctionShape? ToJunctionShape(this EditorTool tool) => tool switch
    {
        EditorTool.Angle => Core.Model.JunctionShape.Angle,
        EditorTool.Tee => Core.Model.JunctionShape.Tee,
        EditorTool.Cross => Core.Model.JunctionShape.Cross,
        _ => null,
    };
}
