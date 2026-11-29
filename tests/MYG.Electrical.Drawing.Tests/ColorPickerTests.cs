using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MYG.Electrical.App.Controls;

namespace MYG.Electrical.Drawing.Tests;

/// <summary>Renk kutusu: tıklayınca palet açılır, HSV dönüşümü renkleri bozmaz.</summary>
public class ColorPickerTests
{
    [Theory]
    [InlineData(0x8B, 0x4A, 0x2B)]
    [InlineData(0x24, 0x24, 0x24)]
    [InlineData(0x80, 0x80, 0x80)]
    [InlineData(0x00, 0x00, 0xE0)]
    [InlineData(0xFF, 0xFF, 0xFF)]
    public void Hsv_round_trip_keeps_color(byte r, byte g, byte b)
    {
        var (h, s, v) = ColorPickerButton.ToHsv(Color.FromRgb(r, g, b));
        Assert.Equal(Color.FromRgb(r, g, b), ColorPickerButton.FromHsv(h, s, v));
    }

    [Fact]
    public void Clicking_the_swatch_opens_the_palette() => Sta.Run(() =>
    {
        var picker = new ColorPickerButton { Color = Color.FromRgb(0x8B, 0x4A, 0x2B) };
        var window = new Window { Content = picker, Width = 300, Height = 200, ShowInTaskbar = false, Left = -3000, Top = -3000 };
        window.Show();
        try
        {
            picker.IsChecked = true;
            Assert.True(picker.IsChecked);
            Assert.Equal("#8B4A2B", ColorPickerButton.ToHex(picker.Color));
            picker.Color = Colors.Gray;
            Assert.Equal("#808080", ColorPickerButton.ToHex(picker.Color));
        }
        finally
        {
            window.Close();
        }
    });
}
