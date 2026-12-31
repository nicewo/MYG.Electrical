using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Editing;

/// <summary>Izgaraya oturtmanın sonucu; <paramref name="Skipped"/> sayfaları olduğu gibi kalır.</summary>
public sealed record GridAlignResult(int ChangedPages, IReadOnlyList<string> Skipped);

public sealed partial class EditorSession
{
    /// <summary>Bir pini <c>5 mm * çizim oranı</c> ızgarasının dışında kalan şema sayfaları.</summary>
    public IReadOnlyList<Page> OffGridPages() => Document.Pages
        .Where(p => p.Type == PageType.Schematic && IsOffGrid(p.Objects, p.DrawingScale))
        .ToList();

    /// <summary>
    /// Izgara dışı şema sayfalarını kendi kağıtlarında yeniden yerleştirir (tek geri alma adımı). Sığmayan,
    /// bağlantısı değişecek ya da yine ızgara dışında kalacak sayfa olduğu gibi bırakılır.
    /// </summary>
    public GridAlignResult AlignProjectToGrid()
    {
        var commands = new List<IEditCommand>();
        var skipped = new List<string>();
        var changed = 0;
        foreach (var page in OffGridPages())
        {
            var refit = PageRefit.Refit(page, page.Format, page.Orientation, Document.Settings.Frame, Catalog);
            if (!refit.Fits || IsOffGrid(refit.Objects, refit.Scale) || !Links(page.Objects).SetEquals(Links(refit.Objects)))
            {
                skipped.Add(page.Name);
                continue;
            }
            commands.Add(new RemoveObjectsCommand(page, page.Objects.ToList()));
            commands.Add(new AddObjectsCommand(page, refit.Objects));
            commands.Add(new SetPropertyCommand<double>("Çizim oranı", v => page.DrawingScale = v,
                page.DrawingScale, refit.Scale, page: page));
            changed++;
        }
        if (changed == 0)
        {
            return new(0, skipped);
        }

        ClearSelection();
        History.BeginGroup();
        try
        {
            foreach (var command in commands)
            {
                History.Execute(command);
            }
            IsDirty = true;
            RecomputeAllWires();
        }
        finally
        {
            History.EndGroup(all => new ProjectPaperCommand(all));
        }
        PagesChanged?.Invoke(this, EventArgs.Empty);
        SceneChanged?.Invoke(this, SceneChangedEventArgs.All);
        return new(changed, skipped);
    }

    private static bool IsOffGrid(IReadOnlyList<DrawingObject> objects, double scale)
    {
        var step = GeometryConstants.DefaultGridSpacingMm * (scale > 0 ? scale : 1);
        bool Off(double v) => Math.Abs(v / step - Math.Round(v / step)) > 1e-4;
        return AutoWireEngine.CollectPins(objects).Any(p => Off(p.Position.X) || Off(p.Position.Y));
    }

    private static HashSet<(PinRef, PinRef)> Links(IReadOnlyList<DrawingObject> objects) =>
        new AutoWireEngine().Compute(objects).Select(w => (w.From, w.To)).ToHashSet();
}
