using System.Collections.ObjectModel;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Drawing;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Pano kütüphanesindeki cihaz satırı (projede kullanılan cihaz + panodaki durumu).</summary>
public sealed record PanelDeviceItem(DeviceRecord Record, string Reference, string Text, string Status);

/// <summary>Aktif sayfa türüne göre kütüphane içeriği ve proje genelindeki kablo eki görünümü.</summary>
public sealed partial class MainViewModel
{
    private RelayCommand? _junctionStyleCommand;
    private RelayCommand? _queueCommand;

    public RelayCommand QueuePanelDeviceCommand => _queueCommand ??= new RelayCommand(p => { if (p is PanelDeviceItem i) { QueuePanelDevice(i.Reference); } });

    public ObservableCollection<PanelDeviceItem> PanelDevices { get; } = [];

    public bool IsPanelContext => Session.IsPanelPage;
    public bool IsCoverContext => Session.ActivePage.Type == PageType.Cover;
    public bool IsSchematicContext => !IsPanelContext && !IsCoverContext;

    private string _libraryTab = "symbols";
    private Page? _tabPage;
    private bool _onlyUnplaced;
    private string _panelProgress = string.Empty;

    /// <summary>Kütüphane sekmesi: symbols, devices, panel, cover. Sayfa değişince sayfa türünün varsayılanına döner.</summary>
    public string LibraryTab
    {
        get => _libraryTab;
        set
        {
            if (SetField(ref _libraryTab, value))
            {
                if (value == "symbols")
                {
                    Library.Mode = LibraryMode.Symbols;
                }
                else if (value == "devices")
                {
                    Library.Mode = LibraryMode.Devices;
                }
                OnPropertyChanged(nameof(IsTabSymbols));
                OnPropertyChanged(nameof(IsTabDevices));
                OnPropertyChanged(nameof(IsTabPanel));
                OnPropertyChanged(nameof(IsTabCover));
                OnPropertyChanged(nameof(ShowSchematicLibrary));
                RefreshPageContext();
            }
        }
    }

    public bool IsTabSymbols { get => _libraryTab == "symbols"; set { if (value) { LibraryTab = "symbols"; } } }
    public bool IsTabDevices { get => _libraryTab == "devices"; set { if (value) { LibraryTab = "devices"; } } }
    public bool IsTabPanel { get => _libraryTab == "panel"; set { if (value) { LibraryTab = "panel"; } } }
    public bool IsTabCover { get => _libraryTab == "cover"; set { if (value) { LibraryTab = "cover"; } } }
    public bool ShowSchematicLibrary => _libraryTab is "symbols" or "devices";

    /// <summary>Pano sekmesinde yalnız henüz yerleşmemiş cihazlar.</summary>
    public bool OnlyUnplacedPanelDevices
    {
        get => _onlyUnplaced;
        set
        {
            if (SetField(ref _onlyUnplaced, value))
            {
                RefreshPageContext();
            }
        }
    }

    public string PanelProgressText { get => _panelProgress; private set => SetField(ref _panelProgress, value); }

    /// <summary>Aktif sayfa değiştiyse sekmeyi sayfa türünün varsayılanına çeker (devre: semboller, pano: pano, kapak: kapak).</summary>
    private void ResetLibraryTabForPage()
    {
        if (ReferenceEquals(_tabPage, Session.ActivePage))
        {
            return;
        }
        _tabPage = Session.ActivePage;
        LibraryTab = IsPanelContext ? "panel" : IsCoverContext ? "cover" : "symbols";
    }

    /// <summary>Kablo eki görünümü: dolu nokta (T ve çapraz eklerde).</summary>
    public bool IsJunctionDot => !Session.Document.Settings.Display.EplanJunctions;

    /// <summary>Kablo eki görünümü: Y (eğik dal) bağlantı.</summary>
    public bool IsJunctionY => Session.Document.Settings.Display.EplanJunctions;

    /// <summary>Parametre "dot" ya da "y": bütün projedeki kablo eklerini seçilen görünüme çevirir (tek geri alma adımı).</summary>
    public RelayCommand SetJunctionStyleCommand => _junctionStyleCommand ??= new RelayCommand(p =>
    {
        var y = p?.ToString() == "y";
        var display = Session.Document.Settings.Display;
        if (display.EplanJunctions == y)
        {
            return;
        }
        Session.SetDocumentProperty("Kablo eki görünümü", () => display.EplanJunctions, v => display.EplanJunctions = v, y);
        RefreshPageContext();
        StatusMessage = y ? "Kablo ekleri: Y bağlantı (bütün proje)" : "Kablo ekleri: dolu nokta (bütün proje)";
    });

