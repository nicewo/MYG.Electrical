using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Devices;

namespace MYG.Electrical.App.ViewModels;

/// <summary>
/// Kütüphanedeki cihazı düzenleme penceresi: ad, kategori, ticari bilgiler, anahtar kelimeler, özellikler ve
/// kontak kapasitesi. Yerleşik cihaz düzenlenince kullanıcı kopyası olarak kaydedilir.
/// </summary>
public sealed class EditDeviceViewModel : ObservableObject
{
    public EditDeviceViewModel(DeviceTemplate template, IReadOnlyList<string> categories, int usedInProject, string libraryFolder)
    {
        IsCopy = !template.IsUserDefined;
        Categories = categories;
        UsedInProject = usedInProject;
        Name = IsCopy ? template.Name + " (kopya)" : template.Name;
        Category = template.Category;
        Manufacturer = template.Manufacturer;
        Model = template.Model;
        OrderNumber = template.OrderNumber;
        Description = template.Description;
        Datasheet = template.Datasheet;
        Keywords = string.Join(", ", template.Keywords);
        Properties = string.Join(Environment.NewLine, template.Properties.Select(p => $"{p.Key} = {p.Value}"));
        Contacts = ContactSlot.Format(template.Contacts);
        if (template.Footprint is { } fp)
        {
            FootWidth = Num(fp.Width);
            FootHeight = Num(fp.Height);
            FootDepth = Num(fp.Depth);
            FootMount = fp.Mount;
            FootVerify = fp.Verify;
            CutShape = fp.Cutout;
            CutWidth = fp.CutoutWidth > 0 ? Num(fp.CutoutWidth) : string.Empty;
            CutHeight = fp.CutoutHeight > 0 ? Num(fp.CutoutHeight) : string.Empty;
            HolePitchX = fp.HolePitchX > 0 ? Num(fp.HolePitchX) : string.Empty;
            HolePitchY = fp.HolePitchY > 0 ? Num(fp.HolePitchY) : string.Empty;
            HoleDiameter = fp.HoleDiameter > 0 ? Num(fp.HoleDiameter) : string.Empty;
        }
        UpdateProject = usedInProject > 0;
        Title = IsCopy ? $"Cihazı düzenle: {template.Name} (yerleşik → kullanıcı kopyası)" : $"Cihazı düzenle: {template.Name}";
        Note = (IsCopy
                ? "Bu cihaz programla gelen yerleşik kütüphanede; değişiklikler kullanıcı kütüphanesine yeni bir cihaz olarak kaydedilir, yerleşik olan kalır."
                : "Değişiklikler kullanıcı kütüphanesine kaydedilir.")
            + $" Kütüphane klasörü: {libraryFolder}";
    }

    public string Title { get; }
    public string Note { get; }
    public bool IsCopy { get; }
    public IReadOnlyList<string> Categories { get; }
    public int UsedInProject { get; }
    public bool HasProjectUse => UsedInProject > 0;
    public string UpdateProjectText => $"Açık projede bu cihazdan konmuş {UsedInProject} cihazı da güncelle (üretici, model, sipariş no...)";

    public string Name { get; set; }
    public string Category { get; set; }
    public string Manufacturer { get; set; }
    public string Model { get; set; }
    public string OrderNumber { get; set; }
    public string Description { get; set; }
    public string Datasheet { get; set; }
    public string Keywords { get; set; }

    /// <summary>Her satırda "anahtar = değer".</summary>
    public string Properties { get; set; }

    /// <summary>"NO 13-14; NC 21-22".</summary>
    public string Contacts { get; set; }

    /// <summary>Pano yerleşimi ölçüleri (mm). Genişlik ve yükseklik boşsa cihaz panoya yerleştirilemez.</summary>
    public string FootWidth { get; set; } = string.Empty;
    public string FootHeight { get; set; } = string.Empty;
    public string FootDepth { get; set; } = string.Empty;
    public MountType FootMount { get; set; } = MountType.DinRail;
    public bool FootVerify { get; set; }

    /// <summary>Kapak kesimi (katalog "panel cut-out").</summary>
    public CutoutShape CutShape { get; set; }
    public string CutWidth { get; set; } = string.Empty;
    public string CutHeight { get; set; } = string.Empty;

