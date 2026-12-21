using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Devices;

/// <summary>Kontak türü (cihazın kontak kapasitesi ve kullanım takibi).</summary>
public enum ContactKind
{
    No,
    Nc,
    Changeover,
    Power,
}

/// <summary>Cihazın sahip olduğu bir kontak: türü ve pin adları (ör. NO 13-14, CO 11-12-14).</summary>
public sealed class ContactSlot
{
    public ContactKind Kind { get; set; }
    public List<string> Pins { get; set; } = [];

    public string Display => $"{KindText(Kind)} {string.Join("-", Pins)}";

    public static string KindText(ContactKind k) => k switch
    {
        ContactKind.No => "NO",
        ContactKind.Nc => "NC",
        ContactKind.Changeover => "CO",
        _ => "Güç",
    };

    public ContactSlot Clone() => new() { Kind = Kind, Pins = [.. Pins] };

    /// <summary>Kontak listesi metni: "NO 13-14; NC 21-22; CO 11-12-14" (Güç: "Güç 1-2").</summary>
    public static string Format(IEnumerable<ContactSlot> slots) => string.Join("; ", slots.Select(s => s.Display));

    /// <summary>
    /// <see cref="Format"/> metnini çözer. Ayırıcı ';' veya satır sonu; tür NO, NC, CO (değişken), Güç/PWR.
    /// Hatalı parça varsa false ve açıklama.
    /// </summary>
    public static bool TryParseList(string text, out List<ContactSlot> slots, out string? error)
    {
        slots = [];
        error = null;
        foreach (var raw in text.Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = raw.Split([' ', '\t'], 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            ContactKind? kind = parts[0].ToUpperInvariant() switch
            {
                "NO" or "NA" => ContactKind.No,
                "NC" or "NK" => ContactKind.Nc,
                "CO" or "C/O" => ContactKind.Changeover,
                "GÜÇ" or "GUC" or "PWR" or "POWER" or "P" => ContactKind.Power,
                _ => null,
            };
            if (kind is null || parts.Length < 2)
            {
                error = $"'{raw}' anlaşılmadı. Örnek: NO 13-14; NC 21-22; CO 11-12-14";
                return false;
            }
            var pins = parts[1].Split(['-', ' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            var need = kind == ContactKind.Changeover ? 3 : 2;
            if (pins.Count != need)
            {
                error = $"'{raw}': {KindText(kind.Value)} kontağı {need} pin ister.";
                return false;
            }
            slots.Add(new ContactSlot { Kind = kind.Value, Pins = pins });
        }
        return true;
    }
}

/// <summary>
/// Cihaz kütüphanesi kaydı (sembolden ayrı). Ticari bilgiler, varsayılan özellikler, ana sembol ve kontak
/// kapasitesi. Yerleştirildiğinde ana sembol konur ve proje cihazı bu bilgilerle doldurulur.
/// </summary>
public sealed class DeviceTemplate
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>Kütüphane ağacındaki yol ("/" ile).</summary>
    public string Category { get; init; } = "Genel";

    public string Manufacturer { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string OrderNumber { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Datasheet { get; init; } = string.Empty;
    public IReadOnlyList<string> Keywords { get; init; } = [];

    /// <summary>Yerleştirilecek ana sembol (bobin, sürücü güç bölümü, PLC CPU...).</summary>
    public required string Symbol { get; init; }

    /// <summary>Aynı etiketle ayrıca yerleştirilebilecek parça sembolleri (kontaklar, G/Ç, kumanda klemensleri).</summary>
    public IReadOnlyList<string> Parts { get; init; } = [];

    /// <summary>Kontak kapasitesi (kullanılan/boş takibi için).</summary>
    public IReadOnlyList<ContactSlot> Contacts { get; init; } = [];

    public IReadOnlyDictionary<string, string> Properties { get; init; } = new Dictionary<string, string>();

    /// <summary>Pano yerleşimi için fiziksel ölçüler ve montaj şekli (yoksa cihaz panoya yerleştirilemez).</summary>
    public Footprint? Footprint { get; init; }

    /// <summary>Kütüphane adı ve sürümü (yükleyici doldurur).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Library { get; internal set; } = string.Empty;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsUserDefined { get; internal set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string TopCategory => Category.Split('/')[0];

    /// <summary>Düzenlenebilir bilgiler (sembol ve parçalar hariç).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DeviceInfo Info => new(Name, Category, Manufacturer, Model, OrderNumber, Description, Datasheet, Keywords,
        new Dictionary<string, string>(Properties), Contacts.Select(c => c.Clone()).ToList(), Footprint?.Clone());

    /// <summary>
    /// Bilgileri değiştirilmiş kullanıcı cihazı (sembol ve parçalar aynı kalır). <paramref name="id"/> verilirse
    /// yeni kimlikle kopya olur (yerleşik cihazın kullanıcı kopyası).
    /// </summary>
    public DeviceTemplate WithInfo(DeviceInfo info, string? id = null) => new()
    {
        Id = id ?? Id,
        Name = info.Name.Trim(),
        Category = string.IsNullOrWhiteSpace(info.Category) ? "Kullanıcı" : info.Category.Trim(),
        Manufacturer = info.Manufacturer.Trim(),
        Model = info.Model.Trim(),
        OrderNumber = info.OrderNumber.Trim(),
        Description = info.Description.Trim(),
        Datasheet = info.Datasheet.Trim(),
        Keywords = info.Keywords.Select(k => k.Trim()).Where(k => k.Length > 0).Distinct().ToList(),
        Properties = info.Properties.Where(p => p.Key.Trim().Length > 0).ToDictionary(p => p.Key.Trim(), p => p.Value.Trim()),
        Contacts = info.Contacts.Select(c => c.Clone()).ToList(),
        Footprint = info.Footprint is { IsValid: true } fp ? fp.Clone() : null,
        Symbol = Symbol,
        Parts = Parts,
        Library = "Kullanıcı",
        IsUserDefined = true,
    };

    /// <summary>Şablondan proje cihazı kaydı.</summary>
    public DeviceRecord CreateRecord(string reference, SymbolDefinition? symbol)
    {
        var record = DeviceRegistry.CreateRecord(reference, symbol);
        record.TemplateId = Id;
        record.Description = Description.Length > 0 ? Description : Name;
        record.Category = Category;
        record.Manufacturer = Manufacturer;
        record.Model = Model;
        record.OrderNumber = OrderNumber;
        record.Datasheet = Datasheet;
        record.LibraryVersion = Library;
        foreach (var (k, v) in Properties)
        {
            record.Properties[k] = v;
        }
        record.Contacts = Contacts.Select(c => c.Clone()).ToList();
        record.Footprint = Footprint?.Clone();
        return record;
    }
}

/// <summary>Cihaz şablonunun düzenlenebilir bilgileri.</summary>
public sealed record DeviceInfo(
    string Name,
    string Category,
    string Manufacturer,
    string Model,
    string OrderNumber,
    string Description,
    string Datasheet,
    IReadOnlyList<string> Keywords,
    IReadOnlyDictionary<string, string> Properties,
    IReadOnlyList<ContactSlot> Contacts,
    Footprint? Footprint = null);
