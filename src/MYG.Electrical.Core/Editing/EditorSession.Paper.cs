using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Editing;

/// <summary>Küçültülen sayfa: <paramref name="Ratio"/> yeni çizimin eskisine oranı (&lt; 1).</summary>
public sealed record ShrunkPage(string Name, double Ratio);

/// <summary>Proje kağıdını değiştirmenin sonucu; <paramref name="NotFitting"/> sayfaları olduğu gibi kalır.</summary>
public sealed record ProjectPaperResult(int ChangedPages, IReadOnlyList<ShrunkPage> Shrunk, IReadOnlyList<string> NotFitting);

/// <summary>Bütün projeyi etkileyen kağıt değişikliği: geri/ileri almada her sayfanın kabloları baştan hesaplanır.</summary>
internal sealed class ProjectPaperCommand(IReadOnlyList<IEditCommand> commands) : IEditCommand, IPageListCommand
{
    private readonly CompositeCommand _inner = new("Proje kağıdı", commands);

    public string Description => _inner.Description;
    public void Execute() => _inner.Execute();
    public void Undo() => _inner.Undo();
}

public sealed partial class EditorSession
{
    /// <summary>
    /// Bütün sayfaları yeni kağıda yeniden yerleştirir ve proje kağıdını değiştirir (tek geri alma adımı). Sayfa
    /// yönleri korunur; pano sayfasında yalnız çizim ölçeği değişir, gerçek ölçüler aynı kalır.
    /// </summary>
    public ProjectPaperResult SetProjectPaper(PageFormat format)
    {
        var frame = Document.Settings.Frame;
        var commands = new List<IEditCommand>();
        var shrunk = new List<ShrunkPage>();
        var notFitting = new List<string>();
        var changed = 0;
        foreach (var page in Document.Pages.Where(p => p.Format != format))
        {
            var target = Page.Create(page.Name, page.Type, format, page.Orientation);
            var setFormat = new SetPropertyCommand<(PageFormat, PageOrientation)>("Sayfa formatı",
                v => page.SetFormat(v.Item1, v.Item2), (page.Format, page.Orientation), (format, page.Orientation), page: page);
            if (PanelGeometry.IsPanelPage(page))
            {
                var from = PanelGeometry.Scale(page);
                var to = from;
                if (PanelGeometry.Enclosure(page) is { } e)
                {
                    if (PanelGeometry.BestScale(target, e.RealWidthMm, e.RealHeightMm, frame) is not { } best)
                    {
                        notFitting.Add(page.Name);
                        continue;
                    }
                    to = best;
                }
                commands.Add(setFormat);
                if (from != to)
                {
                    commands.Add(new PanelRescaleCommand(page, from, to));
                    if (to > from)
                    {
                        shrunk.Add(new(page.Name, from / to));
                    }
                }
            }
            else
            {
                var refit = PageRefit.Refit(page, format, page.Orientation, frame, Catalog);
                if (!refit.Fits)
                {
                    notFitting.Add(page.Name);
                    continue;
                }
                commands.Add(new RemoveObjectsCommand(page, page.Objects.ToList()));
                commands.Add(setFormat);
                commands.Add(new AddObjectsCommand(page, refit.Objects));
                var ratio = refit.Scale;
                if (page.Type == PageType.Schematic)
                {
                    commands.Add(new SetPropertyCommand<double>("Çizim oranı", v => page.DrawingScale = v,
                        page.DrawingScale, refit.Scale, page: page));
                    ratio /= page.DrawingScale;
                }
                if (ratio < 1)
                {
                    shrunk.Add(new(page.Name, ratio));
                }
            }
            changed++;
        }

        var settings = Document.Settings;
        if (changed == 0 && settings.PaperFormat == format)
        {
            return new(0, shrunk, notFitting);
        }
        // Ayar komutu her zaman eklenir: sayfa değiştiyse grup en az iki komutludur, yani ProjectPaperCommand ile sarılır.
        commands.Add(new SetPropertyCommand<PageFormat>("Proje kağıdı", v => settings.PaperFormat = v, settings.PaperFormat, format));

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
            if (changed > 0)
            {
                ArrangeLabels(allPages: true);
            }
        }
        finally
        {
            History.EndGroup(all => new ProjectPaperCommand(all));
        }
        PagesChanged?.Invoke(this, EventArgs.Empty);
        SceneChanged?.Invoke(this, SceneChangedEventArgs.All);
        return new(changed, shrunk, notFitting);
    }
}
