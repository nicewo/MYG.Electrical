namespace MYG.Electrical.Infrastructure.Library;

/// <summary>
/// Kütüphane klasörünü izler: başka bilgisayarda (bulut eşitlemesiyle) eklenen, değişen veya silinen
/// sembol/cihaz/şablon dosyalarında <see cref="Changed"/> olayı verir. Eşitleme araçları dosyayı parça parça
/// yazdığı için olaylar <see cref="Delay"/> kadar toplanıp tek olay verilir. Olay arka plan iş parçacığındadır. Kendi yazdığımız dosyalar da olay verir; yeniden yükleme içerik karşılaştırdığı için zararsızdır.
/// </summary>
public sealed class LibraryWatcher : IDisposable
{
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly Timer _timer;

    public LibraryWatcher(string rootFolder)
    {
        _timer = new Timer(_ => Changed?.Invoke(this, EventArgs.Empty));
        if (!Directory.Exists(rootFolder))
        {
            throw new DirectoryNotFoundException(rootFolder);
        }
        var watcher = new FileSystemWatcher(rootFolder)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.DirectoryName,
            InternalBufferSize = 64 * 1024,
        };
        watcher.Created += OnEvent;
        watcher.Changed += OnEvent;
        watcher.Deleted += OnEvent;
        watcher.Renamed += OnEvent;
        watcher.Error += (_, _) => Kick(); // tampon taştı: tümünü yeniden oku
        watcher.EnableRaisingEvents = true;
        _watchers.Add(watcher);
    }

    public static TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(1.5);

    public event EventHandler? Changed;

    private void OnEvent(object sender, FileSystemEventArgs e)
    {
        var path = e is RenamedEventArgs r ? r.FullPath : e.FullPath;
        if (path.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        Kick();
    }

    private void Kick() => _timer.Change(Delay, Timeout.InfiniteTimeSpan);

    public void Dispose()
    {
        foreach (var w in _watchers)
        {
            w.Dispose();
        }
        _timer.Dispose();
    }
}
