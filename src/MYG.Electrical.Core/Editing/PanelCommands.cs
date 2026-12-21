using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Editing;

/// <summary>Pano sayfasının ölçeğini değiştirir (geri alınabilir): bütün pano nesneleri yeniden boyutlanır.</summary>
public sealed class PanelRescaleCommand(Page page, double fromScale, double toScale) : IEditCommand, IPageScopedCommand
{
    public Page? Page => page;
    public string Description => "Pano ölçeği";

    public void Execute() => PanelGeometry.Rescale(page, fromScale, toScale);
    public void Undo() => PanelGeometry.Rescale(page, toScale, fromScale);
}
