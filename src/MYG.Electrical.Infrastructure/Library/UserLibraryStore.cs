using System.Text.Json;
using System.Text.Json.Nodes;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Infrastructure.Library;

/// <summary>
/// Kullanıcı kütüphanesi klasörü: <c>Symbols\</c>, <c>Devices\</c>, <c>Templates\Cover\</c>. Klasör bulut eşitlemeli
/// (OneDrive, Google Drive, Dropbox) olabilir; birden fazla bilgisayar aynı klasörü kullanır.
/// Çakışma olmaması için her sembol ve cihaz kendi dosyasındadır (<c>Devices\kimlik.json</c>): iki bilgisayar
/// farklı cihazları aynı anda değiştirse de birbirini ezmez. Eski tek dosya (<c>kullanici.json</c>) okunmaya devam
/// eder; içindeki bir öğe kaydedilince ya da silinince oradan çıkarılır, kendi dosyasına geçer.
/// Yazma güvenli: geçici dosya + değiştirme, eski hali .bak.
/// </summary>
public sealed class UserLibraryStore(string rootFolder)
{
    /// <summary>Eski sürümlerin tek dosyası (okunur, yeni kayıt buraya yazılmaz).</summary>
    public const string LegacyFileName = "kullanici.json";

    public string RootFolder { get; } = rootFolder;
    public string SymbolFolder => Path.Combine(RootFolder, "Symbols");
    public string DeviceFolder => Path.Combine(RootFolder, "Devices");
    public string CoverFolder => Path.Combine(RootFolder, "Templates", "Cover");

    public string SymbolFileOf(string id) => Path.Combine(SymbolFolder, FileNameOf(id));
    public string DeviceFileOf(string id) => Path.Combine(DeviceFolder, FileNameOf(id));

    /// <summary>Çizimden oluşturulan cihaz: sembol ve cihaz ayrı dosyalara yazılır.</summary>
    public void Save(SymbolDefinition symbol, DeviceTemplate template)
    {
        SaveSymbol(symbol);
        SaveDevice(template);
    }

    public void SaveSymbol(SymbolDefinition symbol)
    {
        WriteSingle(SymbolFileOf(symbol.Id), "symbols", JsonSerializer.SerializeToNode(symbol, SymbolLibraryLoader.JsonOptions)!);
        RemoveFromLegacy(Path.Combine(SymbolFolder, LegacyFileName), "symbols", symbol.Id);
    }

    public void SaveDevice(DeviceTemplate template)
    {
        WriteSingle(DeviceFileOf(template.Id), "devices", JsonSerializer.SerializeToNode(template, SymbolLibraryLoader.JsonOptions)!);
        RemoveFromLegacy(Path.Combine(DeviceFolder, LegacyFileName), "devices", template.Id);
    }

    /// <summary>Kullanıcı cihazını siler (kendi dosyası ve eski tek dosyadaki kaydı).</summary>
    public void DeleteDevice(string id) => Delete(DeviceFileOf(id), Path.Combine(DeviceFolder, LegacyFileName), "devices", id);

    public void DeleteSymbol(string id) => Delete(SymbolFileOf(id), Path.Combine(SymbolFolder, LegacyFileName), "symbols", id);

    /// <summary>Klasörde kullanıcı kütüphanesi (sembol, cihaz veya kapak şablonu) var mı?</summary>
    public static bool HasContent(string root) =>
        new[] { Path.Combine(root, "Symbols"), Path.Combine(root, "Devices"), Path.Combine(root, "Templates") }
            .Any(d => Directory.Exists(d) && Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories).Any(f => !f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// Bir kütüphane klasöründeki sembol, cihaz ve şablon dosyalarını diğerine kopyalar; hedefte aynı adlı dosya
    /// varsa dokunmaz. Eski tek dosyadaki (<c>kullanici.json</c>) öğeler hedefte kendi dosyalarına ayrılır, böylece
    /// iki bilgisayarın eski dosyaları birleşir. Kopyalanan öğe sayısı.
    /// </summary>
    public static int CopyLibrary(string fromRoot, string toRoot)
    {
        var count = 0;
        foreach (var (sub, array) in new[] { ("Symbols", "symbols"), ("Devices", "devices"), ("Templates", "") })
        {
            var from = Path.Combine(fromRoot, sub);
            if (!Directory.Exists(from))
            {
                continue;
            }
            foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var relative = Path.GetRelativePath(from, file);
                if (array.Length > 0 && string.Equals(relative, LegacyFileName, StringComparison.OrdinalIgnoreCase))
                {
                    count += SplitLegacy(file, Path.Combine(toRoot, sub), array);
                    continue;
                }
                var target = Path.Combine(toRoot, sub, relative);
                if (File.Exists(target))
                {
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
                count++;
            }
        }
        return count;
    }

    private static int SplitLegacy(string legacyFile, string targetFolder, string arrayName)
    {
        JsonObject? root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(legacyFile), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
        }
        catch (JsonException)
        {
            return 0;
        }
        if (root?[arrayName] is not JsonArray array)
        {
            return 0;
        }
        var count = 0;
        foreach (var item in array.OfType<JsonObject>())
        {
            if ((string?)item["id"] is not { Length: > 0 } id)
            {
                continue;
            }
            var target = Path.Combine(targetFolder, FileNameOf(id));
            if (File.Exists(target))
            {
                continue;
            }
            WriteSingle(target, arrayName, item.DeepClone());
            count++;
        }
        return count;
    }

    /// <summary>Kimlikten dosya adı: Windows'ta geçersiz karakterler '_' olur ("user.dev.delta-as228t.json").</summary>
    public static string FileNameOf(string id)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(['<', '>', ':', '"', '/', '\\', '|', '?', '*']).ToHashSet();
        var name = new string(id.Select(c => invalid.Contains(c) || char.IsControl(c) ? '_' : c).ToArray()).Trim(' ', '.');
        return (name.Length == 0 ? "cihaz" : name) + ".json";
    }

    private static void WriteSingle(string path, string arrayName, JsonNode item)
    {
        var root = new JsonObject
        {
            ["formatVersion"] = 1,
            ["library"] = "Kullanıcı",
            ["version"] = "1",
            [arrayName] = new JsonArray(item),
        };
        WriteAtomic(path, root.ToJsonString(SymbolLibraryLoader.JsonOptions));
    }

    private static void Delete(string path, string legacy, string arrayName, string id)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        RemoveFromLegacy(legacy, arrayName, id);
    }

    private static void RemoveFromLegacy(string path, string arrayName, string id)
    {
        if (!File.Exists(path))
        {
            return;
        }
        JsonObject? root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
        }
        catch (JsonException)
        {
            return; // bozuk eski dosyaya dokunulmaz (yükleyici uyarı verir)
        }
        if (root?[arrayName] is not JsonArray array)
        {
            return;
        }
        var existing = array.FirstOrDefault(n => n is JsonObject o && string.Equals((string?)o["id"], id, StringComparison.Ordinal));
        if (existing is null)
        {
            return;
        }
        array.Remove(existing);
        WriteAtomic(path, root.ToJsonString(SymbolLibraryLoader.JsonOptions));
    }

    private static void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        if (File.Exists(path))
        {
            File.Replace(temp, path, path + ".bak");
        }
        else
        {
            File.Move(temp, path);
        }
    }
}
