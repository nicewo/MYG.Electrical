using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Infrastructure.Reports;

/// <summary>
/// Sipariş listesi dosyası (.mygsip, biçim "myg-siparis/1"): MyG Sipariş Form'un "Projeden malzeme listesi" komutu
/// okur. Düz JSON; başka programlar da kullanabilir.
/// <code>
/// { "format": "myg-siparis/1", "project": "...", "machine": "...", "projectNumber": "...", "createdAt": "...",
///   "items": [ { "category", "brand", "model", "orderNumber", "description", "quantity", "unit", "references": [] } ] }
/// </code>
/// </summary>
public static class OrderListWriter
{
    public const string Format = "myg-siparis/1";
    public const string Extension = ".mygsip";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Türkçe karakterler okunur kalsın
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    private sealed record Item(string Category, string Brand, string Model, string OrderNumber, string Description, double Quantity, string Unit, IReadOnlyList<string> References);

    private sealed record Document(string Format, string Project, string Machine, string ProjectNumber, string Customer, DateTime CreatedAt, IReadOnlyList<Item> Items);

    public static string Serialize(ProjectDocument doc, IReadOnlyList<OrderItem> items) =>
        JsonSerializer.Serialize(new Document(Format, doc.Project.Name, doc.Project.MachineName, doc.Project.ProjectNumber, doc.Project.Customer, DateTime.Now,
            items.Select(i => new Item(i.Category, i.Brand, i.Model, i.OrderNumber, i.Description, Math.Round(i.Quantity, 2), i.Unit, i.References)).ToList()), Options);

    public static void Write(ProjectDocument doc, IReadOnlyList<OrderItem> items, string path) =>
        File.WriteAllText(path, Serialize(doc, items), new System.Text.UTF8Encoding(false));
}
