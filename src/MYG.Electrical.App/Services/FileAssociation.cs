using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace MYG.Electrical.App.Services;

/// <summary>
/// .myge dosyalarını Windows'a tanıtır: simge, "MYG Electrical projesi" türü, çift tıkla açma ve "Birlikte aç"
/// listesi. Kullanıcı kaydına (HKCU\Software\Classes) yazılır, yönetici izni gerekmez. Velopack kurulumunda,
/// güncellemesinde ve her açılışta (yol değiştiyse) yazılır, kaldırmada silinir.
/// </summary>
[SupportedOSPlatform("windows")]
public static partial class FileAssociation
{
    public const string ProjectExtension = ".myge";
    public const string ProjectProgId = "MYG.Electrical.Project";
    public const string ProjectTypeName = "MYG Electrical projesi";

    /// <summary>Kayıt yazar; bir şey değiştiyse true döner ve Gezgin'e bildirir.</summary>
    public static bool Register(string exePath, string extension = ProjectExtension, string progId = ProjectProgId,
        string typeName = ProjectTypeName, string classesKey = @"Software\Classes")
    {
        using var classes = Registry.CurrentUser.CreateSubKey(classesKey);
        var exeName = Path.GetFileName(exePath);
        var open = $"\"{exePath}\" \"%1\"";
        var changed = false;
        changed |= Set(classes, progId, string.Empty, typeName);
        changed |= Set(classes, progId, "FriendlyTypeName", typeName);
        changed |= Set(classes, progId + @"\DefaultIcon", string.Empty, IconFor(exePath));
        changed |= Set(classes, progId + @"\shell\open", "FriendlyAppName", "MYG Electrical");
        changed |= Set(classes, progId + @"\shell\open\command", string.Empty, open);
        changed |= Set(classes, extension, string.Empty, progId);
        changed |= Set(classes, extension, "Content Type", "application/x-myg-electrical");
        changed |= Set(classes, extension, "PerceivedType", "document");
        changed |= Set(classes, extension + @"\OpenWithProgids", progId, string.Empty);
        // "Birlikte aç" listesinde program adı ve simgesiyle
        changed |= Set(classes, $@"Applications\{exeName}", "FriendlyAppName", "MYG Electrical");
        changed |= Set(classes, $@"Applications\{exeName}\shell\open\command", string.Empty, open);
        changed |= Set(classes, $@"Applications\{exeName}\SupportedTypes", extension, string.Empty);
        if (changed)
        {
            NotifyShell();
        }
        return changed;
    }

    /// <summary>Kaldırmada: yalnızca bize ait kayıtları siler (uzantı başka programa geçtiyse dokunmaz).</summary>
    public static void Unregister(string exePath, string extension = ProjectExtension, string progId = ProjectProgId, string classesKey = @"Software\Classes")
    {
        using var classes = Registry.CurrentUser.OpenSubKey(classesKey, writable: true);
        if (classes is null)
        {
            return;
        }
        classes.DeleteSubKeyTree(progId, throwOnMissingSubKey: false);
        classes.DeleteSubKeyTree($@"Applications\{Path.GetFileName(exePath)}", throwOnMissingSubKey: false);
        using (var ext = classes.OpenSubKey(extension, writable: true))
        {
            if (ext is not null)
            {
                using (var openWith = ext.OpenSubKey("OpenWithProgids", writable: true))
                {
                    openWith?.DeleteValue(progId, throwOnMissingValue: false);
                }
                if (ext.GetValue(string.Empty) as string == progId)
                {
                    ext.DeleteValue(string.Empty, throwOnMissingValue: false);
                }
            }
        }
        using (var ext = classes.OpenSubKey(extension))
        {
            if (ext is not null && ext.ValueCount <= 2 && ext.SubKeyCount <= 1
                && (ext.OpenSubKey("OpenWithProgids")?.ValueCount ?? 0) == 0)
            {
                classes.DeleteSubKeyTree(extension, throwOnMissingSubKey: false);
            }
        }
        NotifyShell();
    }

    /// <summary>Belge simgesi: programın yanındaki Assets\myge-file.ico; yoksa programın kendi simgesi.</summary>
    public static string IconFor(string exePath)
    {
        var ico = Path.Combine(Path.GetDirectoryName(exePath) ?? string.Empty, "Assets", "myge-file.ico");
        return File.Exists(ico) ? $"\"{ico}\"" : $"\"{exePath}\",0";
    }

    /// <summary>Uzantı şu an bu programa mı bağlı (sınama ve tanı için).</summary>
    public static string? OpenCommand(string extension = ProjectExtension, string classesKey = @"Software\Classes")
    {
        using var classes = Registry.CurrentUser.OpenSubKey(classesKey);
        var progId = classes?.OpenSubKey(extension)?.GetValue(string.Empty) as string;
        return progId is null ? null : classes?.OpenSubKey(progId + @"\shell\open\command")?.GetValue(string.Empty) as string;
    }

    private static bool Set(RegistryKey root, string subKey, string name, string value)
    {
        using var key = root.CreateSubKey(subKey);
        if (key.GetValue(name) is string current && current == value)
        {
            return false;
        }
        key.SetValue(name, value);
        return true;
    }

    private static void NotifyShell() => SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);

    private const int SHCNE_ASSOCCHANGED = 0x08000000;
    private const uint SHCNF_IDLIST = 0;

    [LibraryImport("shell32.dll")]
    private static partial void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}
