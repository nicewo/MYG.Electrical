using System.Text.Json.Serialization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;

namespace MYG.Electrical.Core.Pages;

/// <summary>Projedeki tek çizim sayfası.</summary>
public sealed class Page
{
    public string Id { get; set; } = NewId();
    public string Name { get; set; } = "Yeni Sayfa";
    public PageType Type { get; set; } = PageType.Schematic;
    public PageFormat Format { get; set; } = PageFormat.A3;
    public PageOrientation Orientation { get; set; } = PageOrientation.Landscape;
    public double Width { get; set; } = 420;
    public double Height { get; set; } = 297;

    /// <summary>Antet alanlarında sayfaya özel değerler (proje değerlerini ezer).</summary>
    public Dictionary<string, string> TitleBlock { get; set; } = [];

    /// <summary>Şema sayfasının çizim oranı (kağıt küçültülünce &lt; 1). Kapak ve pano sayfasında hep 1.</summary>
    public double DrawingScale { get; set; } = 1;

    /// <summary>
    /// Pano yerleşim sayfasında ölçek paydası (1:5 → 5). Kağıt mm × ölçek = gerçek mm. Diğer sayfa tiplerinde 0.
    /// </summary>
    public double PanelScale { get; set; }

    /// <summary>Pano yerleşim sayfası kapak/ön yüz görünümü mü (butonlar, lambalar, HMI kapakta yerleşir; raya cihaz konmaz).</summary>
    public bool PanelFront { get; set; }

    public List<DrawingObject> Objects { get; set; } = [];

    /// <summary>Sayfanın en son değiştiği yayınlanmış revizyon (ör. "B"); antette gösterilir. Boş: ilk yayından beri değişmedi.</summary>
    public string RevisionMark { get; set; } = string.Empty;

    /// <summary>Bu sayfadaki kablolara girilen bilgiler (numara, renk, kesit...).</summary>
    public List<Devices.WireData> WireData { get; set; } = [];

    /// <summary>Klemens köprüleri (klemens kimliklerine bağlı).</summary>
    public List<Devices.TerminalBridge> TerminalBridges { get; set; } = [];

    public Devices.WireData? FindWireData(PinRef a, PinRef b) => WireData.FirstOrDefault(w => w.Connects(a, b));

    [JsonIgnore]
    public Rect2D Bounds => new(0, 0, Width, Height);

    public static Page Create(string name, PageType type, PageFormat format = PageFormat.A3,
        PageOrientation orientation = PageOrientation.Landscape)
    {
        var page = new Page { Name = name, Type = type };
        page.SetFormat(format, orientation);
        return page;
    }

    public void SetFormat(PageFormat format, PageOrientation orientation)
    {
        Format = format;
        Orientation = orientation;
        (Width, Height) = PageSizes.Get(format, orientation);
    }

    public DrawingObject? Find(Guid id) => Objects.FirstOrDefault(o => o.Id == id);

    public static string NewId() => "page-" + Guid.NewGuid().ToString("N")[..8];
}