    private void RefreshPageContext()
    {
        ResetLibraryTabForPage();
        OnPropertyChanged(nameof(IsPanelContext));
        OnPropertyChanged(nameof(IsCoverContext));
        OnPropertyChanged(nameof(IsSchematicContext));
        OnPropertyChanged(nameof(IsJunctionDot));
        OnPropertyChanged(nameof(IsJunctionY));
        if (!IsPanelContext || !IsTabPanel)
        {
            return;
        }
        var doc = Session.Document;
        var placedRefs = PanelPlacement.PlacedReferences(doc);
        var rows = PanelReports.DeviceLines(doc)
            .Where(l => l.Status != "Saha cihazı")
            .Where(l => (l.Mount == Core.Devices.Footprint.MountText(Core.Devices.MountType.Door)) == Session.ActivePage.PanelFront)
            .Select(l => new PanelDeviceItem(l.Record, l.Record.Reference,
                string.Join("  ", new[] { l.Record.Model, l.Record.Description }.Where(t => !string.IsNullOrWhiteSpace(t)).Take(1)),
                l.Status == "Kapakta" && !placedRefs.Contains(l.Record.Reference) ? "Yerleştirilmemiş" : l.Status))
            .ToList();
        var placed = rows.Count(r => r.Status is "Panoda" or "Kapakta");
        PanelProgressText = rows.Count == 0 ? "Şemada pano cihazı yok" : $"{placed} / {rows.Count} cihaz yerleşti" + (rows.Count - placed > 0 ? $" — {rows.Count - placed} kaldı" : " ✓");
        if (_onlyUnplaced)
        {
            rows = rows.Where(r => r.Status != "Panoda" && r.Status != "Kapakta").ToList();
        }
        if (rows.Count == PanelDevices.Count && rows.Zip(PanelDevices).All(t => t.First.Reference == t.Second.Reference && t.First.Status == t.Second.Status))
        {
            return;
        }
        PanelDevices.Clear();
        foreach (var r in rows)
        {
            PanelDevices.Add(r);
        }
    }

    /// <summary>
    /// Cihazı öbür görünümde gösterir: şemadan panoya ya da panodan şemaya geçer, cihazı seçer ve ortalar.
    /// Parametre etiket (metin ya da liste satırı) ya da boşsa seçili nesnenin etiketi.
    /// </summary>
    private void GoToDevice(object? parameter, bool toPanel)
    {
        var reference = parameter switch
        {
            string s => s,
            PanelDeviceItem item => item.Reference,
            _ => Session.SelectedObjects.Select(o => o switch
            {
                Core.Model.DeviceObject d => d.Reference,
                Core.Model.PanelDeviceObject pd => pd.Reference,
                _ => string.Empty,
            }).FirstOrDefault(r => r.Length > 0) ?? string.Empty,
        };
        if (reference.Length == 0)
        {
            StatusMessage = "Önce bir cihaz seçin.";
            return;
        }
        Core.Model.DrawingObject? target = toPanel ? Session.ShowInPanel(reference) : Session.ShowInSchematic(reference);
        if (target is null)
        {
            StatusMessage = toPanel ? $"{reference} panoya yerleştirilmemiş." : $"{reference} şemada bulunamadı.";
            return;
        }
        var bounds = Core.Editing.ObjectBounds.Get(target, _catalog);
        Canvas?.CenterOn(bounds.Center);
        StatusMessage = toPanel ? $"{reference} panoda." : $"{reference} şemada.";
    }

    /// <summary>Kütüphaneden sürüklenen cihazı panoya bırakır.</summary>
    public void DropPanelDevice(string reference, Point2D world)
    {
        if (!Session.IsPanelPage)
        {
            return;
        }
        if (DeviceRegistry.Find(Session.Document, reference) is not { } record)
        {
            return;
        }
        if (PanelPlacement.PlacedReferences(Session.Document).Contains(reference))
        {
            StatusMessage = $"{reference} zaten panoya yerleşmiş.";
            return;
        }
        StatusMessage = Session.PlacePanelDevice(record, world) is null
            ? $"{reference} yerleştirilemedi (kapak cihazı ya da saha cihazı)."
            : $"{reference} yerleştirildi.";
        RefreshPageContext();
    }

    /// <summary>Listede çift tıklanan cihazı tek başına sıraya alır; tuvale tıklayınca yerleşir.</summary>
    public void QueuePanelDevice(string reference)
    {
        if (!RequirePanel() || DeviceRegistry.Find(Session.Document, reference) is not { } record)
        {
            return;
        }
        Session.PanelPlaceQueue.Clear();
        Session.PanelPlaceQueue.Enqueue(record);
        ActiveTool = EditorTool.PanelDevice;
        StatusMessage = $"{reference}: yerleştirmek istediğiniz yere tıklayın.";
    }
}
