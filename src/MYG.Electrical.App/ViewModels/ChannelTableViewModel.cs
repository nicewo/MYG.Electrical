using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.App.Services;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Plc;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Kanal tablosunun bir satırı: adres salt okunur, işlev düzenlenir.</summary>
public sealed class ChannelRowViewModel(PlcChannel channel, string connected, string location) : ObservableObject
{
    private string _text = channel.Text;

    public PlcChannel Channel { get; } = channel;
    public string Device => Channel.Device.Reference;
    public string Address => Channel.Address;
    public string Kind => Channel.IsInput ? "Giriş" : "Çıkış";
    public string Connected { get; } = connected;
    public string Location { get; } = location;

    /// <summary>İşlev yazısı; "|" ya da Enter satır böler (şemada iki satır).</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (SetField(ref _text, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(IsChanged));
            }
        }
    }

    public bool IsChanged => Text.Trim() != Channel.Text;
}

/// <summary>
/// Kanal tablosu: PLC / modül / sürücü kanallarının işlev yazılarını Excel gibi toplu düzenler. Panodan yapıştırma
/// (adres sütunlu ya da sırayla), Excel'e kopyalama ve PLC yazılımına etiket tablosu (TIA Portal .xlsx, genel CSV).
/// Tamam → değişiklikler tek geri alma adımıyla uygulanır.
/// </summary>
public sealed class ChannelTableViewModel : ObservableObject
{
    public const string AllDevices = "Tüm cihazlar";

    private readonly IDialogService _dialogs;
    private readonly string _projectName;
    private string _filter;
    private string _search = string.Empty;
    private bool _onlyEmpty;
    private string _status = string.Empty;

