using System.Globalization;
using System.Windows;

namespace MYG.Electrical.App.Views;

public partial class PanelPageWindow : Window
{
    public double PanelWidth { get; private set; }
    public double PanelHeight { get; private set; }
    public double PanelDepth { get; private set; }

    public PanelPageWindow(double width, double height, double depth)
    {
        InitializeComponent();
        WidthBox.Text = width.ToString("0.##", CultureInfo.CurrentCulture);
        HeightBox.Text = height.ToString("0.##", CultureInfo.CurrentCulture);
        DepthBox.Text = depth.ToString("0.##", CultureInfo.CurrentCulture);
        Loaded += (_, _) =>
        {
            WidthBox.Focus();
            WidthBox.SelectAll();
        };
    }

    private static bool TryRead(System.Windows.Controls.TextBox box, out double value) =>
        double.TryParse(box.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value is >= 100 and <= 5000;

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (!TryRead(WidthBox, out var w))
        {
            WidthBox.Focus();
            return;
        }
        if (!TryRead(HeightBox, out var h))
        {
            HeightBox.Focus();
            return;
        }
        if (!TryRead(DepthBox, out var d))
        {
            DepthBox.Focus();
            return;
        }
        (PanelWidth, PanelHeight, PanelDepth) = (w, h, d);
        DialogResult = true;
    }
}
