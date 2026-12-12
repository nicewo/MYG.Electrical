using System.Windows;
using Microsoft.Win32;
using MYG.Electrical.App.ViewModels;

namespace MYG.Electrical.App.Views;

public partial class AiProjectWindow : Window
{
    private readonly AiProjectViewModel _vm;

    public AiProjectWindow(AiProjectViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        if (vm.Json.Length > 0)
        {
            Loaded += (_, _) => Tabs.SelectedIndex = 1;
        }
    }

    private void OnCopyPrompt(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_vm.Prompt);
            CopiedText.Text = "Kopyalandı. Yapay zekâya yapıştırın.";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            CopiedText.Text = "Pano meşgul, tekrar deneyin.";
        }
    }

    private void OnNextTab(object sender, RoutedEventArgs e) => Tabs.SelectedIndex = 1;

    private void OnPaste(object sender, RoutedEventArgs e)
    {
        if (Clipboard.ContainsText())
        {
            _vm.Json = Clipboard.GetText();
        }
    }

    private void OnOpenFile(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Makine tarifi (*.json;*.txt)|*.json;*.txt|Tüm dosyalar (*.*)|*.*", Title = "Makine tarifi JSON" };
        if (dlg.ShowDialog(this) == true)
        {
            _vm.LoadFile(dlg.FileName);
        }
    }

    private void OnExample(object sender, RoutedEventArgs e) => _vm.LoadExample();

    private void OnCreate(object sender, RoutedEventArgs e)
    {
        if (_vm.TryRead())
        {
            DialogResult = true;
        }
    }
}
