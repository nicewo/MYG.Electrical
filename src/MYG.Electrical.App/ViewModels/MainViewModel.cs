using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.App.Services;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Drawing;
using MYG.Electrical.Infrastructure.Logging;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using Serilog;

namespace MYG.Electrical.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;
    private readonly ProjectFileService _files;
    private readonly PdfExporter _pdf;
    private readonly ILogger _log;
    private readonly ISymbolCatalog _catalog;
    private readonly UpdateService _updates;
    private readonly IShellService _shell;
    private bool _checkingUpdates;

    private EditorSession _session;
    private string? _filePath;
    private PageItemViewModel? _selectedPage;
    private SymbolDefinition? _selectedSymbol;
    private EditorTool _activeTool = EditorTool.Select;
    private ImageObject? _pendingImage;
    private string _cursorText = "X 0  Y 0";
    private string _zoomText = "100 %";
    private string _statusMessage = "Hazır";

    public MainViewModel(IDialogService dialogs, ProjectFileService files, PdfExporter pdf, ILogger log, ISymbolCatalog catalog,
        UpdateService updates, IShellService shell, Core.Devices.DeviceLibrary devices, AppSettingsService settings)
    {
        Settings = settings;
        Devices = devices;
        Library = new LibraryViewModel(catalog, devices, settings, PlaceLibraryItem, EditLibraryDevice, DeleteLibraryDevice);
        BottomPanel = new BottomPanelViewModel(() => Session);
        _colorScheme = settings.GetColorScheme();
        _pdfMonochrome = settings.Settings.PdfMonochrome;
        _shell = shell;
        _updates = updates;
        _dialogs = dialogs;
        _files = files;
        _pdf = pdf;
        _log = log;
        _catalog = catalog;
        Properties = new PropertiesViewModel(dialogs, EditImage, () => Canvas?.InvalidateFileImages(), d => OpenDeviceProperties(d), OpenCoverTemplates, d => OpenChannelTable(d), SetProjectPaper);
        _coverTemplates = new Infrastructure.Library.CoverTemplateStore(settings.LibraryRoot);

        _session = CreateSession(NewDocument());
        AttachSession(_session);
        InitRecovery();

        NewCommand = new RelayCommand(NewProject);
        OpenCommand = new RelayCommand(() => _ = OpenProjectAsync(null));
        SaveCommand = new RelayCommand(() => Save(saveAs: false));
        SaveAsCommand = new RelayCommand(() => Save(saveAs: true));
        ExportPdfCommand = new RelayCommand(() => ExportPdf(activePageOnly: false));
        ExportPagePdfCommand = new RelayCommand(() => ExportPdf(activePageOnly: true));
        PrintCommand = new RelayCommand(PrintProject);
        UndoCommand = new RelayCommand(() => KeepPageFitted(() => Session.Undo()), () => Session.History.CanUndo);
        RedoCommand = new RelayCommand(() => KeepPageFitted(() => Session.Redo()), () => Session.History.CanRedo);
        DeleteCommand = new RelayCommand(() => Session.DeleteSelection(), HasSelection);
        CopyCommand = new RelayCommand(() => Session.CopySelection(), HasSelection);
        CutCommand = new RelayCommand(() => { Session.CopySelection(); Session.DeleteSelection(); }, HasSelection);
        PasteCommand = new RelayCommand(() => Session.Paste(), () => Session.CanPaste);
        SelectAllCommand = new RelayCommand(() => Session.SelectAll());
        RotateCommand = new RelayCommand(Rotate, () => ActiveTool.IsPlacementTool() || HasSelection());
        NudgeCommand = new RelayCommand(p => Nudge(p as string), _ => HasSelection());
        AlignCommand = new RelayCommand(p => Arrange(() => Session.AlignSelection(Enum.Parse<AlignMode>(p?.ToString() ?? "Left")), "hizalandı"),
            _ => Session.SelectedObjects.Count > 1);
        DistributeCommand = new RelayCommand(p => Arrange(() => Session.DistributeSelection(p?.ToString() != "v"), "aralığı eşitlendi"),
            _ => Session.SelectedObjects.Count > 2);
        SameSizeCommand = new RelayCommand(p => Arrange(() => Session.MakeSameSize(p?.ToString() is "w" or "both", p?.ToString() is "h" or "both"), "boyutlandı"),
            _ => Session.SelectedObjects.Count(o => o is RectangleObject or ImageObject) > 1);
        ZOrderCommand = new RelayCommand(p => Session.MoveZOrder(Enum.Parse<ZOrderMove>(p?.ToString() ?? "ToFront")), _ => HasSelection());
        ZoomInCommand = new RelayCommand(() => Canvas?.ZoomIn());
        ZoomOutCommand = new RelayCommand(() => Canvas?.ZoomOut());
        ZoomFitCommand = new RelayCommand(() => Canvas?.ZoomToFit());
        SetToolCommand = new RelayCommand(p => ActiveTool = p is EditorTool t ? t : Enum.Parse<EditorTool>(p?.ToString() ?? nameof(EditorTool.Select)));
        InsertImageCommand = new RelayCommand(InsertImage);
        AddSchematicPageCommand = new RelayCommand(() => Session.AddPage(PageType.Schematic));
        InitPanelCommands();
        AddCoverPageCommand = new RelayCommand(AddCoverPage);
        DeletePageCommand = new RelayCommand(DeleteActivePage, () => Session.Document.Pages.Count > 1);
        MovePageUpCommand = new RelayCommand(() => Session.MovePage(Session.ActivePage, -1));
        MovePageDownCommand = new RelayCommand(() => Session.MovePage(Session.ActivePage, +1));
        NextPageCommand = new RelayCommand(() => StepPage(+1));
        PreviousPageCommand = new RelayCommand(() => StepPage(-1));
        OpenLogFolderCommand = new RelayCommand(OpenLogFolder);
        CheckUpdatesCommand = new RelayCommand(() => _ = CheckForUpdatesAsync(manual: true), () => !_checkingUpdates);
        AboutCommand = new RelayCommand(() => _dialogs.ShowAbout(
            new AboutViewModel(_updates.CurrentVersion, _updates.IsInstalled, _shell, () => _ = CheckForUpdatesAsync(manual: true))));
        ShortcutsCommand = new RelayCommand(() => _dialogs.ShowShortcuts());
        UserGuideCommand = new RelayCommand(() => _dialogs.ShowGuide(null));
        ContextHelpCommand = new RelayCommand(() => _dialogs.ShowGuide(Core.Help.GuideIndex.TopicFor(
            Session.ActivePage.Type, Session.SelectedObjects, Session.SelectedWire is not null, _catalog.Find)));
        SourceCodeCommand = new RelayCommand(() => _shell.OpenUrl(BrandInfo.RepositoryUrl));
        WebsiteCommand = new RelayCommand(() => _shell.OpenUrl(BrandInfo.WebsiteUrl));
        ReportIssueCommand = new RelayCommand(() => _shell.OpenUrl(BrandInfo.IssuesUrl));
        OpenSampleCommand = new RelayCommand(p => _ = OpenSampleAsync(SamplePath(p)), p => File.Exists(SamplePath(p)));
        PlacePotentialCommand = new RelayCommand(p => PlacePotential(p as string));
        PlacePageLinkCommand = new RelayCommand(PlacePageLink);
        NumberWiresCommand = new RelayCommand(p => NumberWires(string.Equals(p as string, "all", StringComparison.Ordinal)));
        RenumberDevicesCommand = new RelayCommand(RenumberDevices);
        WireLabelFormatCommand = new RelayCommand(EditWireLabelFormat);
        ArrangeLabelsCommand = new RelayCommand(p => ArrangeLabels(string.Equals(p as string, "all", StringComparison.Ordinal)));
        PlaceTerminalCommand = new RelayCommand(p => PlaceTerminal(p as string ?? "iec.terminal"));
        BridgeTerminalsCommand = new RelayCommand(BridgeTerminals, () => SelectedTerminalCount() >= 2);
        RemoveBridgesCommand = new RelayCommand(RemoveBridges, () => SelectedTerminalCount() >= 1);
        CycleLabelCommand = new RelayCommand(CycleLabel, () => Session.SelectedObjects.OfType<DeviceObject>().Any());
        PlaceDevicePinCommand = new RelayCommand(p => StartPinTool(p as string));
        DrawDeviceBoxCommand = new RelayCommand(() => ActiveTool = EditorTool.DeviceBox);
        CreateDeviceCommand = new RelayCommand(CreateDeviceFromSelection);
        _userLibrary = new Infrastructure.Library.UserLibraryStore(settings.LibraryRoot);
        ExportReportsCommand = new RelayCommand(ExportReportsXlsx);
        ExportReportCsvCommand = new RelayCommand(p => ExportReportCsv(p is Core.Reports.ReportKind k ? k : Enum.Parse<Core.Reports.ReportKind>(p?.ToString() ?? "DeviceList")));
        ExportWiringChecklistHtmlCommand = new RelayCommand(ExportWiringChecklistHtml);
        OpenColorSettingsCommand = new RelayCommand(OpenColorSettings);
        RunDrcCommand = new RelayCommand(() => BottomPanel.RunDrc());
        CoverTemplatesCommand = new RelayCommand(OpenCoverTemplates);
        InsertFieldCommand = new RelayCommand(p => InsertField(p as string));
        LibraryFolderCommand = new RelayCommand(ChooseLibraryFolder);
        AiProjectCommand = new RelayCommand(OpenAiProject);
        OpenLibraryFolderCommand = new RelayCommand(OpenLibraryFolder);
        StartLibraryWatcher();
    }

    // ---------- Kapak / bilgi alanları ----------

    private Infrastructure.Library.CoverTemplateStore _coverTemplates;

    public RelayCommand CoverTemplatesCommand { get; }
    public RelayCommand InsertFieldCommand { get; }

    /// <summary>Menüdeki "Bilgi alanı" listesi (her öğe kendi komutunu taşır: alt menü açılır pencerede olduğu için).</summary>
    public IReadOnlyList<MenuCommandItem> PlaceableFields => _placeableFields ??=
        TitleBlockFields.Placeable.Select(f => new MenuCommandItem(f.Label, InsertFieldCommand, f.Key)).ToList();

    private IReadOnlyList<MenuCommandItem>? _placeableFields;

    /// <summary>Yeni proje: varsayılan kapak şablonuyla (okunamazsa Standart, durum çubuğunda bildirilir).</summary>
    private ProjectDocument NewDocument()
    {
        var (template, error) = _coverTemplates.Load(Settings.Settings.DefaultCoverTemplate);
        if (error is not null)
        {
            _log.Warning("Kapak şablonu: {Error}", error);
            StatusMessage = error;
        }
        return ProjectDocument.CreateNew(cover: template);
    }

    /// <summary>Yeni kapak sayfası varsayılan şablonla başlar.</summary>
    private void AddCoverPage()
    {
        var page = Session.AddPage(PageType.Cover);
        var (template, error) = _coverTemplates.Load(Settings.Settings.DefaultCoverTemplate);
        Session.ApplyCoverTemplate(template, page);
        StatusMessage = error ?? $"Kapak sayfası eklendi ({template.Name} şablonu)";
    }

    private void OpenCoverTemplates() =>
        _dialogs.ShowCoverTemplates(new CoverTemplatesViewModel(_coverTemplates, Settings, () => Session, _dialogs));

    /// <summary>Bilgi alanını sayfanın ortasına koyar ve seçer (sürükleyip yerleştirilir).</summary>
    private void InsertField(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }
        var area = Core.Rendering.PageLayout.DrawingArea(Session.ActivePage, Session.Document.Settings.Frame);
        var center = Session.Snap(area.Center);
        var logo = key == TitleBlockFields.Logo;
        Session.AddObject(new FieldObject
        {
            X = center.X, Y = center.Y, Field = key, Label = TitleBlockFields.LabelOf(key), ShowLabel = !logo,
            Height = logo ? 30 : FieldObject.DefaultHeightMm, Align = Core.Rendering.TextAlign.Center,
        });
        ActiveTool = EditorTool.Select;
        StatusMessage = $"Bilgi alanı eklendi: {TitleBlockFields.LabelOf(key)} — sürükleyerek taşıyın, sağ alt tutamaçla boyutlandırın";
    }

    // ---------- Kütüphane ----------

    public AppSettingsService Settings { get; }
    public Core.Devices.DeviceLibrary Devices { get; }
    public LibraryViewModel Library { get; }

    /// <summary>Cihaz kütüphanesinden yerleştirilecek şablon (sembol aracı bununla birlikte çalışır).</summary>
    public Core.Devices.DeviceTemplate? PendingDevice
    {
        get => _pendingDevice;
        private set => SetField(ref _pendingDevice, value);
    }

    private Core.Devices.DeviceTemplate? _pendingDevice;

    /// <summary>Kütüphaneden çift tık / Yerleştir: sembol aracını o sembol veya cihazla başlatır.</summary>
    private void PlaceLibraryItem(LibraryItemViewModel item)
    {
        if (item.Symbol is null)
        {
            return;
        }
        PendingDevice = item.Template;
        if (ReferenceEquals(_selectedSymbol, item.Symbol))
        {
            ActiveTool = EditorTool.Symbol;
        }
        else
        {
            SelectedSymbol = item.Symbol;
        }
        StatusMessage = item.IsDevice
            ? $"Cihaz: {item.Name} · tıklayarak yerleştirin · R: döndür · Esc: bitir"
            : ToolHint(EditorTool.Symbol);
    }

    /// <summary>Cihaz özellikleri penceresi (çift tık veya sağ panelden).</summary>
    public void OpenDeviceProperties(DeviceObject device)
    {
        var vm = new DevicePropertiesViewModel(Session, device);
        if (_dialogs.ShowDeviceProperties(vm, _catalog, path => _shell.OpenUrl(path)))
        {
            StatusMessage = $"{device.Reference} güncellendi.";
        }
    }

    /// <summary>Kütüphaneden sürükle-bırak: bırakılan noktaya (grid'e oturtulmuş) yerleştirir.</summary>
    public void DropLibraryItem(LibraryItemViewModel item, Point2D world)
    {
        var p = Session.Snap(world);
        if (item.Template is { } t)
        {
            Session.PlaceDevice(t, p);
        }
        else if (item.Symbol is { } s)
        {
            Session.PlaceSymbol(s, p);
        }
        Settings.AddRecent(item.Id);
        StatusMessage = $"{item.Name} yerleştirildi.";
    }

    // ---------- Potansiyel, sayfa bağlantısı, kablo numarası ----------

    public RelayCommand PlacePotentialCommand { get; }
    public RelayCommand PlacePageLinkCommand { get; }
    public RelayCommand NumberWiresCommand { get; }
    public RelayCommand ArrangeLabelsCommand { get; }
    public RelayCommand WireLabelFormatCommand { get; }

    /// <summary>Kablo etiketi tasarımı: format projeye kaydedilir (geri alınabilir).</summary>
    private void EditWireLabelFormat()
    {
        var vm = new WireLabelDesignerViewModel(Session.Document, Session.Network);
        if (!_dialogs.ShowWireLabelDesigner(vm))
        {
            return;
        }
        var settings = Session.Document.Settings;
        Session.SetDocumentProperty("Kablo etiketi formatı", () => settings.WireLabel, v => settings.WireLabel = v, vm.ToSettings());
        StatusMessage = $"Kablo etiketi: {vm.PresetName} · {vm.Example} (Raporlar → Kablo etiketleri ile yazıcı listesi)";
    }
    public RelayCommand CycleLabelCommand { get; }
    public RelayCommand BridgeTerminalsCommand { get; }
    public RelayCommand PlaceTerminalCommand { get; }

    /// <summary>Klemens aracı: sağa doğru tıkladıkça aynı blokta numara artar (-X1:1, 2, 3...).</summary>
    private void PlaceTerminal(string symbolId)
    {
        if (_catalog.Find(symbolId) is not { } symbol)
        {
            return;
        }
        PendingDevice = null;
        if (ReferenceEquals(_selectedSymbol, symbol))
        {
            ActiveTool = EditorTool.Symbol;
        }
        else
        {
            SelectedSymbol = symbol;
        }
        StatusMessage = "Klemens: aynı hizada sağa doğru tıklayın, numara artar · aynı potansiyeldeki komşu kendiliğinden köprülenir · Esc: bitir";
    }
    public RelayCommand RemoveBridgesCommand { get; }

    private int SelectedTerminalCount() => Session.SelectedObjects.Count(Core.Devices.TerminalStrips.IsTerminal);

    private void BridgeTerminals()
    {
        var n = Session.BridgeSelectedTerminals();
        StatusMessage = n == 0 ? "Köprülenecek klemens yok: aynı sıradaki klemensleri seçin (zaten köprülü olabilir)." : $"{n} köprü eklendi.";
    }

    private void RemoveBridges()
    {
        var n = Session.RemoveSelectedBridges();
        StatusMessage = n == 0 ? "Seçili klemenslerde köprü yok." : $"{n} köprü kaldırıldı.";
    }
    public RelayCommand RenumberDevicesCommand { get; }

    // ---------- Cihaz tasarımı (EPLAN tarzı PLC / cihaz kutusu) ----------

    public RelayCommand PlaceDevicePinCommand { get; }
    public RelayCommand DrawDeviceBoxCommand { get; }
    public RelayCommand CreateDeviceCommand { get; }

    private Infrastructure.Library.UserLibraryStore _userLibrary;
    /// <summary>Pin hazırları: araç adı → (işlev, ilk ad). Aynı işlevin farklı hazırları (DI1 / AI1) ayrı sayılır.</summary>
    private static readonly Dictionary<string, (PinFunction Function, string First)> PinKinds = new(StringComparer.Ordinal)
    {
        ["input"] = (PinFunction.Input, "X0.0"),
        ["output"] = (PinFunction.Output, "Y0.0"),
        ["di"] = (PinFunction.Input, "DI1"),
        ["do"] = (PinFunction.Output, "DO1"),
        ["ai"] = (PinFunction.Input, "AI1"),
        ["ao"] = (PinFunction.Output, "AO1"),
        ["plus"] = (PinFunction.SupplyPositive, "24V"),
        ["minus"] = (PinFunction.SupplyNegative, "0V"),
        ["power"] = (PinFunction.Power, "L1"),
        ["motor"] = (PinFunction.Power, "U"),
        ["pe"] = (PinFunction.ProtectiveEarth, "PE"),
        ["relay"] = (PinFunction.ContactCommon, "NO"),
        ["comm"] = (PinFunction.Communication, "A+"),
        ["general"] = (PinFunction.General, "1"),
    };

    private readonly Dictionary<string, string> _nextPinName = [];
    private readonly Dictionary<string, Core.Devices.PinSequence> _pinSequence = [];
    private string _pinKind = "general";
    private bool _askPinName = true;
    private bool _pinAutoContinue = true;
    private DevicePinObject? _pendingPin;

    /// <summary>Pin aracının şablonu (sıradaki ad ve işlev); çizim alanında hayalet olarak görünür.</summary>
    public DevicePinObject? PendingPin
    {
        get => _pendingPin;
        private set => SetField(ref _pendingPin, value);
    }

    private void StartPinTool(string? kind)
    {
        _pinKind = kind is not null && PinKinds.ContainsKey(kind) ? kind : "general";
        var (function, first) = PinKinds[_pinKind];
        PendingPin = new DevicePinObject
        {
            Name = _nextPinName.GetValueOrDefault(_pinKind, first),
            Function = function,
            Rotation = DevicePinObject.DefaultRotation(function),
        };
        _askPinName = true; // araç her seçildiğinde ilk tıklamada ad sorulur
        ActiveTool = EditorTool.DevicePin;
        StatusMessage = "Pin: tıklayın, bağlantı adını yazın (L1, U, DI1, X0.0...) · sonraki pinler kendiliğinden (L2, V, DI2...) · R: yön · Esc: bitir";
    }

    /// <summary>Çizim alanından: pin aracıyla tıklandı. Ad sorulur (ilk pin) veya sıradaki adla eklenir.</summary>
    public void OnDevicePinRequested(DevicePinObject pin)
    {
        if (_askPinName)
        {
            var vm = new PinNameViewModel(pin.Name, pin.Function, _pinSequence.GetValueOrDefault(_pinKind), _pinAutoContinue);
            if (!_dialogs.ShowPinName(vm))
            {
                return;
            }
            pin.Name = vm.Name.Trim();
            if (pin.Function != vm.Function.Value)
            {
                pin.Rotation = DevicePinObject.DefaultRotation(vm.Function.Value) + (pin.Rotation - DevicePinObject.DefaultRotation(pin.Function));
            }
            pin.Function = vm.Function.Value;
            pin.Description = vm.Description.Trim();
            _pinSequence[_pinKind] = vm.Sequence.Value;
            _pinAutoContinue = vm.AutoContinue;
            _askPinName = !vm.AutoContinue;
        }

        var duplicate = Session.ActivePage.Objects.OfType<DevicePinObject>()
            .Any(p => string.Equals(p.Name, pin.Name, StringComparison.OrdinalIgnoreCase));
        Session.ApplyPinTextDefaults(pin); // son ayarlanan yazı yeri ve boyu devam eder
        Session.AddObject(pin, select: false);
        var next = Core.Devices.PinNaming.Next(pin.Name, _pinSequence.GetValueOrDefault(_pinKind));
        _nextPinName[_pinKind] = next;
        // Şablonun yönü işlevin varsayılanıdır; R ile yapılan döndürme çizim alanında ayrıca eklenir
        PendingPin = new DevicePinObject { Name = next, Function = pin.Function, Rotation = DevicePinObject.DefaultRotation(pin.Function) };
        StatusMessage = (duplicate ? $"Dikkat: '{pin.Name}' bu sayfada zaten var. " : "") + $"{pin.Name} eklendi · sıradaki: {next}";
    }

    /// <summary>Seçili kutu/çizgi/metin/pinlerden cihaz oluşturur, kullanıcı kütüphanesine ve sol listeye ekler.</summary>
    private void CreateDeviceFromSelection()
    {
        var selected = Session.SelectedObjects.ToList();
        var pins = selected.OfType<DevicePinObject>().Count();
        if (pins == 0)
        {
            _dialogs.ShowInfo("Önce cihazın kutusunu ve pinlerini seçin (alan seçimiyle).\n\n" +
                              "Pin eklemek için: Ekle → Cihaz tasarımı → Giriş / Çıkış / Güç pini.\n" +
                              "Kutu için: Ekle → Cihaz tasarımı → Cihaz kutusu.");
            return;
        }
        var categories = Devices.All.Select(d => d.Category).Concat(_catalog.All.Select(c => c.Category))
            .Concat(CreateDeviceViewModel.AllKinds.Select(k => k.Value.Category))
            .Distinct().Order(StringComparer.CurrentCulture).ToList();
        var shapes = selected.Count(o => o is LineObject or RectangleObject or TextObject or ImageObject);
        var vm = new CreateDeviceViewModel(categories, pins, shapes);
        // Kutuya tanım yazıldıysa harfi oradan (-A5 → A), açıklama da kütüphane açıklaması olarak önerilir
        if (selected.OfType<RectangleObject>().Where(r => r.IsDeviceBox).MaxBy(r => r.Width * r.Height) is { } box)
        {
            var letters = new string(box.DeviceReference.SkipWhile(c => !char.IsLetter(c)).TakeWhile(char.IsLetter).ToArray());
            if (letters.Length > 0)
            {
                vm.Prefix = letters.ToUpperInvariant();
            }
            if (box.DeviceDescription.Length > 0 && vm.Description.Length == 0)
            {
                vm.Description = box.DeviceDescription;
            }
        }
        if (!_dialogs.ShowCreateDevice(vm))
        {
            return;
        }
        Core.Devices.DeviceBuildResult result;
        try
        {
            result = Core.Devices.DeviceBuilder.Build(selected, vm.ToOptions(), id => _catalog.Find(id) is not null || Devices.Find(id) is not null,
                id => Session.Document.FindResource(id)?.Data);
            _userLibrary.Save(result.Symbol, result.Template);
        }
        catch (Core.Devices.DeviceBuildException ex)
        {
            _dialogs.ShowError(ex.Message);
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Kullanıcı kütüphanesi yazılamadı");
            _dialogs.ShowError($"Cihaz kütüphaneye kaydedilemedi:\n{ex.Message}");
            return;
        }
        if (_catalog is SymbolCatalog catalog)
        {
            catalog.AddOrReplace(result.Symbol);
        }
        Devices.AddOrReplace(result.Template);
        Library.Sync(result.Template.Id);
        if (vm.ReplaceDrawing)
        {
            Session.ReplaceWithDevice(selected, result.Template, result.Origin);
        }
        ActiveTool = EditorTool.Select;
        StatusMessage = $"'{result.Template.Name}' kütüphaneye eklendi ({result.Symbol.ConnectionPoints.Count} pin, {result.Template.Category})."
            + (result.Warnings.Count > 0 ? " " + string.Join(" ", result.Warnings) : "");
        _log.Information("Kullanıcı cihazı oluşturuldu: {Id} → {File}", result.Template.Id, _userLibrary.DeviceFileOf(result.Template.Id));
    }
    public RelayCommand ExportReportsCommand { get; }
    public RelayCommand ExportReportCsvCommand { get; }
    public RelayCommand ExportWiringChecklistHtmlCommand { get; }
    public RelayCommand OpenColorSettingsCommand { get; }
    public RelayCommand RunDrcCommand { get; }

    public BottomPanelViewModel BottomPanel { get; }

    // ---------- Renkler ----------

    private Core.Rendering.ColorScheme _colorScheme;
    private bool _pdfMonochrome;

    /// <summary>Şema renkleri (ayarlardan; çizim alanı ve PDF).</summary>
    public Core.Rendering.ColorScheme ColorScheme
    {
        get => _colorScheme;
        private set => SetField(ref _colorScheme, value);
    }

    /// <summary>Tüm proje PDF'ine rapor sayfaları ekle.</summary>
    public bool PdfReports
    {
        get => Settings.Settings.PdfReports;
        set
        {
            if (Settings.Settings.PdfReports != value)
            {
                Settings.Settings.PdfReports = value;
                Settings.Save();
                OnPropertyChanged();
            }
        }
    }

    /// <summary>PDF'i siyah-beyaz aktar (renkli şema yerine).</summary>
    public bool PdfMonochrome
    {
        get => _pdfMonochrome;
        set
        {
            if (SetField(ref _pdfMonochrome, value))
            {
                Settings.Settings.PdfMonochrome = value;
                Settings.Save();
            }
        }
    }

    private void OpenColorSettings()
    {
        var vm = new ColorSettingsViewModel(ColorScheme);
        if (_dialogs.ShowColorSettings(vm))
        {
            ColorScheme = vm.Result;
            Settings.SetColorScheme(ColorScheme);
            StatusMessage = "Renk ayarları kaydedildi.";
        }
    }

    // ---------- Raporlar ----------

    private Core.Reports.ReportTable CreateReport(Core.Reports.ReportKind kind) =>
        Core.Pages.OutputText.Translate(Core.Reports.ProjectReports.Create(kind, Session.Document, Session.Network, Session.Catalog), Session.Document);

    private void ExportReportsXlsx()
    {
        var path = _dialogs.SaveFile($"{Session.Document.Project.Name} raporlar", "Excel çalışma kitabı (*.xlsx)|*.xlsx", "Raporları Excel'e aktar");
        if (path is null)
        {
            return;
        }
        try
        {
            var tables = Enum.GetValues<Core.Reports.ReportKind>().Where(k => !k.ToString().StartsWith("Panel") || Session.Document.Pages.Any(Core.Cabinet.PanelGeometry.IsPanelPage)).Select(CreateReport).ToList();
            Infrastructure.Reports.XlsxReportWriter.Write(tables, path);
            StatusMessage = $"Raporlar oluşturuldu: {Path.GetFileName(path)} ({string.Join(", ", tables.Select(t => $"{t.Title} {t.Rows.Count}"))})";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Rapor yazılamadı: {Path}", path);
            _dialogs.ShowError($"Rapor yazılamadı:\n{ex.Message}\n\nDosya Excel'de açıksa kapatıp tekrar deneyin.");
        }
    }

    private void ExportReportCsv(Core.Reports.ReportKind kind)
    {
        var path = _dialogs.SaveFile($"{Session.Document.Project.Name} {Core.Reports.ProjectReports.FileName(kind)}", "CSV (*.csv)|*.csv", "Raporu CSV olarak kaydet");
        if (path is null)
        {
            return;
        }
        try
        {
            var table = CreateReport(kind);
            Infrastructure.Reports.CsvReportWriter.Write(table, path);
            StatusMessage = $"{table.Title}: {table.Rows.Count} satır → {Path.GetFileName(path)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Rapor yazılamadı: {Path}", path);
            _dialogs.ShowError($"Rapor yazılamadı:\n{ex.Message}");
        }
    }

    private void ExportWiringChecklistHtml()
    {
        var info = Session.Document.Project;
        var path = _dialogs.SaveFile($"{info.Name} {Core.Reports.ProjectReports.FileName(Core.Reports.ReportKind.PanelWiringList)} telefon", "HTML (*.html)|*.html", "Kablolama listesini telefon için kaydet");
        if (path is null)
        {
            return;
        }
        try
        {
            var table = CreateReport(Core.Reports.ReportKind.PanelWiringList);
            var id = info.ProjectNumber.Trim().Length > 0 ? info.ProjectNumber.Trim() : info.Name;
            var html = Core.Reports.WiringChecklistHtml.Build(table, info.Name, info.Revision, id, Core.Pages.OutputText.Of(Session.Document));
            File.WriteAllText(path, html, new System.Text.UTF8Encoding(false));
            StatusMessage = $"{table.Title}: {table.Rows.Count} satır → {Path.GetFileName(path)} (telefona aktarıp tarayıcıda açın)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Kontrol listesi yazılamadı: {Path}", path);
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}");
        }
    }

    private void RenumberDevices()
    {
        if (!_dialogs.Confirm("Bütün cihaz etiketleri proje şablonuna göre (sayfa, kolon, yukarıdan aşağı) yeniden verilecek.\n" +
                              "Çok parçalı cihazların parçaları birlikte değişir. Geri almak için Ctrl+Z. Devam edilsin mi?"))
        {
            return;
        }
        var count = Session.RenumberDevices();
        StatusMessage = count == 0 ? "Etiketler zaten sıralı." : $"{count} cihazın etiketi değişti.";
    }

    /// <summary>Potansiyel / sayfa bağlantısı aracının şablonu.</summary>
    public SinglePinObject? PendingConnector
    {
        get => _pendingConnector;
        private set => SetField(ref _pendingConnector, value);
    }

    private SinglePinObject? _pendingConnector;

    private void PlacePotential(string? preset)
    {
        var (name, kind, voltage) = PotentialObject.Presets.FirstOrDefault(p => p.Name == preset);
        if (name is null)
        {
            name = "POT";
            kind = PotentialKind.Other;
            voltage = string.Empty;
        }
        PendingConnector = new PotentialObject { Name = name, PotentialKind = kind, Voltage = voltage };
        ActiveTool = EditorTool.Potential;
        StatusMessage = ToolHint(ActiveTool);
    }

    /// <summary>
    /// Sayfa bağlantısı adı: projede tek kalmış (eşi olmayan) bir bağlantı varsa onun adı önerilir, böylece
    /// ikinci uç diğer sayfaya aynı adla konur; yoksa yeni bir sıra numarası.
    /// </summary>
    private void PlacePageLink()
    {
        var names = Session.Document.Pages.SelectMany(p => p.Objects).OfType<PageLinkObject>()
            .Select(l => l.Name.Trim()).Where(n => n.Length > 0).ToList();
        var single = names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() == 1)?.Key;
        var next = 1;
        while (names.Contains(next.ToString(CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase))
        {
            next++;
        }
        PendingConnector = new PageLinkObject { Name = single ?? next.ToString(CultureInfo.InvariantCulture) };
        ActiveTool = EditorTool.PageLink;
        StatusMessage = ToolHint(ActiveTool);
    }

    private void NumberWires(bool all)
    {
        var count = Session.NumberWires(renumberAll: all);
        StatusMessage = count == 0 ? "Kablo numaraları zaten güncel." : $"{count} kabloya numara verildi (geri almak için Ctrl+Z).";
    }

    /// <summary>
    /// Çift tıkla yerinde yazılan değeri uygular. Cihaz etiketi başka parçalarda da kullanılıyorsa (kontak, PLC
    /// kanalı) yalnız bu parça mı, bütün cihaz mı yeniden adlandırılsın diye sorar.
    /// </summary>
    public void ApplyInlineText(Core.Editing.InlineTextTarget target, string text)
    {
        var allParts = false;
        if (target is { Kind: Core.Editing.InlineTextKind.DeviceReference, Owner: DeviceObject device } && Session.ReferenceIsShared(device)
            && !string.Equals(text.Trim(), device.Reference, StringComparison.Ordinal))
        {
            var answer = _dialogs.AskYesNoCancel(
                $"{device.Reference} etiketi başka parçalarda da (kontak, PLC kanalı...) kullanılıyor.\n\n" +
                $"Evet: bütün cihaz {text.Trim()} olsun (bütün parçalar)\nHayır: yalnızca bu parça {text.Trim()} olsun", "Cihaz etiketi");
            if (answer is null)
            {
                return;
            }
            allParts = answer.Value;
        }
        StatusMessage = Session.ApplyInlineText(target, text, allParts) ?? $"{target.Title} değiştirildi (geri almak için Ctrl+Z).";
    }

    private void ArrangeLabels(bool all)
    {
        var pages = Session.ArrangeLabels(allPages: all);
        StatusMessage = pages == 0
            ? "Etiketler zaten düzenli."
            : all ? $"{pages} sayfada etiketler düzenlendi (geri almak için Ctrl+Z)." : "Etiketler düzenlendi (geri almak için Ctrl+Z).";
    }

    private void CycleLabel()
    {
        if (Session.CycleLabelPlacement() == 0)
        {
            StatusMessage = "Etiketli bir cihaz seçin.";
        }
    }

    // ---------- Durum ----------

    public PropertiesViewModel Properties { get; }
    public ObservableCollection<PageItemViewModel> Pages { get; } = [];
    public ObservableCollection<ProjectNodeViewModel> ProjectTree { get; } = [];

    /// <summary>View tarafından atanır.</summary>
    public ICanvasController? Canvas { get; set; }

    public EditorSession Session
    {
        get => _session;
        private set
        {
            if (!ReferenceEquals(_session, value))
            {
                _session = value;
                ClearRecovery(); // önceki proje kaydedildi ya da bırakıldı
                AttachSession(value);
                OnPropertyChanged();
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(GridVisible));
                OnPropertyChanged(nameof(SnapEnabled));
                OnPropertyChanged(nameof(ShowConnectionPoints));
            }
        }
    }

    public string Title
    {
        get
        {
            var name = _filePath is null ? Session.Document.Project.Name : Path.GetFileName(_filePath);
            return $"{name}{(Session.IsDirty ? " *" : string.Empty)} — MYG Electrical";
        }
    }

    public PageItemViewModel? SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (SetField(ref _selectedPage, value) && value is not null)
            {
                Session.ActivePage = value.Page;
            }
        }
    }

    public SymbolDefinition? SelectedSymbol
    {
        get => _selectedSymbol;
        set
        {
            if (SetField(ref _selectedSymbol, value) && value is not null)
            {
                ActiveTool = EditorTool.Symbol;
            }
        }
    }

    /// <summary>Resim aracıyla yerleştirilmeyi bekleyen resim.</summary>
    public ImageObject? PendingImage
    {
        get => _pendingImage;
        private set => SetField(ref _pendingImage, value);
    }

    public EditorTool ActiveTool
    {
        get => _activeTool;
        set
        {
            if (SetField(ref _activeTool, value))
            {
                StatusMessage = ToolHint(value);
                if (value != EditorTool.Symbol)
                {
                    PendingDevice = null;
                }
                if (value != EditorTool.Symbol && _selectedSymbol is not null)
                {
                    // Aynı sembol kütüphaneden tekrar seçilebilsin
                    _selectedSymbol = null;
                    OnPropertyChanged(nameof(SelectedSymbol));
                }
            }
        }
    }

    public bool GridVisible
    {
        get => Session.Settings.GridVisible;
        set
        {
            Session.Settings.GridVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GridText));
            Canvas?.RefreshAll();
        }
    }

    public bool SnapEnabled
    {
        get => Session.Settings.SnapEnabled;
        set
        {
            Session.Settings.SnapEnabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GridText));
        }
    }

    public bool ShowConnectionPoints
    {
        get => Session.Settings.ShowConnectionPoints;
        set
        {
            Session.Settings.ShowConnectionPoints = value;
            OnPropertyChanged();
            Canvas?.RefreshAll();
        }
    }

    public string CursorText
    {
        get => _cursorText;
        private set => SetField(ref _cursorText, value);
    }

    public string ZoomText
    {
        get => _zoomText;
        private set => SetField(ref _zoomText, value);
    }

    public string GridText => string.Create(CultureInfo.CurrentCulture,
        $"Izgara {Session.GridSpacing:0.#} mm · {(GridVisible ? "görünür" : "gizli")} · Yakalama {(SnapEnabled ? "açık" : "kapalı")}");

    public string ActivePageText
    {
        get
        {
            var doc = Session.Document;
            var page = Session.ActivePage;
            return $"Sayfa {doc.Pages.IndexOf(page) + 1}/{doc.Pages.Count}: {page.Name} ({page.Format})";
        }
    }

    public string WireCountText => $"{Session.Wires.Count} kablo";

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetField(ref _statusMessage, value) && !value.StartsWith("Seç:", StringComparison.Ordinal))
            {
                BottomPanel?.AddMessage(value);
            }
        }
    }

    // ---------- Komutlar ----------

    public RelayCommand NewCommand { get; }
    public RelayCommand OpenCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand SaveAsCommand { get; }
    public RelayCommand ExportPdfCommand { get; }
    public RelayCommand ExportPagePdfCommand { get; }
    public RelayCommand PrintCommand { get; }
    public RelayCommand UndoCommand { get; }
    public RelayCommand RedoCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand CopyCommand { get; }
    public RelayCommand CutCommand { get; }
    public RelayCommand PasteCommand { get; }
    public RelayCommand SelectAllCommand { get; }
    public RelayCommand RotateCommand { get; }
    public RelayCommand AlignCommand { get; }
    public RelayCommand DistributeCommand { get; }
    public RelayCommand SameSizeCommand { get; }
    public RelayCommand ZOrderCommand { get; }
    public RelayCommand ZoomInCommand { get; }
    public RelayCommand ZoomOutCommand { get; }
    public RelayCommand ZoomFitCommand { get; }
    public RelayCommand SetToolCommand { get; }
    public RelayCommand InsertImageCommand { get; }
    public RelayCommand NudgeCommand { get; }
    public RelayCommand AddSchematicPageCommand { get; }
    public RelayCommand AddCoverPageCommand { get; }
    public RelayCommand DeletePageCommand { get; }
    public RelayCommand MovePageUpCommand { get; }
    public RelayCommand MovePageDownCommand { get; }
    public RelayCommand NextPageCommand { get; }
    public RelayCommand PreviousPageCommand { get; }
    public RelayCommand OpenLogFolderCommand { get; }
    public RelayCommand CheckUpdatesCommand { get; }

    public string VersionText => "v" + _updates.CurrentVersion;
    public RelayCommand AboutCommand { get; }
    public RelayCommand ShortcutsCommand { get; }
    public RelayCommand UserGuideCommand { get; }

    /// <summary>F1: seçime ve sayfaya uyan kılavuz konusu.</summary>
    public RelayCommand ContextHelpCommand { get; }
    public RelayCommand SourceCodeCommand { get; }
    public RelayCommand WebsiteCommand { get; }
    public RelayCommand ReportIssueCommand { get; }
    public RelayCommand OpenSampleCommand { get; }

    /// <summary>Kurulumla gelen örnek proje.</summary>
    /// <summary>Örnek proje: sürücüler, PLC, potansiyeller, sayfa bağlantıları ve numaralı kablolarla pompa istasyonu.</summary>
    /// <summary>Örnek projenin yolu; parametre dosya adıdır (menüden), yoksa pompa istasyonu.</summary>
    private static string SamplePath(object? fileName) =>
        Path.Combine(AppContext.BaseDirectory, "Samples", fileName as string is { Length: > 0 } name ? Path.GetFileName(name) : "PompaIstasyonu.myge");

    // ---------- Canvas geri bildirimleri ----------

    public void OnCursorMoved(Point2D world) =>
        CursorText = string.Create(CultureInfo.CurrentCulture, $"X {world.X:0.0}  Y {world.Y:0.0} mm");

    public void OnViewChanged(ViewTransform view) =>
        ZoomText = string.Create(CultureInfo.CurrentCulture, $"{view.Zoom * 100:0} %");

    // ---------- Proje işlemleri ----------

    /// <summary>Kapatma/yeni/açma öncesi kaydedilmemiş değişiklik kontrolü. false → işlem iptal.</summary>
    public bool ConfirmDiscardChanges()
    {
        if (!Session.IsDirty)
        {
            return true;
        }
        return _dialogs.ConfirmSaveChanges(Session.Document.Project.Name) switch
        {
            true => Save(saveAs: false),
            false => true,
            null => false,
        };
    }

    // ---------- Yapay zekâ ile proje (makine tarifi JSON) ----------

    private readonly AiProjectViewModel _aiProject = new();

    public RelayCommand AiProjectCommand { get; }

    /// <summary>Hazır komutu kopyalatır; yapay zekânın verdiği JSON'dan proje üretir ve yeni proje olarak açar.</summary>
    private void OpenAiProject()
    {
        while (_dialogs.ShowAiProject(_aiProject))
        {
            if (_aiProject.Spec is not { } spec || _catalog is not SymbolCatalog catalog)
            {
                return;
            }
            if (!ConfirmDiscardChanges())
            {
                return;
            }
            Core.Generation.GenerationResult result;
            try
            {
                result = Core.Generation.ProjectGenerator.Generate(spec, catalog);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException)
            {
                _log.Error(ex, "Makine tarifinden proje üretilemedi");
                _aiProject.Error = $"Proje üretilemedi: {ex.Message}";
                continue; // pencere hata mesajıyla yeniden açılır
            }
            _filePath = null;
            Session = CreateSession(result.Document);
            Session.IsDirty = true;
            StatusMessage = "Makine tarifinden proje oluşturuldu: " + result.Summary;
            _log.Information("Makine tarifinden proje: {Summary} ({Warnings} uyarı)", result.Summary, result.Warnings.Count);
            _dialogs.ShowInfo("Proje oluşturuldu.\n\n" + result.Summary +
                              (result.Warnings.Count > 0 ? "\n\nUyarılar:\n• " + string.Join("\n• ", result.Warnings) : "") +
                              "\n\nKaydetmeyi unutmayın (Ctrl+S). Değişiklik için yapay zekâya söyleyip yeni JSON'u tekrar yapıştırabilirsiniz.");
            return;
        }
    }

    private void NewProject()
    {
        if (!ConfirmDiscardChanges())
        {
            return;
        }
        _filePath = null;
        Session = CreateSession(NewDocument());
        StatusMessage = "Yeni proje oluşturuldu";
    }

    public async Task OpenProjectAsync(string? path)
    {
        if (!ConfirmDiscardChanges())
        {
            return;
        }
        path ??= _dialogs.OpenProjectFile();
        if (path is null)
        {
            return;
        }
        try
        {
            var result = await _files.OpenAsync(path);
            _filePath = path;
            RememberProject(path);
            Session = CreateSession(result.Document);
            StatusMessage = $"Açıldı: {Path.GetFileName(path)}";
            if (Session.OffGridPages().Count is var offGrid and > 0)
            {
                StatusMessage += $" — {offGrid} sayfa ızgara dışında (Proje → Sayfaları ızgaraya oturt)";
            }
            if (result.Warnings.Count > 0)
            {
                Session.IsDirty = true; // onarılan veriler kaydedilsin
                OnPropertyChanged(nameof(Title));
                _dialogs.ShowInfo("Proje açıldı, ancak bazı sorunlar onarıldı:\n\n• " + string.Join("\n• ", result.Warnings.Take(10)));
            }
        }
        catch (ProjectFormatException ex)
        {
            _log.Warning(ex, "Proje açılamadı: {Path}", path);
            _dialogs.ShowError(ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Proje dosyası okunamadı: {Path}", path);
            _dialogs.ShowError($"Dosya okunamadı:\n{ex.Message}");
        }
    }

    private bool Save(bool saveAs)
    {
        var path = _filePath;
        if (saveAs || path is null)
        {
            path = _dialogs.SaveProjectFile(Session.Document.Project.Name);
            if (path is null)
            {
                return false;
            }
        }
        try
        {
            // Çizimden oluşturulan (kullanıcı) cihaz sembolleri projeye gömülür: başka bilgisayarda da çizilsin
            ProjectSymbols.Embed(Session.Document, _catalog);
            Session.Document.Project.ModifiedDate = DateTime.Today.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);
            _files.Save(Session.Document, path);
            _filePath = path;
            Session.IsDirty = false;
            ClearRecovery();
            RememberProject(path);
            OnPropertyChanged(nameof(Title));
            StatusMessage = $"Kaydedildi: {Path.GetFileName(path)}";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Proje kaydedilemedi: {Path}", path);
            _dialogs.ShowError($"Proje kaydedilemedi:\n{ex.Message}");
            return false;
        }
    }

    private void ExportPdf(bool activePageOnly)
    {
        var doc = Session.Document;
        var suggested = activePageOnly ? $"{doc.Project.Name} - {Session.ActivePage.Name}" : doc.Project.Name;
        if (_dialogs.SavePdfFile(suggested) is not { } path)
        {
            return;
        }
        try
        {
            var options = new PdfExportOptions
            {
                Colors = PdfMonochrome ? Core.Rendering.ColorScheme.Monochrome : ColorScheme,
                PageIndices = activePageOnly ? [doc.Pages.IndexOf(Session.ActivePage)] : null,
                IncludeReports = PdfReports,
            };
            var warnings = _pdf.Export(doc, path, options);
            StatusMessage = $"PDF oluşturuldu: {Path.GetFileName(path)}";
            if (warnings.Count > 0)
            {
                _dialogs.ShowInfo("PDF oluşturuldu, ancak:\n\n• " + string.Join("\n• ", warnings));
            }
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            _log.Error(ex, "PDF oluşturulamadı: {Path}", path);
            _dialogs.ShowError($"PDF oluşturulamadı:\n{ex.Message}");
        }
    }

    /// <summary>Dosya → Yazdır…: PDF ile aynı sahne yolu ve renk ayarı (siyah-beyaz seçeneği dahil), vektörel.</summary>
    private void PrintProject()
    {
        var doc = Session.Document;
        try
        {
            var colors = PdfMonochrome ? Core.Rendering.ColorScheme.Monochrome : ColorScheme;
            var summary = Services.DirectPrinter.Print(doc, _catalog, Session.Network, doc.Pages.IndexOf(Session.ActivePage),
                colors, System.Windows.Application.Current?.MainWindow);
            if (summary is not null)
            {
                StatusMessage = "Yazdırma gönderildi";
                _dialogs.ShowInfo(summary);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.Printing.PrintQueueException
            or System.Printing.PrintSystemException or System.ComponentModel.Win32Exception)
        {
            _log.Error(ex, "Yazdırılamadı");
            _dialogs.ShowError($"Yazdırılamadı:\n{ex.Message}");
        }
    }

    // ---------- Resim ----------

    /// <summary>Ekle → Resim: dosya seç, boyut/saydamlık ayarla, projeye kopyala, tıklayarak yerleştir.</summary>
    private void InsertImage()
    {
        if (_dialogs.OpenImageFile() is not { } path)
        {
            return;
        }
        byte[] data;
        ImageDialogViewModel dialog;
        try
        {
            data = File.ReadAllBytes(path);
            dialog = new ImageDialogViewModel(data, Path.GetFileName(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            _log.Warning(ex, "Resim açılamadı: {Path}", path);
            _dialogs.ShowError($"Resim açılamadı:\n{ex.Message}");
            return;
        }
        if (!_dialogs.ShowImageDialog(dialog))
        {
            return;
        }

        var doc = Session.Document;
        var source = doc.AddResource(data, dialog.FileName);
        var render = dialog.TransparencyEnabled
            ? doc.AddResource(dialog.BuildRenderData(), Path.GetFileNameWithoutExtension(dialog.FileName) + "-saydam.png")
            : source;
        PendingImage = new ImageObject
        {
            Width = dialog.WidthMm,
            Height = dialog.HeightMm,
            SourceResourceId = source.Id,
            RenderResourceId = render.Id,
            TransparencyEnabled = dialog.TransparencyEnabled,
            TransparentColor = dialog.TransparentColor,
            Tolerance = dialog.Tolerance,
        };
        ActiveTool = EditorTool.Image;
        StatusMessage = "Resim: sol üst köşesini yerleştirmek için tıklayın (Esc: iptal)";
    }

    /// <summary>Seçili resmin boyut ve saydamlık ayarlarını değiştirir (tek geri alma adımı).</summary>
    private void EditImage(ImageObject image)
    {
        var doc = Session.Document;
        if (doc.FindResource(image.SourceResourceId) is not { } source)
        {
            _dialogs.ShowError("Resmin kaynak verisi projede bulunamadı.");
            return;
        }
        var dialog = new ImageDialogViewModel(source.Data, source.FileName, image);
        if (!_dialogs.ShowImageDialog(dialog))
        {
            return;
        }
        var render = dialog.TransparencyEnabled
            ? doc.AddResource(dialog.BuildRenderData(), Path.GetFileNameWithoutExtension(source.FileName) + "-saydam.png")
            : source;
        var settings = new ImageSettings(render.Id, dialog.TransparencyEnabled, dialog.TransparentColor, dialog.Tolerance);
        Session.SetProperty(image, "Resim ayarları",
            () => (image.Settings, image.Width, image.Height),
            v => (image.Settings, image.Width, image.Height) = v,
            (settings, dialog.WidthMm, dialog.HeightMm));
    }

    private void DeleteActivePage()
    {
        var page = Session.ActivePage;
        if (page.Objects.Count > 0
            && !_dialogs.Confirm($"'{page.Name}' sayfası ve üzerindeki {page.Objects.Count} nesne silinecek (Ctrl+Z ile geri alınabilir). Devam edilsin mi?"))
        {
            return;
        }
        Session.RemovePage(page);
    }

    private void StepPage(int delta)
    {
        var pages = Session.Document.Pages;
        var index = pages.IndexOf(Session.ActivePage) + delta;
        if (index >= 0 && index < pages.Count)
        {
            Session.ActivePage = pages[index];
        }
    }

    // ---------- Güncelleme ----------

    /// <summary>
    /// GitHub'daki son sürümü denetler; yeniyse arka planda indirir ve kullanıcıya şimdi mi yoksa kapanışta mı
    /// kurulacağını sorar (kaydedilmemiş çalışma kaybolmasın diye zorla yeniden başlatılmaz).
    /// </summary>
    public async Task CheckForUpdatesAsync(bool manual)
    {
        if (_checkingUpdates)
        {
            return;
        }
        if (!_updates.IsInstalled)
        {
            if (manual)
            {
                _dialogs.ShowInfo("Otomatik güncelleme yalnızca GitHub'daki Setup.exe ile kurulmuş sürümde çalışır.\n" +
                                  $"Şu an geliştirme derlemesi çalışıyor ({VersionText}).");
            }
            return;
        }

        _checkingUpdates = true;
        StatusMessage = "Güncelleme denetleniyor…";
        try
        {
            if (!await _updates.CheckAndDownloadAsync())
            {
                StatusMessage = $"Güncel sürüm: {VersionText}";
                if (manual)
                {
                    _dialogs.ShowInfo($"En güncel sürümü kullanıyorsunuz ({VersionText}).\n(İnternet yoksa denetlenemez; ayrıntı log dosyasında.)");
                }
                return;
            }

            StatusMessage = $"Yeni sürüm indirildi: v{_updates.PendingVersion}";
            if (_dialogs.Confirm($"MYG Electrical v{_updates.PendingVersion} indirildi (şu an {VersionText}).\n\n" +
                                 "Şimdi kurulup program yeniden başlatılsın mı?\nHayır derseniz program kapanınca kurulur."))
            {
                if (ConfirmDiscardChanges())
                {
                    _updates.ApplyAndRestart();
                    return;
                }
            }
            _updates.ApplyOnExit();
        }
        finally
        {
            _checkingUpdates = false;
        }
    }

    /// <summary>
    /// Örnek projeyi kaydedilmemiş yeni proje olarak açar: kaydederken konum sorulur, böylece program klasörüne
    /// (güncellemede silinir) yazılmaz.
    /// </summary>
    private async Task OpenSampleAsync(string path)
    {
        if (!ConfirmDiscardChanges())
        {
            return;
        }
        try
        {
            var result = await _files.OpenAsync(path);
            _filePath = null;
            Session = CreateSession(result.Document);
            StatusMessage = "Örnek proje açıldı (kaydederken yeni konum seçin)";
        }
        catch (Exception ex) when (ex is ProjectFormatException or IOException or UnauthorizedAccessException)
        {
            _log.Warning(ex, "Örnek proje açılamadı");
            _dialogs.ShowError($"Örnek proje açılamadı:\n{ex.Message}");
        }
    }

    private static void OpenLogFolder()
    {
        Directory.CreateDirectory(LogSetup.LogDirectory);
        Process.Start(new ProcessStartInfo(LogSetup.LogDirectory) { UseShellExecute = true });
    }

    /// <summary>
    /// Ok tuşlarıyla seçimi kaydırır. Parametre: "Left", "Right", "Up", "Down"; sonuna ":fine" eklenirse 1 mm,
    /// aksi halde bir grid adımı.
    /// </summary>
    private void Nudge(string? direction)
    {
        if (string.IsNullOrEmpty(direction))
        {
            return;
        }
        const double fineStepMm = 1.0;
        var parts = direction.Split(':');
        var step = parts.Length > 1 && parts[1] == "fine" ? fineStepMm : Session.GridSpacing;
        var (dx, dy) = parts[0] switch
        {
            "Left" => (-step, 0.0),
            "Right" => (step, 0.0),
            "Up" => (0.0, -step),
            _ => (0.0, step),
        };
        Session.MoveSelection(dx, dy);
    }

    /// <summary>R: yerleştirme aracındaysa önizlemeyi, değilse seçimi döndürür.</summary>
    private void Rotate()
    {
        if (ActiveTool.IsPlacementTool())
        {
            Canvas?.RotatePlacement();
        }
        else
        {
            Session.RotateSelection();
        }
    }

    private bool HasSelection() => Session.SelectedObjects.Count > 0;

    /// <summary>Hizala / eşitle / boyut: sonucu ve yakalama durumunu durum çubuğuna yazar.</summary>
    private void Arrange(Func<int> action, string verb)
    {
        var n = action();
        StatusMessage = n == 0
            ? "Değişen bir şey yok (zaten hizalı ya da yeterli nesne seçili değil)."
            : $"{n} nesne {verb} — {(SnapEnabled ? $"ızgaraya göre ({Session.GridSpacing:0.#} mm)" : "tam değerle (yakalama kapalı)")}.";
    }

    // ---------- Oturum bağlama ----------

    private EditorSession CreateSession(ProjectDocument doc)
    {
        if (_catalog is SymbolCatalog catalog && ProjectSymbols.Register(doc, catalog) > 0)
        {
            Library?.Sync();
        }
        var session = new EditorSession(doc, _catalog);
        session.SceneChanged += (_, _) => OnDocumentChanged();
        session.HistoryChanged += (_, _) => { MarkChanged(); ScheduleRevisionMarks(); OnPropertyChanged(nameof(Title)); NotifyPaper(); };
        session.WiresChanged += (_, _) => OnPropertyChanged(nameof(WireCountText));
        session.PagesChanged += (_, _) => RebuildPages();
        session.ActivePageChanged += (_, _) => SyncSelectedPage();
        return session;
    }

    /// <summary>Yeni oturumu panellere bağlar (alan zaten atanmış olmalı).</summary>
    private void AttachSession(EditorSession session)
    {
        Properties.Attach(session);
        BottomPanel?.OnSessionChanged();
        RebuildPages();
        OnPropertyChanged(nameof(GridText));
        OnPropertyChanged(nameof(WireCountText));
        NotifyPaper();
    }

    private void OnDocumentChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ActivePageText));
        foreach (var p in Pages)
        {
            p.Refresh();
        }
        RefreshPageContext();
    }

    private void RebuildPages()
    {
        Pages.Clear();
        var pages = Session.Document.Pages;
        for (var i = 0; i < pages.Count; i++)
        {
            Pages.Add(new PageItemViewModel(pages[i], i + 1));
        }
        ProjectTree.Clear();
        ProjectTree.Add(new ProjectNodeViewModel(Session.Document.Project.Name, Pages));
        UpdateRevisionMarks();
        SyncSelectedPage();
        OnPropertyChanged(nameof(Title));
    }

    private void SyncSelectedPage()
    {
        _selectedPage = Pages.FirstOrDefault(p => ReferenceEquals(p.Page, Session.ActivePage));
        foreach (var p in Pages)
        {
            p.IsSelected = ReferenceEquals(p, _selectedPage);
        }
        OnPropertyChanged(nameof(SelectedPage));
        OnPropertyChanged(nameof(ActivePageText));
        OnPropertyChanged(nameof(WireCountText));
        RefreshPageContext();
    }

    private string PendingConnectorName => PendingConnector?.Name ?? string.Empty;

    private string ToolHint(EditorTool tool) => tool switch
    {
        EditorTool.Line => "Çizgi: başlangıç ve bitiş noktasına tıklayın (Esc: iptal)",
        EditorTool.Rectangle => "Dikdörtgen: iki köşeye tıklayın (Esc: iptal)",
        EditorTool.Text => "Metin: yerleştirmek için tıklayın, içeriği sağ panelden düzenleyin",
        EditorTool.Symbol => "Sembol: tıklayarak yerleştirin · R: döndür · sağ tık / Esc: bitir",
        EditorTool.Angle => "Dirsek: 90° dönüş noktası · yön otomatik önerilir, R ile değiştirin",
        EditorTool.Tee => "T bağlantı: 3 yollu düğüm · yön otomatik önerilir, R ile değiştirin",
        EditorTool.Image => "Resim: sol üst köşesini yerleştirmek için tıklayın (Esc: iptal)",
        EditorTool.DevicePin => $"Pin {PendingPin?.Name}: tıklayın · sonraki ad kendiliğinden artar (X0 → X1, I0.7 → I1.0) · R: yön · Esc: bitir",
        EditorTool.DeviceBox => "Cihaz kutusu: iki köşeye tıklayın · sonra pinleri ekleyin, hepsini seçip 'Seçimden cihaz oluştur'",
        EditorTool.Potential => $"Potansiyel {PendingConnectorName}: hattın başına tıklayın · R: yön · ad/tür sağ panelden",
        EditorTool.Cable => "Kablo: tellerin üzerinden çapraz, başlangıç ve bitişe tıklayın — kestiği teller damar olur (Esc: iptal)",
        EditorTool.PageLink => $"Sayfa bağlantısı '{PendingConnectorName}': aynı adlı bağlantılar birleşir · R: yön",
        EditorTool.PanelRail => "DIN ray: başlangıç ve bitiş noktasına tıklayın (yatay/düşey) · Esc: iptal",
        EditorTool.PanelDuct => $"Kablo kanalı {Session.PanelDuct.Label}: başlangıç ve bitiş noktasına tıklayın · Esc: iptal",
        EditorTool.PanelDimension => "Ölçü: iki noktaya tıklayın (gerçek mm yazılır) · Esc: iptal",
        EditorTool.PanelDevice => "Cihaz yerleştir: tıklayın, sıradaki cihaz rayın üzerine otururken yanyana dizilir · Esc: bitir",
        EditorTool.Cross => "Çapraz düğüm: kesişen yatay ve dikey hattı BİRLEŞTİRİR · yalnızca gerçekten bağlıysa kullanın",
        _ => "Seç: tıkla / sürükle · Ctrl+tık çoklu seçim · R döndür · Del sil",
    };
}
