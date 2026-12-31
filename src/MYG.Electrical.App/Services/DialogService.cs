using System.Windows;
using Microsoft.Win32;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.App.Services;

public sealed class DialogService : IDialogService
{
    private const string AppTitle = "MYG Electrical";
    private static readonly string ProjectFilter = $"MYG Electrical Projesi (*{ProjectDocument.FileExtension})|*{ProjectDocument.FileExtension}";

    private readonly AppSettingsService _settings;
    private Views.GuideWindow? _guide;

    private readonly Serilog.ILogger _log;

    public DialogService(AppSettingsService settings, Serilog.ILogger log)
    {
        _settings = settings;
        _log = log;
    }

    public void ShowGuide(string? topic)
    {
        if (_guide is null)
        {
            _guide = new Views.GuideWindow(_settings, url => new ShellService(_log, this).OpenUrl(url)) { Owner = Owner };
            _guide.Closed += (_, _) => _guide = null;
            _guide.Show();
        }
        else if (_guide.WindowState == WindowState.Minimized)
        {
            _guide.WindowState = WindowState.Normal;
        }
        _guide.Open(topic);
        _guide.Activate();
    }

    public string? OpenProjectFile()
    {
        var dlg = new OpenFileDialog { Filter = ProjectFilter, Title = "Proje Aç" };
        return dlg.ShowDialog(Owner) == true ? dlg.FileName : null;
    }

    public string? SaveProjectFile(string suggestedName)
    {
        var dlg = new SaveFileDialog { Filter = ProjectFilter, FileName = Sanitize(suggestedName), Title = "Projeyi Kaydet", AddExtension = true };
        return dlg.ShowDialog(Owner) == true ? dlg.FileName : null;
    }

    public string? SavePdfFile(string suggestedName)
    {
        var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = Sanitize(suggestedName), Title = "PDF Olarak Kaydet", AddExtension = true };
        return dlg.ShowDialog(Owner) == true ? dlg.FileName : null;
    }

    public string? OpenImageFile()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Resim (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",
            Title = "Resim Seç",
        };
        return dlg.ShowDialog(Owner) == true ? dlg.FileName : null;
    }

    public string? SaveFile(string suggestedName, string filter, string title)
    {
        var dlg = new SaveFileDialog { Filter = filter, FileName = Sanitize(suggestedName), Title = title, AddExtension = true };
        return dlg.ShowDialog(Owner) == true ? dlg.FileName : null;
    }

    public bool ShowPinName(ViewModels.PinNameViewModel vm) =>
        new Views.PinNameWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public bool ShowCreateDevice(ViewModels.CreateDeviceViewModel vm) =>
        new Views.CreateDeviceWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public bool ShowEditDevice(ViewModels.EditDeviceViewModel vm) =>
        new Views.EditDeviceWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public bool ShowAiProject(ViewModels.AiProjectViewModel vm) =>
        new Views.AiProjectWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public bool ShowRevision(ViewModels.RevisionViewModel vm) =>
        new Views.RevisionWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public bool ShowChannelTable(ViewModels.ChannelTableViewModel vm) =>
        new Views.ChannelTableWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public string? PickFolder(string title, string? initialFolder)
    {
        var dlg = new OpenFolderDialog { Title = title, Multiselect = false };
        if (initialFolder is not null && System.IO.Directory.Exists(initialFolder))
        {
            dlg.InitialDirectory = initialFolder;
        }
        return dlg.ShowDialog(Owner) == true ? dlg.FolderName : null;
    }

    public bool ShowWireLabelDesigner(ViewModels.WireLabelDesignerViewModel vm) =>
        new Views.WireLabelDesignerWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public bool ShowColorSettings(ViewModels.ColorSettingsViewModel vm) =>
        new Views.ColorSettingsWindow(vm) { Owner = Owner }.ShowDialog() == true;

    public void ShowCoverTemplates(ViewModels.CoverTemplatesViewModel vm) =>
        new Views.CoverTemplatesWindow(vm) { Owner = Owner }.ShowDialog();

    public void ShowAbout(ViewModels.AboutViewModel vm) => new Views.AboutWindow(vm) { Owner = Owner }.ShowDialog();

    public bool ShowDeviceProperties(ViewModels.DevicePropertiesViewModel vm, Core.Symbols.ISymbolCatalog catalog, Action<string> open) =>
        new Views.DevicePropertiesWindow(vm, catalog, open) { Owner = Owner }.ShowDialog() == true;

    public void ShowShortcuts() => new Views.ShortcutsWindow { Owner = Owner }.ShowDialog();

    public bool ShowImageDialog(ViewModels.ImageDialogViewModel vm) =>
        new Views.ImageDialog(vm) { Owner = Owner }.ShowDialog() == true;

    public bool? ConfirmSaveChanges(string projectName)
    {
        var result = MessageBox.Show(Owner!, $"'{projectName}' projesinde kaydedilmemiş değişiklikler var.\nKaydetmek ister misiniz?",
            AppTitle, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        return result switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null,
        };
    }

    public bool? AskYesNoCancel(string message, string title) =>
        MessageBox.Show(Owner!, message, title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes) switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null,
        };

    public bool Confirm(string message) =>
        MessageBox.Show(Owner!, message, AppTitle, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    public bool ShowPanelPage(ref double width, ref double height, ref double depth)
    {
        var w = new Views.PanelPageWindow(width, height, depth) { Owner = Owner };
        if (w.ShowDialog() != true)
        {
            return false;
        }
        (width, height, depth) = (w.PanelWidth, w.PanelHeight, w.PanelDepth);
        return true;
    }

    public void ShowText(string title, string text) =>
        MessageBox.Show(Owner!, text, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string message) => MessageBox.Show(Owner!, message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Error);

    public void ShowInfo(string message) => MessageBox.Show(Owner!, message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Information);

    private static Window? Owner => Application.Current?.MainWindow;

    private static string Sanitize(string name)
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var clean = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        return string.IsNullOrEmpty(clean) ? "Proje" : clean;
    }
}
