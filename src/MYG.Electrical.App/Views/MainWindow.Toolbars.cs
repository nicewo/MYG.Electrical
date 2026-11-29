using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MYG.Electrical.App.Services;

namespace MYG.Electrical.App.Views;

/// <summary>
/// Gruplu araç çubukları: her grup tutamağından sürüklenip aynı satırda sıralanır ya da başka satıra taşınır.
/// Tutamaktan alanın dışına çekilen grup ayrı küçük pencere olur (köşesindeki çarpıyla kapanır). Kapanan grup
/// Görünüm → Araç çubukları'ndan yeniden açılınca varsayılan yerine döner. Düzen ayarlara kaydedilir.
/// </summary>
public partial class MainWindow
{
    /// <summary>Varsayılan düzen değişince eski kayıtlı düzen bir kez bırakılır (iki satır, hepsi açık).</summary>
    private const int ToolbarLayoutVersion = 2;

    /// <summary>Tutamak alanın bu kadar (piksel) dışına çekilince grup ayrılır.</summary>
    private const double DetachDistance = 28;

    private List<ToolbarLayout> _defaultToolbars = [];
    private List<ToolBar> _allToolbars = [];
    private readonly Dictionary<ToolBar, Window> _floating = [];

    private IEnumerable<ToolBar> ToolBarGroups => _allToolbars;