    public ChannelTableViewModel(IEnumerable<ChannelRowViewModel> rows, string? device, IDialogService dialogs, string projectName)
    {
        _dialogs = dialogs;
        _projectName = projectName;
        Rows = new ObservableCollection<ChannelRowViewModel>(rows);
        Devices = [AllDevices, .. Rows.Select(r => r.Device).Distinct()];
        _filter = device is not null && Devices.Contains(device) ? device : AllDevices;
        View = CollectionViewSource.GetDefaultView(Rows);
        View.Filter = o => o is ChannelRowViewModel r && Visible(r);
        foreach (var r in Rows)
        {
            r.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ChannelRowViewModel.IsChanged))
                {
                    OnPropertyChanged(nameof(ChangeCount));
                }
            };
        }
        UpdateStatus();
    }

    public ObservableCollection<ChannelRowViewModel> Rows { get; }
    public ICollectionView View { get; }
    public IReadOnlyList<string> Devices { get; }

    public string Title => $"Kanal tablosu — {_projectName}";

    public string Filter
    {
        get => _filter;
        set
        {
            if (SetField(ref _filter, value ?? AllDevices))
            {
                Refresh();
            }
        }
    }

    public string Search
    {
        get => _search;
        set
        {
            if (SetField(ref _search, value ?? string.Empty))
            {
                Refresh();
            }
        }
    }

    /// <summary>Yalnız yazısı boş kanallar (yedekler ve henüz atanmamışlar).</summary>
    public bool OnlyEmpty
    {
        get => _onlyEmpty;
        set
        {
            if (SetField(ref _onlyEmpty, value))
            {
                Refresh();
            }
        }
    }

    public string Status { get => _status; private set => SetField(ref _status, value); }

    public int ChangeCount => Rows.Count(r => r.IsChanged);

    public IEnumerable<ChannelRowViewModel> VisibleRows => View.Cast<ChannelRowViewModel>();

    private bool Visible(ChannelRowViewModel r) =>
        (_filter == AllDevices || r.Device == _filter)
        && (!_onlyEmpty || r.Text.Trim().Length == 0)
        && (_search.Length == 0
            || r.Text.Contains(_search, StringComparison.CurrentCultureIgnoreCase)
            || r.Address.Contains(_search, StringComparison.OrdinalIgnoreCase)
            || r.Connected.Contains(_search, StringComparison.OrdinalIgnoreCase));

    private void Refresh()
    {
        View.Refresh();
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var visible = VisibleRows.ToList();
        var empty = visible.Count(r => r.Text.Trim().Length == 0);
        var inputs = visible.Count(r => r.Channel.IsInput);
        Status = $"{visible.Count} kanal ({inputs} giriş, {visible.Count - inputs} çıkış) · {empty} boş";
    }

    /// <summary>
    /// Panodaki metni görünen satırlara dağıtır (<paramref name="startRow"/> = seçili satır). Satır başında adres
    /// varsa (X0.0 Acil stop) o kanala gider. Yazılan satır sayısını döndürür.
    /// </summary>
    public int Paste(string text, ChannelRowViewModel? startRow)
    {
        var rows = VisibleRows.ToList();
        var channels = rows.Select(r => r.Channel).ToList();
        var start = startRow is null ? 0 : Math.Max(0, rows.IndexOf(startRow));
        var assignments = PlcChannels.Distribute(text, channels, start);
        foreach (var a in assignments)
        {
            rows.First(r => r.Channel == a.Channel).Text = a.Text;
        }
        UpdateStatus();
        Status += $" · {assignments.Count} satır yapıştırıldı";
        return assignments.Count;
    }

    /// <summary>Görünen satırlar Excel'e yapıştırılacak biçimde (sekme ayrılmış, başlıklı).</summary>
    public string CopyText()
    {
        var lines = new List<string> { "Cihaz\tAdres\tTür\tİşlev\tBağlı\tKonum" };
        lines.AddRange(VisibleRows.Select(r => string.Join('\t', r.Device, r.Address, r.Kind, PlcChannels.OneLine(r.Text), r.Connected, r.Location)));
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    /// <summary>Değişen kanallar (Tamam'da uygulanır).</summary>
    public IReadOnlyList<(DeviceObject Device, string PinId, string Text)> Changes() =>
        Rows.Where(r => r.IsChanged).Select(r => (r.Channel.Device, r.Channel.PinId, r.Text.Trim())).ToList();

    /// <summary>Tablodaki güncel yazılarla kanallar (dışa aktarma henüz uygulanmamış düzenlemeleri de içersin).</summary>
    private List<PlcChannel> Current() => VisibleRows.Select(r => r.Channel with { Text = r.Text.Trim() }).ToList();

    private string FilePrefix => _filter == AllDevices ? _projectName : $"{_projectName} {_filter.TrimStart('-', '=', '+')}";

    /// <summary>TIA Portal: PLC etiketleri → Etiket tablosu → İçe aktar (.xlsx).</summary>
    public void ExportTia()
    {
        var table = PlcChannels.TiaTagTable(Current(), out var skipped);
        if (table.Rows.Count == 0)
        {
            _dialogs.ShowInfo("Aktarılacak Siemens kanalı yok.\n\nTIA Portal tablosuna yalnız yazısı olan ve I0.0 / Q0.0 biçiminde adresli kanallar girer " +
                              "(S7-1200 kutuları). Delta / VEICHI için 'Sembol listesi (CSV)' kullanın.");
            return;
        }
        var path = _dialogs.SaveFile($"{FilePrefix} PLCTags.xlsx", "Excel (*.xlsx)|*.xlsx", "TIA Portal etiket tablosu");
        if (path is null)
        {
            return;
        }
        if (Write(() => Infrastructure.Reports.XlsxReportWriter.Write([table], path)))
        {
            Status = $"TIA Portal: {table.Rows.Count} etiket → {Path.GetFileName(path)}" + (skipped > 0 ? $" ({skipped} Siemens dışı kanal atlandı)" : "");
        }
    }

    /// <summary>Test listesi aktarımı (ana pencere verir): tablodaki güncel yazılarla.</summary>
    public Action<IReadOnlyList<PlcChannel>>? ExportTest { get; init; }

    public void ExportTestList() => ExportTest?.Invoke(Current());

    /// <summary>Genel sembol listesi CSV (ISPSoft, VEICHI, HMI programları; Excel'de açılır).</summary>
    public void ExportCsv()
    {
        var table = PlcChannels.SymbolList(Current());
        var path = _dialogs.SaveFile($"{FilePrefix} sembol listesi.csv", "CSV (*.csv)|*.csv", "Sembol listesi");
        if (path is null)
        {
            return;
        }
        if (Write(() => Infrastructure.Reports.CsvReportWriter.Write(table, path)))
        {
            Status = $"Sembol listesi: {table.Rows.Count} kanal → {Path.GetFileName(path)}";
        }
    }

    private bool Write(Action write)
    {
        try
        {
            write();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}");
            return false;
        }
    }
}
