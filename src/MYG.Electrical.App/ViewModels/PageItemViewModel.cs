using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.App.ViewModels;

public sealed class PageItemViewModel(Page page, int number) : ObservableObject
{
    private bool _isSelected;
    private bool _changedSinceRevision;

    /// <summary>Son yayınlanan revizyondan bu yana değişti (ya da sonradan eklendi).</summary>
    public bool ChangedSinceRevision
    {
        get => _changedSinceRevision;
        set
        {
            if (SetField(ref _changedSinceRevision, value))
            {
                OnPropertyChanged(nameof(Display));
            }
        }
    }

    /// <summary>Proje gezgininde seçili (aktif sayfa).</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    public Page Page { get; } = page;
    public int Number { get; } = number;
    public string Name => Page.Name;
    public string Kind => Page.Type switch { PageType.Cover => "Kapak", PageType.PanelLayout => "Pano", _ => "Şema" };
    public string Display => $"{Number}. {Page.Name}{(ChangedSinceRevision ? "  ●" : "")}";
    public string Details => $"{Kind} · {Page.Format} {(Page.Orientation == PageOrientation.Landscape ? "yatay" : "dikey")}" +
        (Page.RevisionMark.Length > 0 ? $" · Rev. {Page.RevisionMark}" : "") + (ChangedSinceRevision ? " · yayından sonra değişti" : "");

    public void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Display));
        OnPropertyChanged(nameof(Details));
        OnPropertyChanged(nameof(Kind));
    }
}

/// <summary>Proje ağacının kök düğümü.</summary>
public sealed class ProjectNodeViewModel(string name, IEnumerable<PageItemViewModel> pages) : ObservableObject
{
    private bool _isSelected;

    public string Name { get; } = name;
    public IEnumerable<PageItemViewModel> Pages { get; } = pages;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }
}
