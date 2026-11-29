using System.Windows;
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
    public void Picker_builds_and_follows_bound_color() => Sta.Run(() =>
    {
        // Açılır pencere sınamada açılmaz (CI'da masaüstü yok); yalnızca kurulum ve renk izleme
        var picker = new ColorPickerButton { Color = Color.FromRgb(0x8B, 0x4A, 0x2B) };
        picker.Measure(new Size(100, 50));
        Assert.Equal("#8B4A2B", ColorPickerButton.ToHex(picker.Color));
        picker.Color = Colors.Gray;
        Assert.Equal("#808080", ColorPickerButton.ToHex(picker.Color));
        Assert.Equal(Colors.Gray, ((SolidColorBrush)((System.Windows.Controls.Border)picker.Content).Background).Color);
    });
}
