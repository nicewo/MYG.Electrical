using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.App.Services;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Infrastructure.Serialization;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Son açılan projeler ve otomatik kurtarma (çökme / elektrik kesintisinde kaydedilmemiş çalışma kaybolmasın).</summary>
public sealed partial class MainViewModel
{
    private RecoveryStore? _recovery;
    private DispatcherTimer? _autosaveTimer;
    private long _changeStamp;
    private long _autosavedStamp;
    private RelayCommand? _openRecentCommand;
    private RelayCommand? _clearRecentCommand;

    public ObservableCollection<MenuCommandItem> RecentProjects { get; } = [];
    public bool HasRecentProjects => RecentProjects.Count > 0;

    public RelayCommand OpenRecentCommand => _openRecentCommand ??= new RelayCommand(p => { if (p is string path) { _ = OpenRecentAsync(path); } });
    public RelayCommand ClearRecentCommand => _clearRecentCommand ??= new RelayCommand(() =>
    {
        Settings.Settings.RecentProjects.Clear();
        Settings.Save();
        RefreshRecentProjects();
    }, () => HasRecentProjects);

    /// <summary>Kurtarma klasörü ve zamanlayıcı (ana pencere kurulurken bir kez).</summary>
    private void InitRecovery()
    {
        RefreshRecentProjects();
        _recovery = new RecoveryStore(Path.Combine(AppSettingsService.AppDataFolder, "Kurtarma"), _log);
        var minutes = Settings.Settings.AutosaveMinutes;
        if (minutes <= 0)
        {
            return;
        }
        _autosaveTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(Math.Clamp(minutes, 1, 60)) };
        _autosaveTimer.Tick += (_, _) => WriteRecovery();
        _autosaveTimer.Start();
    }

    /// <summary>Değişiklik sayacı (sahne/geçmiş değişince artar): kopya yalnız yeni değişiklik varsa yazılır.</summary>
    private void MarkChanged() => _changeStamp++;

    /// <summary>Kaydedilmemiş değişiklik varsa kurtarma kopyasını yazar. Asıl dosyaya dokunmaz.</summary>
    private void WriteRecovery()
    {
        if (_recovery is null || !Session.IsDirty || _changeStamp == _autosavedStamp)
        {
            return;
        }
        try
        {
            ProjectSymbols.Embed(Session.Document, _catalog);
            _recovery.Write(Session.Document, _filePath);
            _autosavedStamp = _changeStamp;
            _log.Debug("Kurtarma kopyası yazıldı ({Project})", Session.Document.Project.Name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _log.Warning(ex, "Kurtarma kopyası yazılamadı");
        }
    }

    /// <summary>Proje kaydedildi ya da bırakıldı: bu oturumun kurtarma kopyası gereksiz.</summary>
    private void ClearRecovery()
    {
        _recovery?.Clear();
        _autosavedStamp = _changeStamp;
    }

    /// <summary>Normal kapanış: zamanlayıcıyı durdur, kopyayı sil (kullanıcı kaydetti ya da değişiklikleri attı).</summary>
    public void OnShutdown()
    {
        _autosaveTimer?.Stop();
        _recovery?.Clear();
    }

    /// <summary>
    /// Açılışta önceki (beklenmedik kapanan) oturumdan kalan kurtarma kopyası varsa sorar. Evet → kopya açılır,
    /// asıl dosya yoluyla ilişkilendirilir ve "kaydedilmemiş" işaretlenir; Hayır → kopya silinir.
    /// </summary>
    public async Task OfferRecoveryAsync()
    {
        if (_recovery is null)
        {
            return;
        }
        foreach (var entry in _recovery.Orphans())
        {
            var where = entry.OriginalPath is null ? "henüz kaydedilmemiş yeni proje" : entry.OriginalPath;
            var answer = _dialogs.AskYesNoCancel(
                "Program beklenmedik şekilde kapanmış; kaydedilmemiş çalışma bulundu.\n\n" +
                $"Proje: {entry.ProjectName}\nDosya: {where}\nSon otomatik kopya: {entry.SavedAt:dd.MM.yyyy HH:mm}\n\n" +
                "Evet: kurtarılan çalışmayı aç (kontrol edip Ctrl+S ile kaydedin)\nHayır: kopyayı sil\nİptal: şimdilik bırak, sonraki açılışta yine sor",
                "Kaydedilmemiş çalışmayı kurtar");
            if (answer is null)
            {
                return;
            }
            if (answer == false)
            {
                _recovery.Discard(entry);
                continue;
            }
            if (!ConfirmDiscardChanges())
            {
                return;
            }
            try
            {
                var result = await _files.OpenAsync(entry.File);
                Session = CreateSession(result.Document);
                _filePath = entry.OriginalPath;
                Session.IsDirty = true;
                MarkChanged();
                OnPropertyChanged(nameof(Title));
                _recovery.Discard(entry);
                StatusMessage = $"Kurtarıldı: {entry.ProjectName} ({entry.SavedAt:HH:mm} kopyası) — kaydetmeyi unutmayın.";
                _log.Information("Kurtarma kopyası açıldı: {File} → {Original}", entry.File, entry.OriginalPath);
            }
            catch (Exception ex) when (ex is ProjectFormatException or IOException or UnauthorizedAccessException)
            {
                _log.Error(ex, "Kurtarma kopyası açılamadı: {File}", entry.File);
                _dialogs.ShowError($"Kurtarma kopyası açılamadı:\n{ex.Message}\n\nDosya: {entry.File}");
            }
            return;
        }
    }

    private void RememberProject(string path)
    {
        Settings.AddRecentProject(path);
        RefreshRecentProjects();
    }

    private void RefreshRecentProjects()
    {
        RecentProjects.Clear();
        var n = 1;
        foreach (var path in Settings.Settings.RecentProjects)
        {
            var folder = Path.GetFileName(Path.GetDirectoryName(path)) ?? string.Empty;
            RecentProjects.Add(new MenuCommandItem($"_{n % 10} {Path.GetFileNameWithoutExtension(path)}   ({folder})", OpenRecentCommand, path));
            n++;
        }
        OnPropertyChanged(nameof(HasRecentProjects));
    }

    private async Task OpenRecentAsync(string path)
    {
        if (!File.Exists(path))
        {
            if (_dialogs.Confirm($"Dosya bulunamadı:\n{path}\n\nListeden kaldırılsın mı?"))
            {
                Settings.Settings.RecentProjects.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
                Settings.Save();
                RefreshRecentProjects();
            }
            return;
        }
        await OpenProjectAsync(path);
    }
}
