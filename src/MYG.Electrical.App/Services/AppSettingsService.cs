using System.IO;
using System.Text.Json;
using MYG.Electrical.Core.Rendering;
using Serilog;

namespace MYG.Electrical.App.Services;

/// <summary>Kullanıcıya özel uygulama ayarları (%AppData%\MYG.Electrical\settings.json).</summary>
public sealed class AppSettings
{
    /// <summary>Arayüz dili ("tr" varsayılan; "en" = İngilizce).</summary>
    public string Language { get; set; } = "tr";

    /// <summary>Araç çubuğu gruplarının yeri ve görünürlüğü (boş = varsayılan düzen).</summary>
    public List<ToolbarLayout> Toolbars { get; set; } = [];
    public bool ToolbarsLocked { get; set; }

    /// <summary>Kayıtlı araç çubuğu düzeninin sürümü (varsayılan düzen değişince eski kayıt bırakılır).</summary>
    public int ToolbarLayoutVersion { get; set; }

    /// <summary>Yeni projelerin kapak şablonu (boş = yerleşik Standart).</summary>
    public string DefaultCoverTemplate { get; set; } = string.Empty;

    /// <summary>
    /// Kütüphane klasörü (semboller, cihazlar, kapak şablonları). Boş = %AppData%\MYG.Electrical.
    /// Bulut klasörü seçilirse birden fazla bilgisayar aynı kütüphaneyi kullanır.
    /// </summary>
    public string LibraryFolder { get; set; } = string.Empty;

    /// <summary>Kütüphane klasörü soruldu ve seçildi (varsayılan veya klasör); açılışta bir daha sorulmaz.</summary>
    public bool LibraryFolderConfirmed { get; set; }

    /// <summary>PDF siyah-beyaz (EPLAN çıktısı gibi). Varsayılan açık.</summary>
    public bool PdfMonochrome { get; set; } = true;

    /// <summary>Tüm proje PDF'inin sonuna rapor sayfaları (içindekiler, malzeme, klemens, kablo, PLC G/Ç).</summary>
    public bool PdfReports { get; set; } = true;

    /// <summary>Son açılan / kaydedilen projeler (tam yol, en yenisi önce).</summary>
    public List<string> RecentProjects { get; set; } = [];

    /// <summary>Kaydedilmemiş çalışmanın kurtarma kopyası aralığı (dakika). 0 = kapalı.</summary>
    public int AutosaveMinutes { get; set; } = 3;

    /// <summary>Kılavuz penceresinin yeri: sol, üst, genişlik, yükseklik (null = varsayılan).</summary>
    public double[]? GuideWindowBounds { get; set; }

    /// <summary>Kılavuzda son açılan konu.</summary>
    public string? GuideLastTopic { get; set; }

    public List<string> Favorites { get; set; } = [];
    public List<string> Recent { get; set; } = [];

    /// <summary>Renk ayarları, ad → "#RRGGBB" (ColorScheme özellik adları: L1, PE, Symbol...).</summary>
    public Dictionary<string, string> Colors { get; set; } = [];
}

/// <summary>Ayarları okur/yazar; dosya bozuksa varsayılanlarla devam eder (günlüğe yazar).</summary>
public sealed class AppSettingsService
{
    public const int MaxRecent = 15;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly ILogger _log;

    public AppSettingsService(ILogger log, string? path = null)
    {
        _log = log;
        Path = path ?? System.IO.Path.Combine(AppDataFolder, "settings.json");
        Settings = Load();
    }

    public static string AppDataFolder =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MYG.Electrical");

    public string Path { get; }
    public AppSettings Settings { get; }

    /// <summary>Kullanılan kütüphane klasörü: ayardaki klasör, boşsa %AppData%\MYG.Electrical.</summary>
    public string LibraryRoot => string.IsNullOrWhiteSpace(Settings.LibraryFolder) ? AppDataFolder : Settings.LibraryFolder;

