using MYG.Electrical.Core.Printing;

namespace MYG.Electrical.Core.Tests;

public class PrintLayoutTests
{
    [Fact]
    public void A4Landscape_OnA4_IsActualSize()
    {
        var p = PrintLayout.Place(297, 210, 200, 287);
        Assert.True(p.Landscape);
        Assert.True(p.Scale < 1); // yazdırılabilir alan sayfadan küçük → hafif küçültme
        var full = PrintLayout.Place(297, 210, 210, 297);
        Assert.Equal(1.0, full.Scale, 6);
        Assert.False(full.IsReduced);
        Assert.Null(full.Describe("A4", "A4"));
    }

    [Fact]
    public void A3Landscape_OnA4_ScalesTo70Percent()
    {
        var p = PrintLayout.Place(420, 297, 210, 297);
        Assert.True(p.Landscape);
        Assert.Equal(Math.Min(297.0 / 420, 210.0 / 297), p.Scale, 6);
        Assert.Equal("A3 sayfa A4'e %71 basılacak", p.Describe("A3 sayfa", "A4"));
        Assert.True(p.OffsetX >= 0 && p.OffsetY >= 0);
    }

    [Fact]
    public void Portrait_UsesPortraitArea()
    {
        var p = PrintLayout.Place(210, 297, 297, 210); // alan argüman sırası önemsiz
        Assert.False(p.Landscape);
        Assert.Equal(1.0, p.Scale, 6);
    }

    [Fact]
    public void SmallPage_IsNeverEnlarged_AndIsCentered()
    {
        var p = PrintLayout.Place(100, 50, 210, 297);
        Assert.Equal(1.0, p.Scale, 6);
        Assert.Equal((297 - 100) / 2.0, p.OffsetX, 6);
        Assert.Equal((210 - 50) / 2.0, p.OffsetY, 6);
    }

    [Fact]
    public void InvalidSizes_Throw() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PrintLayout.Place(0, 100, 210, 297));

    [Fact]
    public void PageRange_ParsesListsAndOpenRanges()
    {
        Assert.Equal([0, 1, 2, 4, 7, 8, 9], PrintPageRange.Parse("1-3, 5, 8-", 10));
        Assert.Equal([0, 1, 2], PrintPageRange.Parse("-3", 10));
        Assert.Equal([2], PrintPageRange.Parse("3;3", 10));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("11")]
    [InlineData("5-3")]
    [InlineData("1-x")]
    public void PageRange_RejectsInvalid(string text) => Assert.Null(PrintPageRange.Parse(text, 10));

    [Fact]
    public void FromRange_ConvertsToZeroBased()
    {
        Assert.Equal([1, 2, 3], PrintPageRange.FromRange(2, 4, 5));
        Assert.Null(PrintPageRange.FromRange(2, 6, 5));
    }
}
