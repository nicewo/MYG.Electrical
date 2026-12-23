using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Symbols;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using Xunit;

namespace MYG.Electrical.Core.Tests;

public class PanelPaperFitTests
{
    [Theory]
    [InlineData(600, 1200, PageOrientation.Portrait)]
    [InlineData(800, 1800, PageOrientation.Portrait)]
    [InlineData(1200, 800, PageOrientation.Landscape)]
    [InlineData(400, 300, PageOrientation.Landscape)]
    [InlineData(2000, 2000, PageOrientation.Landscape)]
    public void Panels_go_on_A4_and_fill_it(double w, double h, PageOrientation orientation)
    {
        var frame = new ProjectSettings().Frame;
        var page = PanelGeometry.CreatePage("P", w, h, 250, frame);
        Assert.Equal(PageFormat.A4, page.Format);
        Assert.Equal(orientation, page.Orientation);
        var scale = PanelGeometry.Scale(page);
        Assert.True(PanelGeometry.Fits(page, scale, frame));
        // Bir büyük çizim (bir küçük ölçek) artık sığmaz: kağıt en iyi şekilde dolu
        var i = Array.IndexOf(PanelGeometry.Scales, scale);
        Assert.True(i == 0 || !PanelGeometry.Fits(page, PanelGeometry.Scales[i - 1], frame));
        var area = PageLayout.DrawingArea(page, frame);
        var fill = Math.Max(w / scale / (area.Right - PanelGeometry.Origin.X - 15), h / scale / (area.Bottom - PanelGeometry.Origin.Y - 14));
        Assert.True(fill > 0.75, $"doluluk {fill:P0}");
    }

    [Fact]
    public void Fit_to_paper_moves_old_A3_page_to_A4_and_undoes_in_one_step()
    {
        var s = new EditorSession(ProjectDocument.CreateNew(), BuiltInSymbolLibrary.Instance);
        var page = s.AddPanelPage(600, 1200, 250);
        var rail = s.AddPanelRail(new Point2D(40, 60), new Point2D(60, 60))!;
        // Eski sürümün sayfası: A3 yatay, 1:10
        page.SetFormat(PageFormat.A3, PageOrientation.Landscape);
        PanelGeometry.Rescale(page, page.PanelScale, 10);
        var realOld = PanelGeometry.RealLength(page, rail);
        Assert.True(s.FitPanelToPaper());
        Assert.Equal(PageFormat.A4, page.Format);
        Assert.Equal(PageOrientation.Portrait, page.Orientation);
        Assert.Equal(realOld, PanelGeometry.RealLength(page, rail));
        Assert.False(s.FitPanelToPaper());
        s.Undo();
        Assert.Equal(PageFormat.A3, page.Format);
        Assert.Equal(10, page.PanelScale);
    }
}