    /// <summary>Kütüphane klasörü ayarlı ama erişilemiyor (bulut sürücüsü bağlı değil, ağ yok).</summary>
    public bool LibraryUnavailable => !string.IsNullOrWhiteSpace(Settings.LibraryFolder) && !Directory.Exists(Settings.LibraryFolder);

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(Path))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path), Json) ?? new AppSettings();
                s.Favorites ??= [];
                s.Recent ??= [];
                s.Colors ??= [];
                s.DefaultCoverTemplate ??= string.Empty;
                s.Toolbars ??= [];
                s.LibraryFolder ??= string.Empty;
                return s;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _log.Warning(ex, "Ayar dosyası okunamadı, varsayılanlar kullanılıyor: {Path}", Path);
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, JsonSerializer.Serialize(Settings, Json));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning(ex, "Ayar dosyası yazılamadı: {Path}", Path);
        }
    }

    public bool IsFavorite(string id) => Settings.Favorites.Contains(id);

    public void ToggleFavorite(string id)
    {
        if (!Settings.Favorites.Remove(id))
        {
            Settings.Favorites.Add(id);
        }
        Save();
    }

    public const int MaxRecentProjects = 10;

    /// <summary>Projeyi son açılanların başına alır.</summary>
    public void AddRecentProject(string path)
    {
        var full = System.IO.Path.GetFullPath(path);
        Settings.RecentProjects.RemoveAll(p => string.Equals(p, full, StringComparison.OrdinalIgnoreCase));
        Settings.RecentProjects.Insert(0, full);
        if (Settings.RecentProjects.Count > MaxRecentProjects)
        {
            Settings.RecentProjects.RemoveRange(MaxRecentProjects, Settings.RecentProjects.Count - MaxRecentProjects);
        }
        Save();
    }

    public void AddRecent(string id)
    {
        Settings.Recent.Remove(id);
        Settings.Recent.Insert(0, id);
        if (Settings.Recent.Count > MaxRecent)
        {
            Settings.Recent.RemoveRange(MaxRecent, Settings.Recent.Count - MaxRecent);
        }
        Save();
    }

    /// <summary>Ayarlardaki renklerle varsayılan şemanın birleşimi (geçersiz değerler atlanır).</summary>
    public ColorScheme GetColorScheme()
    {
        var scheme = ColorScheme.Default;
        // Eski varsayılan faz renkleri (L1 kırmızı, L2 kahve, L3 siyah) kayıtlıysa yeni varsayılana (kahve, siyah, gri) geçer
        if (Settings.Colors.TryGetValue("L1", out var l1) && Settings.Colors.TryGetValue("L2", out var l2) && Settings.Colors.TryGetValue("L3", out var l3)
            && string.Equals(l1, "#E53935", StringComparison.OrdinalIgnoreCase) && string.Equals(l2, "#8D4B32", StringComparison.OrdinalIgnoreCase)
            && string.Equals(l3, "#242424", StringComparison.OrdinalIgnoreCase))
        {
            Settings.Colors.Remove("L1");
            Settings.Colors.Remove("L2");
            Settings.Colors.Remove("L3");
        }
        foreach (var (name, hex) in Settings.Colors)
        {
            if (ColorScheme.TryParseHex(hex, out var c) && ColorSchemeProperties.TrySet(scheme, name, c, out var updated))
            {
                scheme = updated;
            }
        }
        return scheme;
    }

    public void SetColorScheme(ColorScheme scheme)
    {
        Settings.Colors = ColorSchemeProperties.All.ToDictionary(p => p.Name, p => ColorScheme.ToHex(p.Get(scheme)));
        Save();
    }
}

/// <summary>Bir araç çubuğu grubunun yeri: satır (band), satırdaki sırası, görünürlüğü.</summary>
public sealed class ToolbarLayout
{
    public string Id { get; set; } = string.Empty;
    public int Band { get; set; }
    public int BandIndex { get; set; }
    public bool Visible { get; set; } = true;
}