    /// <summary>Plaka bağlantı delikleri (katalog "mounting holes").</summary>
    public string HolePitchX { get; set; } = string.Empty;
    public string HolePitchY { get; set; } = string.Empty;
    public string HoleDiameter { get; set; } = string.Empty;

    public IReadOnlyList<KeyValuePair<CutoutShape, string>> CutoutOptions { get; } =
    [
        new(CutoutShape.None, "Standart / yok"), new(CutoutShape.Round, "Yuvarlak (Ø)"), new(CutoutShape.Rect, "Dikdörtgen"),
    ];

    public IReadOnlyList<KeyValuePair<MountType, string>> MountOptions { get; } =
        Enum.GetValues<MountType>().Select(m => new KeyValuePair<MountType, string>(m, Footprint.MountText(m))).ToList();

    public bool UpdateProject { get; set; }

    private static string Num(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>"45", "45.5" ve "45,5" kabul edilir.</summary>
    private static bool TryNum(string? text, out double value) =>
        double.TryParse((text ?? string.Empty).Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out value);

    private bool HasFootprintText => !string.IsNullOrWhiteSpace(FootWidth) || !string.IsNullOrWhiteSpace(FootHeight) || !string.IsNullOrWhiteSpace(FootDepth);

    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            return "Cihaz adını yazın.";
        }
        if (!ContactSlot.TryParseList(Contacts ?? string.Empty, out _, out var error))
        {
            return error;
        }
        if (HasFootprintText)
        {
            if (!TryNum(FootWidth, out var w) || w <= 0 || !TryNum(FootHeight, out var h) || h <= 0)
            {
                return "Pano ölçüsü için genişlik ve yüksekliği mm olarak yazın (ör. 45 ve 90); hiç istemiyorsanız üçünü de boş bırakın.";
            }
            if (!string.IsNullOrWhiteSpace(FootDepth) && (!TryNum(FootDepth, out var d) || d < 0))
            {
                return "Derinlik mm olarak sayı olmalı (boş bırakılabilir).";
            }
            if (CutShape != CutoutShape.None && (!TryNum(CutWidth, out var cw) || cw <= 0
                    || CutShape == CutoutShape.Rect && (!TryNum(CutHeight, out var ch) || ch <= 0)))
            {
                return CutShape == CutoutShape.Round ? "Yuvarlak kesim için çapı yazın (ör. 22,3)." : "Dikdörtgen kesim için genişlik ve yüksekliği yazın (ör. 92 ve 92).";
            }
        }
        var bad = PropertyLines().FirstOrDefault(l => !l.Contains('='));
        return bad is not null ? $"Özellik satırı 'anahtar = değer' olmalı: {bad}" : null;
    }

    private IEnumerable<string> PropertyLines() =>
        (Properties ?? string.Empty).Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private Footprint? ToFootprint()
    {
        if (!HasFootprintText || !TryNum(FootWidth, out var w) || !TryNum(FootHeight, out var h))
        {
            return null;
        }
        TryNum(FootDepth, out var d);
        TryNum(HolePitchX, out var hx);
        TryNum(HolePitchY, out var hy);
        TryNum(HoleDiameter, out var hd);
        TryNum(CutWidth, out var cw);
        TryNum(CutHeight, out var ch);
        return new Footprint
        {
            Width = w, Height = h, Depth = d, Mount = FootMount, Verify = FootVerify,
            Cutout = cw > 0 ? CutShape : CutoutShape.None, CutoutWidth = cw > 0 ? cw : 0, CutoutHeight = CutShape == CutoutShape.Rect ? ch : 0,
            HolePitchX = Math.Max(0, hx), HolePitchY = Math.Max(0, hy), HoleDiameter = Math.Max(0, hd),
        };
    }

    public DeviceInfo ToInfo()
    {
        ContactSlot.TryParseList(Contacts ?? string.Empty, out var contacts, out _);
        var properties = new Dictionary<string, string>();
        foreach (var line in PropertyLines())
        {
            var i = line.IndexOf('=');
            if (i > 0)
            {
                properties[line[..i].Trim()] = line[(i + 1)..].Trim();
            }
        }
        return new DeviceInfo(Name, Category ?? string.Empty, Manufacturer ?? string.Empty, Model ?? string.Empty, OrderNumber ?? string.Empty,
            Description ?? string.Empty, Datasheet ?? string.Empty,
            (Keywords ?? string.Empty).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            properties, contacts, ToFootprint());
    }
}
