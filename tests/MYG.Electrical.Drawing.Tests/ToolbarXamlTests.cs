using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace MYG.Electrical.Drawing.Tests;

/// <summary>
/// Ana penceredeki gruplu araç çubukları (MainWindow.xaml) uygulama temasıyla birlikte gerçekten yüklenip
/// çizilebiliyor mu: koyu araç çubuğu şablonu, simge stilleri, açılır menüler. XAML hatası açılışta değil burada yakalanır.
/// </summary>
public class ToolbarXamlTests
{
    private static readonly string AppDir =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "MYG.Electrical.App"));

    [Fact]
    public void Grouped_toolbars_load_with_theme_and_render() => Sta.Run(() =>
    {
        var xaml = File.ReadAllText(Path.Combine(AppDir, "Views", "MainWindow.xaml"));
        var tray = Regex.Match(xaml, @"<ToolBarTray .*?</ToolBarTray>", RegexOptions.Singleline).Value;
        Assert.NotEmpty(tray);
        // Olay bağlantıları x:Class gerektirir; dönüştürücü uygulama derlemesinde: sınamada çıkarılır
        tray = Regex.Replace(tray, @"\s(Click|ContextMenuOpening)=""[^""]*""", string.Empty);
        tray = tray.Replace(", Converter={StaticResource EnumEquals}", string.Empty);

        // Controls.xaml renkleri Source ile birleştirir; dosyadan okurken renk sözlüğü satır içine konur
        var colors = File.ReadAllText(Path.Combine(AppDir, "Themes", "Colors.xaml"));
        colors = colors[colors.IndexOf("<ResourceDictionary", StringComparison.Ordinal)..];
        var controls = File.ReadAllText(Path.Combine(AppDir, "Themes", "Controls.xaml"))
            .Replace("<ResourceDictionary Source=\"Colors.xaml\" />", colors);
        controls = controls[controls.IndexOf("<ResourceDictionary", StringComparison.Ordinal)..];
        // Statik kaynaklar ayrıştırma sırasında üst öğeden bulunur: tema sözlüğü kapsayıcı Grid'in kaynağı
        var root = (Grid)XamlReader.Parse(
            "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
            $"<Grid.Resources>{controls}</Grid.Resources>{tray}</Grid>");
        var parsed = root.Children.OfType<ToolBarTray>().Single();
        var window = new Window { Content = root, Width = 1800, Height = 200, ShowInTaskbar = false, Left = -3000, Top = -3000 };
        window.Show();
        window.UpdateLayout();
        try
        {
            Assert.Equal(["file", "edit", "draw", "wire", "arrange", "device", "page", "project", "view"], parsed.ToolBars.Select(t => (string)t.Tag));
            foreach (var bar in parsed.ToolBars)
            {
                // Dar ekranda (CI) sağdaki gruplar » taşma menüsüne geçebilir; şablon yine kurulmuş olmalı
                Assert.NotNull(bar.Template.FindName("PART_ToolBarPanel", bar));
                Assert.NotNull(bar.Template.FindName("PART_ToolBarOverflowPanel", bar));
                Assert.True(bar.ActualWidth > 0, $"{bar.Header} çizilmedi");
            }
            Assert.True(parsed.ToolBars[0].ActualWidth > 60);
            Assert.True(parsed.ToolBars.Sum(t => t.Items.Count) >= 40);
            Assert.Equal(2, parsed.ToolBars.Select(t => t.Band).Distinct().Count()); // varsayılan iki satır
            // Potansiyel ve bilgi alanı açılır menüleri
            var dropDowns = parsed.ToolBars.SelectMany(t => t.Items.OfType<Button>()).Where(b => b.ContextMenu is not null).ToList();
            Assert.Equal(2, dropDowns.Count);
            Assert.Contains(dropDowns, b => b.ContextMenu!.Items.Count >= 8);
        }
        finally
        {
            window.Close();
        }
    });
}
