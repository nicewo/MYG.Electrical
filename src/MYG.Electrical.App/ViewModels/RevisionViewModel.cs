using MYG.Electrical.App.Mvvm;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Revizyon yayınlama penceresi: yeni harf, değişiklik listesi, açıklama (özetle dolu gelir), ad, tarih.</summary>
public sealed class RevisionViewModel(string revision, bool first, string summary, IReadOnlyList<string> details, string name, string date) : ObservableObject
{
    private string _change = first && summary.Length == 0 ? "İlk yayın" : summary;
    private string _name = name;
    private string _date = date;

    public string Revision { get; } = revision;
    public bool IsFirst { get; } = first;
    public IReadOnlyList<string> Details { get; } = details;

    public string Title => IsFirst ? $"İlk yayın — Revizyon {Revision}" : $"Revizyon {Revision} yayınla";

    public string Explanation => IsFirst
        ? "Projenin şu anki hâli yayınlanmış kabul edilir. Bundan sonra değişen sayfalar listede ● ile işaretlenir; bir sonraki yayında yeni revizyon harfiyle damgalanır ve antette görünür."
        : "Aşağıdaki değişiklikler yayınlanır: değişen ve eklenen sayfalar antette 'Değiştirildi: Rev. " + Revision + "' olarak damgalanır, revizyon tablosuna satır eklenir. Ctrl+Z ile geri alınır.";

    public string Change { get => _change; set => SetField(ref _change, value ?? string.Empty); }
    public string Name { get => _name; set => SetField(ref _name, value ?? string.Empty); }
    public string Date { get => _date; set => SetField(ref _date, value ?? string.Empty); }
}
