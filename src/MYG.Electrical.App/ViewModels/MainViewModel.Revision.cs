using System.Globalization;
using System.Windows.Threading;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Revizyon izleme: yayından sonra değişen sayfaları işaretler, revizyon yayınlar.</summary>
public sealed partial class MainViewModel
{
    private RelayCommand? _publishRevisionCommand;
    private DispatcherTimer? _revisionTimer;

    /// <summary>Proje → Revizyon yayınla.</summary>
    public RelayCommand PublishRevisionCommand => _publishRevisionCommand ??= new RelayCommand(PublishRevision);

    /// <summary>Düzenlemeden kısa süre sonra sayfa işaretlerini yeniler (her tuşta tüm sayfaları özetlemesin).</summary>
    private void ScheduleRevisionMarks()
    {
        if (Session.Document.Baseline is null)
        {
            return;
        }
        _revisionTimer ??= CreateRevisionTimer();
        _revisionTimer.Stop();
        _revisionTimer.Start();
    }

    private DispatcherTimer CreateRevisionTimer()
    {
        var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1.2) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            UpdateRevisionMarks();
        };
        return t;
    }

    /// <summary>Yayından sonra değişen/eklenen sayfalar listede ● ile işaretlenir.</summary>
    private void UpdateRevisionMarks()
    {
        var changes = RevisionTracker.Changes(Session.Document);
        var changed = changes is null ? [] : changes.Changed.Concat(changes.Added).ToHashSet();
        foreach (var item in Pages)
        {
            item.ChangedSinceRevision = changed.Contains(item.Page);
            item.Refresh();
        }
    }

    private void PublishRevision()
    {
        var doc = Session.Document;
        var first = doc.Baseline is null;
        var changes = RevisionTracker.Changes(doc);
        if (!first && changes is { IsEmpty: true }
            && !_dialogs.Confirm($"Revizyon {doc.Baseline!.Revision} yayınından sonra değişiklik yok. Yine de yeni revizyon yayınlansın mı?"))
        {
            return;
        }
        var details = new List<string>();
        if (changes is not null)
        {
            details.AddRange(changes.Changed.Select(p => $"Değişti: {doc.Pages.IndexOf(p) + 1}. {p.Name}"));
            details.AddRange(changes.Added.Select(p => $"Eklendi: {doc.Pages.IndexOf(p) + 1}. {p.Name}"));
            details.AddRange(changes.RemovedPages.Select(n => $"Kaldırıldı: {n}"));
            if (changes.DevicesAdded.Count > 0)
            {
                details.Add($"Eklenen cihazlar: {string.Join(", ", changes.DevicesAdded)}");
            }
            if (changes.DevicesRemoved.Count > 0)
            {
                details.Add($"Kaldırılan cihazlar: {string.Join(", ", changes.DevicesRemoved)}");
            }
        }
        if (first)
        {
            details.Add($"{doc.Pages.Count} sayfa, {doc.Devices.Count} cihaz kaydı yayınlanacak.");
        }
        var vm = new RevisionViewModel(Session.UpcomingRevision, first, changes is null ? string.Empty : RevisionTracker.Summary(doc, changes), details,
            doc.Project.PreparedBy, DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
        if (!_dialogs.ShowRevision(vm))
        {
            return;
        }
        var stamped = Session.PublishRevision(vm.Change, vm.Name, vm.Date);
        UpdateRevisionMarks();
        StatusMessage = first
            ? $"Revizyon {vm.Revision} yayınlandı (ilk yayın). Bundan sonra değişen sayfalar ● ile işaretlenir."
            : $"Revizyon {vm.Revision} yayınlandı: {stamped} sayfa damgalandı.";
    }
}
