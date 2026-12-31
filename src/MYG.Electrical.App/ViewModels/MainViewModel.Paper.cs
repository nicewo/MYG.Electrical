using System.Globalization;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Proje genelinde kağıt türü: Proje menüsü ve Özellikler paneli aynı yolu kullanır.</summary>
public sealed partial class MainViewModel
{
    public RelayCommand SetPaperCommand => _setPaperCommand ??= new RelayCommand(p => SetProjectPaper(Enum.Parse<PageFormat>((string)p!)));

    private RelayCommand? _setPaperCommand;

    public bool IsPaperA4 => Session.Document.Settings.PaperFormat == PageFormat.A4;
    public bool IsPaperA3 => Session.Document.Settings.PaperFormat == PageFormat.A3;
    public bool IsPaperA2 => Session.Document.Settings.PaperFormat == PageFormat.A2;
    public bool IsPaperA1 => Session.Document.Settings.PaperFormat == PageFormat.A1;

    public RelayCommand AlignToGridCommand => _alignToGridCommand ??= new RelayCommand(_ => AlignToGrid());

    private RelayCommand? _alignToGridCommand;

    private void AlignToGrid()
    {
        var result = Session.AlignProjectToGrid();
        Canvas?.ZoomToFit();
        var summary = result.ChangedPages == 0 && result.Skipped.Count == 0
            ? "Bütün sayfalar ızgarada"
            : $"{result.ChangedPages} sayfa ızgaraya oturtuldu";
        if (result.Skipped.Count > 0)
        {
            summary += $"; olduğu gibi bırakılan: {string.Join(", ", result.Skipped)}";
        }
        StatusMessage = summary;
    }

    private void SetProjectPaper(PageFormat format)
    {
        var result = Session.SetProjectPaper(format);
        NotifyPaper();
        Canvas?.ZoomToFit();

        var summary = result.ChangedPages == 0
            ? $"Kağıt {format}: yeniden yerleştirilecek sayfa yok"
            : $"Kağıt {format}: {result.ChangedPages} sayfa yerleştirildi";
        if (result.Shrunk.Count > 0)
        {
            var percent = (result.Shrunk.Min(s => s.Ratio) * 100).ToString("0", CultureInfo.CurrentCulture);
            summary += $", {result.Shrunk.Count} sayfa küçültüldü (en az %{percent})";
        }
        StatusMessage = summary;

        if (result.NotFitting.Count > 0)
        {
            _dialogs.ShowInfo($"Şu sayfalar {format} kağıda sığmadığı için olduğu gibi bırakıldı:\n\n{string.Join("\n", result.NotFitting)}");
        }
    }

    /// <summary>Geri al / yinele sayfa boyutunu değiştirdiyse görünüm yeniden sığdırılır.</summary>
    private void KeepPageFitted(Action action)
    {
        var before = (Session.ActivePage.Width, Session.ActivePage.Height);
        action();
        if (before != (Session.ActivePage.Width, Session.ActivePage.Height))
        {
            Canvas?.ZoomToFit();
        }
    }

    private void NotifyPaper()
    {
        OnPropertyChanged(nameof(IsPaperA4));
        OnPropertyChanged(nameof(IsPaperA3));
        OnPropertyChanged(nameof(IsPaperA2));
        OnPropertyChanged(nameof(IsPaperA1));
    }
}
