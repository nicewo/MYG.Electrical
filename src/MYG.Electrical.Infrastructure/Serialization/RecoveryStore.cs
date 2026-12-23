using System.Diagnostics;
using System.Text.Json;
using MYG.Electrical.Core.Pages;
using Serilog;

namespace MYG.Electrical.Infrastructure.Serialization;

/// <summary>Kurtarma kopyası bilgisi: hangi proje, asıl dosya, ne zaman.</summary>
public sealed record RecoveryEntry(string File, string ProjectName, string? OriginalPath, DateTime SavedAt, int ProcessId);

/// <summary>
/// Otomatik kurtarma: kaydedilmemiş çalışma birkaç dakikada bir ayrı klasöre (%AppData%\MYG.Electrical\Kurtarma)
/// yazılır. Program normal kapanır ya da proje kaydedilirse kopya silinir; elektrik kesintisi / çökme sonrası
/// açılışta bulunan kopya kullanıcıya önerilir. Asıl proje dosyasına hiç dokunulmaz.
/// </summary>
public sealed class RecoveryStore(string folder, ILogger log)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly ProjectFileService _files = new(log);
    private readonly string _id = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Environment.ProcessId}-{Guid.NewGuid().ToString("N")[..6]}";

    public string Folder { get; } = folder;

    private string ProjectPath => Path.Combine(Folder, _id + ProjectDocument.FileExtension);
    private string InfoPath => Path.Combine(Folder, _id + ".json");

    /// <summary>Bu oturumun kurtarma kopyasını yazar (öncekinin üzerine).</summary>
    public void Write(ProjectDocument document, string? originalPath)
    {
        _files.Save(document, ProjectPath);
        DeleteQuiet(ProjectPath + ProjectFileService.BackupExtension);
        var info = new RecoveryEntry(ProjectPath, document.Project.Name, originalPath, DateTime.Now, Environment.ProcessId);
        File.WriteAllText(InfoPath, JsonSerializer.Serialize(info, Json));
    }

    /// <summary>Bu oturumun kopyasını siler (kaydedildi, değişiklikler atıldı ya da normal kapanış).</summary>
    public void Clear()
    {
        DeleteQuiet(ProjectPath);
        DeleteQuiet(InfoPath);
    }

    /// <summary>Başka (kapanmış) oturumlardan kalan kopyalar, en yenisi önce. Çalışan başka bir pencereninki alınmaz.</summary>
    public IReadOnlyList<RecoveryEntry> Orphans()
    {
        if (!Directory.Exists(Folder))
        {
            return [];
        }
        var list = new List<RecoveryEntry>();
        foreach (var info in Directory.GetFiles(Folder, "*.json"))
        {
            if (Path.GetFullPath(info) == Path.GetFullPath(InfoPath))
            {
                continue;
            }
            try
            {
                var entry = JsonSerializer.Deserialize<RecoveryEntry>(File.ReadAllText(info));
                if (entry is null || !File.Exists(entry.File))
                {
                    DeleteQuiet(info);
                    continue;
                }
                if (IsRunning(entry.ProcessId))
                {
                    continue;
                }
                list.Add(entry);
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                log.Warning(ex, "Kurtarma bilgisi okunamadı: {File}", info);
            }
        }
        return list.OrderByDescending(e => e.SavedAt).ToList();
    }

    /// <summary>Kopyayı ve bilgi dosyasını siler (kullanıcı istemedi ya da açıldıktan sonra).</summary>
    public void Discard(RecoveryEntry entry)
    {
        DeleteQuiet(entry.File);
        DeleteQuiet(Path.ChangeExtension(entry.File, ".json"));
    }

    private static bool IsRunning(int pid)
    {
        if (pid == Environment.ProcessId)
        {
            return false;
        }
        try
        {
            using var p = Process.GetProcessById(pid);
            return !p.HasExited && p.ProcessName.Contains("MYG", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private void DeleteQuiet(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warning(ex, "Kurtarma dosyası silinemedi: {Path}", path);
        }
    }
}
