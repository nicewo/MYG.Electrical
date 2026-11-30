using System.Windows;
using System.Windows.Input;
using MYG.Electrical.App.ViewModels;

namespace MYG.Electrical.App.Views;

/// <summary>Kablo etiketi tasarımı: parçalar sürükle-bırak ile sıralanır.</summary>
public partial class WireLabelDesignerWindow : Window
{
    private readonly WireLabelDesignerViewModel _vm;
    private Point _dragStart;
    private WireLabelPartViewModel? _dragPart;

    public WireLabelDesignerWindow(WireLabelDesignerViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
    }

    private void OnChipMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(this);
        _dragPart = (sender as FrameworkElement)?.DataContext as WireLabelPartViewModel;
    }

    private void OnChipMouseMove(object sender, MouseEventArgs e)
    {
        // Düğme, açılır liste ya da yazı kutusunda sürükleme başlamaz
        if (_dragPart is null || e.LeftButton != MouseButtonState.Pressed
            || e.OriginalSource is DependencyObject source && IsInteractive(source))
        {
            return;
        }
        var delta = e.GetPosition(this) - _dragStart;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        var part = _dragPart;
        _dragPart = null;
        DragDrop.DoDragDrop((DependencyObject)sender, part, DragDropEffects.Move);
    }

    private static bool IsInteractive(DependencyObject source)
    {
        for (var d = source; d is not null; d = System.Windows.Media.VisualTreeHelper.GetParent(d))
        {
            if (d is System.Windows.Controls.Primitives.ButtonBase or System.Windows.Controls.ComboBox or System.Windows.Controls.TextBox)
            {
                return true;
            }
            if (d is System.Windows.Controls.Border { Name: "ChipBorder" })
            {
                return false;
            }
        }
        return false;
    }

    private void OnChipDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(WireLabelPartViewModel)) is WireLabelPartViewModel part
            && (sender as FrameworkElement)?.DataContext is WireLabelPartViewModel target)
        {
            _vm.MoveTo(part, target);
            e.Handled = true;
        }
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var error = _vm.Validate();
        if (error is not null)
        {
            ErrorText.Text = error;
            return;
        }
        DialogResult = true;
    }
}
