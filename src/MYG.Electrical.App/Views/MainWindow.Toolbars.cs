using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MYG.Electrical.App.Services;

namespace MYG.Electrical.App.Views;

/// <summary>
/// Gruplu araç çubukları: her grup tutamağından sürüklenip aynı satırda sıralanır ya da başka satıra taşınır.
/// Sağ tık: grupları göster / gizle, kilitle, varsayılan düzen. Düzen ayarlara kaydedilir.
/// </summary>
public partial class MainWindow
{
    private List<ToolbarLayout> _defaultToolbars = [];

    private IEnumerable<ToolBar> ToolBarGroups => Toolbars.ToolBars;

    /// <summary>Açılışta: XAML'deki düzeni varsayılan olarak al, kayıtlı düzeni uygula.</summary>
    private void InitializeToolbars()
    {
        _defaultToolbars = CaptureToolbars();
        ApplyToolbars(_vm.Settings.Settings.Toolbars);
        Toolbars.IsLocked = _vm.Settings.Settings.ToolbarsLocked;
    }

    private List<ToolbarLayout> CaptureToolbars() => ToolBarGroups
        .Select(t => new ToolbarLayout { Id = (string)t.Tag, Band = t.Band, BandIndex = t.BandIndex, Visible = t.Visibility == Visibility.Visible })
        .ToList();

    private void ApplyToolbars(IReadOnlyList<ToolbarLayout> layouts)
    {
        foreach (var bar in ToolBarGroups)
        {
            // Kayıtta olmayan (yeni eklenmiş) grup varsayılan yerinde kalır
            var layout = layouts.FirstOrDefault(l => l.Id == (string)bar.Tag) ?? _defaultToolbars.First(l => l.Id == (string)bar.Tag);
            bar.Band = Math.Clamp(layout.Band, 0, 10);
            bar.BandIndex = Math.Max(0, layout.BandIndex);
            bar.Visibility = layout.Visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void SaveToolbars()
    {
        _vm.Settings.Settings.Toolbars = CaptureToolbars();
        _vm.Settings.Settings.ToolbarsLocked = Toolbars.IsLocked;
        _vm.Settings.Save();
    }

    /// <summary>Açılır listeli araç düğmesi: kendi menüsünü altında açar.</summary>
    private void OnToolbarDropDown(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { ContextMenu: { } menu } button)
        {
            menu.PlacementTarget = button;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }

    /// <summary>Araç çubuğu alanında sağ tık: grup listesi, kilit, varsayılan düzen.</summary>
    private void OnToolbarsContextMenu(object sender, ContextMenuEventArgs e)
    {
        var menu = Toolbars.ContextMenu!;
        menu.Items.Clear();
        foreach (var bar in ToolBarGroups)
        {
            var item = new MenuItem { Header = bar.Header, IsCheckable = true, IsChecked = bar.Visibility == Visibility.Visible };
            var target = bar;
            item.Click += (_, _) =>
            {
                target.Visibility = item.IsChecked ? Visibility.Visible : Visibility.Collapsed;
                SaveToolbars();
            };
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var locked = new MenuItem { Header = "Araç çubuklarını kilitle", IsCheckable = true, IsChecked = Toolbars.IsLocked };
        locked.Click += (_, _) =>
        {
            Toolbars.IsLocked = locked.IsChecked;
            SaveToolbars();
        };
        menu.Items.Add(locked);
        var reset = new MenuItem { Header = "Varsayılan düzene dön" };
        reset.Click += (_, _) =>
        {
            ApplyToolbars(_defaultToolbars);
            Toolbars.IsLocked = false;
            SaveToolbars();
        };
        menu.Items.Add(reset);
    }
}
