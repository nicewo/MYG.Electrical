using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Resources;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MYG.Electrical.App.Services;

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

    public GuideWindow(AppSettingsService settings, Action<string> openWeb)
    {
        _settings = settings;
        _openWeb = openWeb;
        InitializeComponent();
        RestorePlacement();
        BuildTree();
    }

    /// <summary>Konuyu açar: "05-cizim" veya "05-cizim#başlık". Boşsa ilk konu (zaten bir konu açıksa o kalır).</summary>
    public void Open(string? topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
        {
            if (_current is null && _nodes.Keys.Order(StringComparer.Ordinal).FirstOrDefault() is { } first)
            {
                Navigate(first, null);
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