    /// <summary>Açılışta: XAML'deki düzeni varsayılan olarak al, kayıtlı düzeni uygula.</summary>
    private void InitializeToolbars()
    {
        _allToolbars = Toolbars.ToolBars.ToList();
        _defaultToolbars = CaptureToolbars();
        var settings = _vm.Settings.Settings;
        if (settings.ToolbarLayoutVersion < ToolbarLayoutVersion)
        {
            settings.Toolbars = [];
            settings.ToolbarLayoutVersion = ToolbarLayoutVersion;
        }
        ApplyToolbars(settings.Toolbars);
        Toolbars.IsLocked = settings.ToolbarsLocked;
        foreach (var bar in _allToolbars)
        {
            bar.AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnToolbarThumbDrag), handledEventsToo: true);
        }
    }

    private List<ToolbarLayout> CaptureToolbars() => ToolBarGroups
        .Select(t => new ToolbarLayout
        {
            Id = (string)t.Tag,
            Band = t.Band,
            BandIndex = t.BandIndex,
            // Ayrı penceredeki grup açık sayılır; bir sonraki açılışta varsayılan yerinde görünür
            Visible = t.Visibility == Visibility.Visible,
        })
        .ToList();

    private void ApplyToolbars(IReadOnlyList<ToolbarLayout> layouts)
    {
        foreach (var bar in ToolBarGroups)
        {
            // Kayıtta olmayan (yeni eklenmiş) grup varsayılan yerinde kalır
            var layout = layouts.FirstOrDefault(l => l.Id == (string)bar.Tag) ?? DefaultOf(bar);
            DockToolbar(bar, layout.Band, layout.BandIndex);
            bar.Visibility = layout.Visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private ToolbarLayout DefaultOf(ToolBar bar) => _defaultToolbars.First(l => l.Id == (string)bar.Tag);

    /// <summary>Kapanışta ayrı penceredeki gruplar açık olarak yerlerine döner (sonraki açılışta görünürler).</summary>
    private void DockFloatingToolbars()
    {
        foreach (var bar in _floating.Keys.ToList())
        {
            var d = DefaultOf(bar);
            DockToolbar(bar, d.Band, d.BandIndex);
            bar.Visibility = Visibility.Visible;
        }
    }

    private void SaveToolbars()
    {
        _vm.Settings.Settings.Toolbars = CaptureToolbars();
        _vm.Settings.Settings.ToolbarsLocked = Toolbars.IsLocked;
        _vm.Settings.Save();
    }

    /// <summary>Grubu (pencereden alıp) araç çubuğu alanına verilen yere koyar.</summary>
    private void DockToolbar(ToolBar bar, int band, int bandIndex)
    {
        if (_floating.Remove(bar, out var window))
        {
            window.Content = null;
            window.Closing -= OnFloatingClosing;
            window.Close();
        }
        if (!Toolbars.ToolBars.Contains(bar))
        {
            Toolbars.ToolBars.Add(bar);
        }
        bar.Band = Math.Clamp(band, 0, 10);
        bar.BandIndex = Math.Max(0, bandIndex);
    }

    /// <summary>Tutamak sürüklenirken alanın dışına çıkıldıysa grubu ayrı pencereye al.</summary>
    private void OnToolbarThumbDrag(object sender, DragDeltaEventArgs e)
    {
        if (sender is not ToolBar bar || Toolbars.IsLocked || _floating.ContainsKey(bar) || e.OriginalSource is not Thumb thumb)
        {
            return;
        }
        var p = Mouse.GetPosition(Toolbars);
        if (p.Y > -DetachDistance && p.Y < Toolbars.ActualHeight + DetachDistance)
        {
            return;
        }
        thumb.CancelDrag();
        Float(bar, PointToScreen(Mouse.GetPosition(this)));
    }

    /// <summary>Grubu küçük araç penceresine taşır (çarpıyla kapanır).</summary>
    private void Float(ToolBar bar, Point screen)
    {
        Toolbars.ToolBars.Remove(bar);
        var dpi = VisualTreeHelper.GetDpi(this);
        var window = new Window
        {
            Title = (string)bar.Header,
            Owner = this,
            WindowStyle = WindowStyle.ToolWindow,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.WidthAndHeight,
            ShowInTaskbar = false,
            ShowActivated = false,
            DataContext = DataContext,
            Background = (Brush)FindResource("AnthraciteBrush"),
            Left = screen.X / dpi.DpiScaleX - 20,
            Top = screen.Y / dpi.DpiScaleY - 12,
            Content = bar,
        };
        window.Closing += OnFloatingClosing;
        _floating[bar] = window;
        bar.Visibility = Visibility.Visible;
        window.Show();
    }

    /// <summary>Çarpıyla kapanan grup gizlenir ve araç çubuğu alanına (görünmez) döner.</summary>
    private void OnFloatingClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (sender is not Window window || window.Content is not ToolBar bar)
        {
            return;
        }
        _floating.Remove(bar);
        window.Content = null;
        var d = DefaultOf(bar);
        DockToolbar(bar, d.Band, d.BandIndex);
        bar.Visibility = Visibility.Collapsed;
        SaveToolbars();
    }

    /// <summary>Grubu göster/gizle. Yeniden açılan grup varsayılan yerine döner; ayrı penceredeyse kapanır.</summary>
    private void SetToolbarVisible(ToolBar bar, bool visible)
    {
        if (visible)
        {
            var d = DefaultOf(bar);
            DockToolbar(bar, d.Band, d.BandIndex);
            bar.Visibility = Visibility.Visible;
        }
        else if (_floating.TryGetValue(bar, out var window))
        {
            window.Close(); // OnFloatingClosing gizler
            return;
        }
        else
        {
            bar.Visibility = Visibility.Collapsed;
        }
        SaveToolbars();
    }

    private bool IsToolbarShown(ToolBar bar) => _floating.ContainsKey(bar) || bar.Visibility == Visibility.Visible;

    /// <summary>Görünüm → Araç çubukları: grupları aç/kapat, varsayılan düzen.</summary>
    private void OnToolbarsMenuOpened(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menu && ReferenceEquals(e.OriginalSource, menu))
        {
            FillToolbarMenu(menu.Items);
        }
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
    private void OnToolbarsContextMenu(object sender, ContextMenuEventArgs e) => FillToolbarMenu(Toolbars.ContextMenu!.Items);

    private void FillToolbarMenu(ItemCollection items)
    {
        items.Clear();
        foreach (var bar in ToolBarGroups)
        {
            var item = new MenuItem { Header = bar.Header, IsCheckable = true, IsChecked = IsToolbarShown(bar) };
            var target = bar;
            item.Click += (_, _) => SetToolbarVisible(target, item.IsChecked);
            items.Add(item);
        }
        items.Add(new Separator());
        var locked = new MenuItem { Header = "Araç çubuklarını kilitle", IsCheckable = true, IsChecked = Toolbars.IsLocked };
        locked.Click += (_, _) =>
        {
            Toolbars.IsLocked = locked.IsChecked;
            SaveToolbars();
        };
        items.Add(locked);
        var reset = new MenuItem { Header = "Varsayılan düzene dön (iki satır, hepsi açık)" };
        reset.Click += (_, _) =>
        {
            ApplyToolbars(_defaultToolbars);
            Toolbars.IsLocked = false;
            SaveToolbars();
        };
        items.Add(reset);
    }
}
