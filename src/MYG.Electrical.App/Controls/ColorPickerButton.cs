using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MYG.Electrical.App.Controls;

/// <summary>
/// Renk kutusu: tıklayınca palet açılır. Kablo renkleri (IEC 60204-1), hazır palet, ton/doygunluk alanı, onaltılık
/// kod ve son kullanılanlar. Seçim anında <see cref="Color"/>'a yazılır (iki yönlü bağlanır).
/// </summary>
public sealed class ColorPickerButton : ToggleButton
{
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color), typeof(Color), typeof(ColorPickerButton),
        new FrameworkPropertyMetadata(Colors.Black, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, _) => ((ColorPickerButton)d).OnColorChanged()));

    /// <summary>Kablo damar renkleri (IEC 60204-1 / IEC 60757) ve sık kullanılanlar.</summary>
    private static readonly (string Name, Color Color)[] WireColors =
    [
        ("Kahverengi (BN)", Rgb(0x8B, 0x4A, 0x2B)), ("Siyah (BK)", Rgb(0x24, 0x24, 0x24)), ("Gri (GY)", Rgb(0x80, 0x80, 0x80)),
        ("Mavi (BU)", Rgb(0x19, 0x76, 0xD2)), ("Açık mavi", Rgb(0x4F, 0xC3, 0xF7)), ("Yeşil-sarı (GNYE)", Rgb(0x15, 0x94, 0x47)),
        ("Kırmızı (RD)", Rgb(0xE5, 0x39, 0x35)), ("Turuncu (OG)", Rgb(0xF5, 0x7C, 0x00)), ("Sarı (YE)", Rgb(0xF9, 0xC8, 0x00)),
        ("Beyaz (WH)", Rgb(0xFF, 0xFF, 0xFF)), ("Mor (VT)", Rgb(0x87, 0x55, 0xC5)), ("Pembe (PK)", Rgb(0xE9, 0x1E, 0x8C)),
        ("Turkuaz (TQ)", Rgb(0x00, 0xA6, 0xA6)), ("EPLAN mavisi", Rgb(0x00, 0x00, 0xE0)), ("EPLAN kırmızısı", Rgb(0xE0, 0x00, 0x00)),
        ("Koyu yeşil", Rgb(0x5A, 0x9E, 0x3A)),
    ];

    /// <summary>Bu oturumda seçilen son renkler (bütün renk kutuları ortak).</summary>
    private static readonly List<Color> Recent = [];

    private readonly Popup _popup;
    private readonly Border _swatch;
    private readonly TextBox _hex;
    private readonly Rectangle _svArea;
    private readonly Ellipse _svThumb;
    private readonly Rectangle _hueBar;
    private readonly Rectangle _hueThumb;
    private readonly WrapPanel _recentPanel;
    private double _hue;
    private double _sat;
    private double _val;
    private bool _updating;

    private const double SvWidth = 200;
    private const double SvHeight = 130;
    private const double HueWidth = 18;

    public ColorPickerButton()
    {
        Width = 40;
        Height = 22;
        Padding = new Thickness(0);
        Cursor = Cursors.Hand;
        ToolTip = "Rengi seçmek için tıklayın";
        _swatch = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2), BorderBrush = Brushes.Gray };
        Content = _swatch;
        Template = SwatchTemplate();

        _hex = new TextBox { Width = 90, FontFamily = new FontFamily("Consolas"), Margin = new Thickness(6, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center };
        _hex.TextChanged += (_, _) => OnHexTyped();

        _svArea = new Rectangle { Width = SvWidth, Height = SvHeight, Cursor = Cursors.Cross };
        _svThumb = new Ellipse { Width = 10, Height = 10, Stroke = Brushes.White, StrokeThickness = 2, IsHitTestVisible = false };
        var svCanvas = new Canvas { Width = SvWidth, Height = SvHeight, ClipToBounds = true };
        svCanvas.Children.Add(_svArea);
        svCanvas.Children.Add(new Rectangle // beyaz → saydam (doygunluk)
        {
            Width = SvWidth, Height = SvHeight, IsHitTestVisible = false,
            Fill = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0),
        });
        svCanvas.Children.Add(new Rectangle // saydam → siyah (parlaklık)
        {
            Width = SvWidth, Height = SvHeight, IsHitTestVisible = false,
            Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90),
        });
        svCanvas.Children.Add(_svThumb);
        svCanvas.MouseLeftButtonDown += (_, e) => { svCanvas.CaptureMouse(); PickSv(e.GetPosition(svCanvas)); };
        svCanvas.MouseMove += (_, e) => { if (svCanvas.IsMouseCaptured) PickSv(e.GetPosition(svCanvas)); };
        svCanvas.MouseLeftButtonUp += (_, _) => { svCanvas.ReleaseMouseCapture(); RememberRecent(); };

        var hueStops = new GradientStopCollection();
        for (var i = 0; i <= 6; i++)
        {
            hueStops.Add(new GradientStop(FromHsv(i * 60 % 360, 1, 1), i / 6.0));
        }
        _hueBar = new Rectangle { Width = HueWidth, Height = SvHeight, Fill = new LinearGradientBrush(hueStops, 90), Cursor = Cursors.SizeNS };
        _hueThumb = new Rectangle { Width = HueWidth + 4, Height = 4, Stroke = Brushes.White, StrokeThickness = 1.5, Fill = Brushes.Transparent, IsHitTestVisible = false };
        var hueCanvas = new Canvas { Width = HueWidth + 4, Height = SvHeight, Margin = new Thickness(8, 0, 0, 0) };
        Canvas.SetLeft(_hueBar, 2);
        hueCanvas.Children.Add(_hueBar);
        hueCanvas.Children.Add(_hueThumb);
        hueCanvas.MouseLeftButtonDown += (_, e) => { hueCanvas.CaptureMouse(); PickHue(e.GetPosition(hueCanvas).Y); };
        hueCanvas.MouseMove += (_, e) => { if (hueCanvas.IsMouseCaptured) PickHue(e.GetPosition(hueCanvas).Y); };
        hueCanvas.MouseLeftButtonUp += (_, _) => { hueCanvas.ReleaseMouseCapture(); RememberRecent(); };

        var wire = new WrapPanel { Width = 8 * 26 };
        foreach (var (name, color) in WireColors)
        {
            wire.Children.Add(Chip(color, name));
        }
        var palette = new UniformGrid { Columns = 10, Margin = new Thickness(0, 4, 0, 0) };
        foreach (var color in PaletteColors())
        {
            palette.Children.Add(Chip(color, ToHex(color), size: 20));
        }
        _recentPanel = new WrapPanel();

        var hexRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        hexRow.Children.Add(new TextBlock { Text = "Kod", VerticalAlignment = VerticalAlignment.Center });
        hexRow.Children.Add(_hex);
        var ok = new Button { Content = "Tamam", Margin = new Thickness(10, 0, 0, 0), Padding = new Thickness(12, 2, 12, 2) };
        ok.Click += (_, _) => { RememberRecent(); IsChecked = false; };
        hexRow.Children.Add(ok);

        var picker = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        picker.Children.Add(svCanvas);
        picker.Children.Add(hueCanvas);

        var body = new StackPanel { Margin = new Thickness(10) };
        body.Children.Add(Caption("Kablo renkleri"));
        body.Children.Add(wire);
        body.Children.Add(Caption("Palet"));
        body.Children.Add(palette);
        body.Children.Add(Caption("Özel renk"));
        body.Children.Add(picker);
        body.Children.Add(hexRow);
        body.Children.Add(Caption("Son kullanılanlar"));
        body.Children.Add(_recentPanel);

        _popup = new Popup
        {
            PlacementTarget = this,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
            Child = new Border
            {
                Child = body,
                Background = TryBrush("PanelBrush", Color.FromRgb(0x2B, 0x2F, 0x36)),
                BorderBrush = TryBrush("BorderBrush", Colors.Gray),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
            },
        };
        TextElement.SetForeground(_popup.Child, TryBrush("TextBrush", Colors.WhiteSmoke));
        _popup.SetBinding(Popup.IsOpenProperty, new System.Windows.Data.Binding(nameof(IsChecked)) { Source = this, Mode = System.Windows.Data.BindingMode.TwoWay });
        _popup.Opened += (_, _) => { LoadFromColor(); RefreshRecent(); };
        OnColorChanged();
    }

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public static string ToHex(Color c) => string.Create(CultureInfo.InvariantCulture, $"#{c.R:X2}{c.G:X2}{c.B:X2}");

    private void OnColorChanged()
    {
        _swatch.Background = new SolidColorBrush(Color);
        if (!_updating && _popup?.IsOpen == true)
        {
            LoadFromColor();
        }
    }

    /// <summary>Açılınca mevcut renk alanlara yansır.</summary>
    private void LoadFromColor()
    {
        _updating = true;
        (_hue, _sat, _val) = ToHsv(Color);
        _hex.Text = ToHex(Color);
        _updating = false;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        _svArea.Fill = new SolidColorBrush(FromHsv(_hue, 1, 1));
        Canvas.SetLeft(_svThumb, _sat * SvWidth - 5);
        Canvas.SetTop(_svThumb, (1 - _val) * SvHeight - 5);
        _svThumb.Stroke = _val > 0.6 && _sat < 0.4 ? Brushes.Black : Brushes.White;
        Canvas.SetTop(_hueThumb, _hue / 360 * SvHeight - 2);
    }

    private void Apply(Color c, bool fromHex = false)
    {
        _updating = true;
        Color = c;
        if (!fromHex)
        {
            _hex.Text = ToHex(c);
        }
        _updating = false;
    }

    private void PickSv(Point p)
    {
        _sat = Math.Clamp(p.X / SvWidth, 0, 1);
        _val = Math.Clamp(1 - p.Y / SvHeight, 0, 1);
        UpdateVisuals();
        Apply(FromHsv(_hue, _sat, _val));
    }

    private void PickHue(double y)
    {
        _hue = Math.Clamp(y / SvHeight, 0, 0.9999) * 360;
        UpdateVisuals();
        Apply(FromHsv(_hue, _sat, _val));
    }

    private void OnHexTyped()
    {
        if (_updating)
        {
            return;
        }
        var t = _hex.Text.Trim().TrimStart('#');
        if (t.Length == 6 && uint.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
        {
            var c = Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
            (_hue, _sat, _val) = ToHsv(c);
            UpdateVisuals();
            Apply(c, fromHex: true);
        }
    }

    private Border Chip(Color color, string tip, double size = 22)
    {
        var chip = new Border
        {
            Width = size, Height = size, Margin = new Thickness(2), CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(color), BorderBrush = Brushes.DimGray, BorderThickness = new Thickness(1),
            ToolTip = $"{tip}  {ToHex(color)}", Cursor = Cursors.Hand,
        };
        chip.MouseLeftButtonUp += (_, _) =>
        {
            (_hue, _sat, _val) = ToHsv(color);
            UpdateVisuals();
            Apply(color);
            RememberRecent();
            IsChecked = false;
        };
        return chip;
    }

    private void RememberRecent()
    {
        Recent.Remove(Color);
        Recent.Insert(0, Color);
        if (Recent.Count > 10)
        {
            Recent.RemoveAt(Recent.Count - 1);
        }
    }

    private void RefreshRecent()
    {
        _recentPanel.Children.Clear();
        foreach (var c in Recent)
        {
            _recentPanel.Children.Add(Chip(c, "Son kullanılan", 20));
        }
        if (Recent.Count == 0)
        {
            _recentPanel.Children.Add(new TextBlock { Text = "—", Opacity = 0.6 });
        }
    }

    private static TextBlock Caption(string text) => new() { Text = text, Margin = new Thickness(0, 8, 0, 2), Opacity = 0.75, FontSize = 11 };

    /// <summary>10 ton × 5 açıklık ve bir gri sırası.</summary>
    private static IEnumerable<Color> PaletteColors()
    {
        for (var i = 0; i < 10; i++)
        {
            var g = (byte)(255 - i * 255 / 9);
            yield return Color.FromRgb(g, g, g);
        }
        double[] hues = [0, 20, 40, 60, 120, 160, 200, 220, 270, 320];
        (double S, double V)[] tones = [(0.25, 1), (0.5, 1), (1, 1), (1, 0.75), (1, 0.5)];
        foreach (var (sat, val) in tones)
        {
            foreach (var h in hues)
            {
                yield return FromHsv(h, sat, val);
            }
        }
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    public static Color FromHsv(double h, double s, double v)
    {
        var c = v * s;
        var x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        var m = v - c;
        var (r, g, b) = (h % 360) switch
        {
            < 60 => (c, x, 0.0),
            < 120 => (x, c, 0.0),
            < 180 => (0.0, c, x),
            < 240 => (0.0, x, c),
            < 300 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }

    public static (double H, double S, double V) ToHsv(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var d = max - min;
        double h = d == 0 ? 0
            : max == r ? 60 * ((g - b) / d % 6)
            : max == g ? 60 * ((b - r) / d + 2)
            : 60 * ((r - g) / d + 4);
        if (h < 0)
        {
            h += 360;
        }
        return (h, max == 0 ? 0 : d / max, max);
    }

    private static Brush TryBrush(string key, Color fallback) =>
        Application.Current?.TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    /// <summary>Düğme yalnızca renk kutusunu gösterir (sistem düğme görünümü olmadan).</summary>
    private static ControlTemplate SwatchTemplate()
    {
        var template = new ControlTemplate(typeof(ColorPickerButton));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        template.VisualTree = presenter;
        return template;
    }
}
