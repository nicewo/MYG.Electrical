using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MYG.Electrical.App.ViewModels;

namespace MYG.Electrical.App.Views;

public partial class ChannelTableWindow : Window
{
    private readonly ChannelTableViewModel _vm;

    public ChannelTableWindow(ChannelTableViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        Loaded += (_, _) =>
        {
            // İlk boş kanala git: yazmaya oradan başlansın
            var first = vm.VisibleRows.FirstOrDefault(r => r.Text.Length == 0) ?? vm.VisibleRows.FirstOrDefault();
            if (first is not null)
            {
                Grid.SelectedItem = first;
                Grid.ScrollIntoView(first);
                Grid.CurrentCell = new DataGridCellInfo(first, Grid.Columns[3]);
            }
            Grid.Focus();
        };
    }

    private void OnGridKeyDown(object sender, KeyEventArgs e)
    {
        var editing = Keyboard.FocusedElement is TextBox;
        if (!editing && e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control)
        {
            Paste();
            e.Handled = true;
        }
        else if (!editing && e.Key == Key.Delete)
        {
            // Seçili satırın yazısını sil (Excel'deki gibi)
            if (Grid.SelectedItem is ChannelRowViewModel row)
            {
                row.Text = string.Empty;
            }
            e.Handled = true;
        }
        else if (!editing && e.Key is >= Key.A and <= Key.Z or >= Key.D0 and <= Key.D9 && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {
            // Yazmaya başlayınca işlev hücresine geç (adres sütunu salt okunur)
            Grid.CurrentCell = new DataGridCellInfo(Grid.SelectedItem, Grid.Columns[3]);
        }
    }

    private void OnPaste(object sender, RoutedEventArgs e) => Paste();

    private void Paste()
    {
        if (!Clipboard.ContainsText())
        {
            return;
        }
        Grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        _vm.Paste(Clipboard.GetText(), Grid.SelectedItem as ChannelRowViewModel);
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        Clipboard.SetText(_vm.CopyText());
    }

    private void OnExportTia(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        _vm.ExportTia();
    }

    private void OnExportTest(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        _vm.ExportTestList();
    }

    private void OnExportCsv(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        _vm.ExportCsv();
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        DialogResult = true;
    }
}
