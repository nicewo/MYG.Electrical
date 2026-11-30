using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace MYG.Electrical.Drawing.Tests;

/// <summary>Kablo etiketi tasarım penceresinin XAML'i tema kaynaklarıyla yüklenip çizilebiliyor mu.</summary>
public class WireLabelDesignerXamlTests
{
    private static readonly string AppDir =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "MYG.Electrical.App"));

    [Fact]
    public void Designer_window_content_loads_with_theme() => Sta.Run(() =>
    {
        var xaml = File.ReadAllText(Path.Combine(AppDir, "Views", "WireLabelDesignerWindow.xaml"));
        var styles = Regex.Match(xaml, "<Window.Resources>(.*?)</Window.Resources>", RegexOptions.Singleline).Groups[1].Value;
        var body = Regex.Match(xaml, @"<DockPanel Margin=""14"">.*</DockPanel>", RegexOptions.Singleline).Value;
        // Olay bağlantıları x:Class gerektirir: sınamada çıkarılır
        body = Regex.Replace(body, @"\s(Click|PreviewMouseLeftButtonDown|PreviewMouseMove|Drop)=""[^""]*""", string.Empty);
        Assert.NotEmpty(styles);
        Assert.NotEmpty(body);

        var colors = File.ReadAllText(Path.Combine(AppDir, "Themes", "Colors.xaml"));
        colors = colors[colors.IndexOf("<ResourceDictionary", StringComparison.Ordinal)..];
        var controls = File.ReadAllText(Path.Combine(AppDir, "Themes", "Controls.xaml"))
            .Replace("<ResourceDictionary Source=\"Colors.xaml\" />", colors);
        controls = controls[controls.IndexOf("<ResourceDictionary", StringComparison.Ordinal)..];
        controls = controls.Insert(controls.LastIndexOf("</ResourceDictionary>", StringComparison.Ordinal), styles);
        var root = (Grid)XamlReader.Parse(
            "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
            $"<Grid.Resources>{controls}</Grid.Resources>{body}</Grid>");
        var window = new Window { Content = root, Width = 900, Height = 700, ShowInTaskbar = false, Left = -3000, Top = -3000 };
        window.Show();
        try
        {
            Assert.True(root.ActualWidth > 0);
        }
        finally
        {
            window.Close();
        }
    });
}
