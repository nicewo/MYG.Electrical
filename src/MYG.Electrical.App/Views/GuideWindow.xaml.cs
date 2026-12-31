using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Resources;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MYG.Electrical.App.Services;
using MYG.Electrical.Core.Help;

namespace MYG.Electrical.App.Views;

/// <summary>Uygulamaya gömülü kullanım kılavuzu (docs/kilavuz). Modsuz pencere.</summary>
public partial class GuideWindow : Window
{
    private const string Folder = "kilavuz/";
    private static readonly Uri Root = new("pack://application:,,,/MYG.Electrical;component/");

    private sealed record Location(string Topic, string? Anchor, double Offset = 0);

    private readonly AppSettingsService _settings;
    private readonly Action<string> _openWeb;
    private readonly Dictionary<string, TreeViewItem> _nodes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Stack<Location> _back = new();
    private readonly Stack<Location> _forward = new();
    private Location? _current;
    private GuidePage? _page;
    private bool _selecting;
    private readonly GuideIndex _index;

    public GuideWindow(AppSettingsService settings, Action<string> openWeb)
    {
        _settings = settings;
        _openWeb = openWeb;
        InitializeComponent();
        RestorePlacement();
        BuildTree();
        _index = new GuideIndex(_nodes.Keys.Order(StringComparer.Ordinal).Select(t => (t, Read(t) ?? string.Empty)));
        PreviewKeyDown += OnWindowKeyDown;
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+F görüntüleyicinin kendi arama komutundan önce yakalanır
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && SearchBox.Text.Length > 0)
        {
            SearchBox.Clear();
            e.Handled = true;
        }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        var searching = !string.IsNullOrWhiteSpace(SearchBox.Text);
        Results.ItemsSource = _index.Search(SearchBox.Text);
        Results.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;
        Tree.Visibility = searching ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnResultClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(Results, source) is ListBoxItem { DataContext: GuideHit hit })
        {
            OpenHit(hit);
        }
    }

    private void OnResultKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Results.SelectedItem is GuideHit hit)
        {
            OpenHit(hit);
            e.Handled = true;
        }
    }

    private void OpenHit(GuideHit hit)
    {
        _page = null; // önceki vurgular kalmasın
        Navigate(hit.Topic, hit.Anchor);
        Highlight(hit.Anchor, GuideIndex.Words(SearchBox.Text));
    }

    /// <summary>Başlığın bölümünde (sonraki başlığa kadar) aranan kelimeleri işaretler.</summary>
    private void Highlight(string anchor, IReadOnlyList<string> words)
    {
        if (_page is null)
        {
            return;
        }
        var headings = _page.Headings.ToList();
        var index = headings.FindIndex(h => h.Anchor == anchor);
        var position = index < 0 ? _page.Document.ContentStart : headings[index].Target.ContentStart;
        var end = index + 1 < headings.Count ? headings[index + 1].Target.ContentStart : _page.Document.ContentEnd;
        var found = new List<TextRange>();
        while (position is not null && position.CompareTo(end) < 0)
        {
            if (position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
            {
                var text = GuideIndex.Fold(position.GetTextInRun(LogicalDirection.Forward));
                foreach (var word in words)
                {
                    for (var i = text.IndexOf(word, StringComparison.Ordinal); i >= 0;
                         i = text.IndexOf(word, i + word.Length, StringComparison.Ordinal))
                    {
                        found.Add(new TextRange(position.GetPositionAtOffset(i), position.GetPositionAtOffset(i + word.Length)));
                    }
                }
            }
            position = position.GetNextContextPosition(LogicalDirection.Forward);
        }
        foreach (var range in found)
        {
            range.ApplyPropertyValue(TextElement.BackgroundProperty, FindResource("SelectionBrush"));
        }
    }

    /// <summary>Konuyu açar: "05-cizim" veya "05-cizim#başlık". Boşsa son açılan konu (ilk kullanımda başlangıç).</summary>
    public void Open(string? topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
        {
            if (_current is null)
            {
                var last = _settings.Settings.GuideLastTopic;
                Navigate(last is not null && _nodes.ContainsKey(last) ? last : GuideIndex.Start, null);
            }
            return;
        }
        var parts = topic.Split('#', 2);
        Navigate(Path.GetFileNameWithoutExtension(parts[0]), parts.Length > 1 ? parts[1] : null);
    }

    private static IEnumerable<string> Topics()
    {
        var assembly = typeof(GuideWindow).Assembly;
        var resources = new ResourceManager(assembly.GetName().Name + ".g", assembly);
        using var set = resources.GetResourceSet(System.Globalization.CultureInfo.InvariantCulture, true, false);
        return set is null
            ? []
            : set.Cast<DictionaryEntry>().Select(e => (string)e.Key)
                .Where(k => k.StartsWith(Folder, StringComparison.Ordinal) && k.EndsWith(".md", StringComparison.Ordinal))
                .Select(k => k[Folder.Length..^3])
                .Order(StringComparer.Ordinal)
                .ToList();
    }

    private static string? Read(string topic)
    {
        try
        {
            var info = Application.GetResourceStream(new Uri(Root, Folder + topic + ".md"));
            if (info is null)
            {
                return null;
            }
            using var reader = new StreamReader(info.Stream);
            return reader.ReadToEnd();
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Konu dosyasına göre göreli resim yolu (../images/x.png) → gömülü resim. İnternetten resim alınmaz.</summary>
    private static ImageSource? LoadImage(string path)
    {
        if (!Uri.TryCreate(new Uri(Root, Folder), path, out var uri) || uri.Scheme != Root.Scheme)
        {
            return null;
        }
        try
        {
            return new BitmapImage(uri);
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException)
        {
            return null;
        }
    }

    private void BuildTree()
    {
        foreach (var topic in Topics())
        {
            var page = GuideRenderer.Render(Read(topic) ?? string.Empty, _ => null, _ => { });
            var node = new TreeViewItem { Header = Header(page.Title ?? topic), Tag = new Location(topic, null) };
            foreach (var heading in page.Headings.Where(h => h.Level == 2))
            {
                node.Items.Add(new TreeViewItem { Header = Header(heading.Text), Tag = new Location(topic, heading.Anchor) });
            }
            _nodes[topic] = node;
            Tree.Items.Add(node);
        }
    }

    private static TextBlock Header(string text) => new() { Text = text, ToolTip = text, Margin = new Thickness(0, 1, 0, 1) };

    private void Navigate(string topic, string? anchor)
    {
        if (!_nodes.ContainsKey(topic))
        {
            return;
        }
        if (_current is not null)
        {
            _back.Push(_current with { Offset = Scroller?.VerticalOffset ?? 0 });
            _forward.Clear();
        }
        Show(new Location(topic, anchor), restoreOffset: false);
    }

    private void Show(Location location, bool restoreOffset)
    {
        if (_page is null || _current?.Topic != location.Topic)
        {
            _page = GuideRenderer.Render(Read(location.Topic) ?? string.Empty, LoadImage, FollowLink);
            Viewer.Document = _page.Document;
        }
        _current = location;
        if (_settings.Settings.GuideLastTopic != location.Topic)
        {
            _settings.Settings.GuideLastTopic = location.Topic;
            _settings.Save();
        }
        SelectNode(location);
        CommandManager.InvalidateRequerySuggested();

        var heading = _page.Headings.FirstOrDefault(h => h.Anchor == location.Anchor);
        // Belge yerleştikten sonra kaydırılır
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (restoreOffset)
            {
                Scroller?.ScrollToVerticalOffset(location.Offset);
            }
            else if (heading is not null)
            {
                heading.Target.BringIntoView();
            }
            else
            {
                Scroller?.ScrollToHome();
            }
        });
    }

    private ScrollViewer? Scroller => Viewer.Template?.FindName("PART_ContentHost", Viewer) as ScrollViewer;

    private void SelectNode(Location location)
    {
        if (!_nodes.TryGetValue(location.Topic, out var node))
        {
            return;
        }
        var child = node.Items.OfType<TreeViewItem>().FirstOrDefault(i => ((Location)i.Tag).Anchor == location.Anchor);
        _selecting = true;
        node.IsExpanded = true;
        (child ?? node).IsSelected = true;
        (child ?? node).BringIntoView();
        _selecting = false;
    }

    private void OnTreeSelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (!_selecting && e.NewValue is TreeViewItem { Tag: Location location })
        {
            Navigate(location.Topic, location.Anchor);
        }
    }

    /// <summary>http(s) tarayıcıda, .md ve #başlık pencere içinde açılır; diğerleri yok sayılır.</summary>
    private void FollowLink(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute))
        {
            if (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps)
            {
                _openWeb(url);
            }
            return;
        }
        var parts = url.Split('#', 2);
        var file = Uri.UnescapeDataString(parts[0]);
        var topic = file.Length == 0 ? _current?.Topic
            : file.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? Path.GetFileNameWithoutExtension(file)
            : null;
        if (topic is not null)
        {
            Navigate(topic, parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : null);
        }
    }

    private void OnCanBack(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _back.Count > 0;

    private void OnCanForward(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _forward.Count > 0;

    private void OnBack(object sender, ExecutedRoutedEventArgs e) => Step(_back, _forward);

    private void OnForward(object sender, ExecutedRoutedEventArgs e) => Step(_forward, _back);

    private void Step(Stack<Location> from, Stack<Location> to)
    {
        if (_current is null || !from.TryPop(out var target))
        {
            return;
        }
        to.Push(_current with { Offset = Scroller?.VerticalOffset ?? 0 });
        Show(target, restoreOffset: true);
    }

    /// <summary>Kayıtlı boyut ve konum; ekran dışında kalıyorsa (monitör çıkarılmış) ortada açılır.</summary>
    private void RestorePlacement()
    {
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        if (_settings.Settings.GuideWindowBounds is not [var left, var top, var width, var height])
        {
            return;
        }
        Width = Math.Max(width, MinWidth);
        Height = Math.Max(height, MinHeight);
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (screen.Contains(new Point(left + 50, top + 10)) && screen.Contains(new Point(left + Width - 50, top + 10)))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = left;
            Top = top;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        var bounds = RestoreBounds;
        if (!bounds.IsEmpty)
        {
            _settings.Settings.GuideWindowBounds = [bounds.Left, bounds.Top, bounds.Width, bounds.Height];
            _settings.Save();
        }
    }
}
