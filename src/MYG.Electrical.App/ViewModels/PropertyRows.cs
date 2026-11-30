using System.Globalization;
using MYG.Electrical.App.Mvvm;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Özellik panelindeki tek satır.</summary>
public abstract class PropertyRow(string label) : ObservableObject
{
    public string Label { get; } = label;

    /// <summary>Model değiştiğinde görüntülenen değeri yeniler.</summary>
    public abstract void Refresh();
}

public sealed class SectionRow(string title) : PropertyRow(title)
{
    public override void Refresh() { }
}

public sealed class TextRow(string label, Func<string> getter, Action<string>? setter) : PropertyRow(label)
{
    public bool IsReadOnly => setter is null;
    internal Func<string> Getter => getter;
    internal Action<string>? Setter => setter;

    public string Value
    {
        get => getter();
        set
        {
            if (setter is not null && value != getter())
            {
                setter(value);
            }
            OnPropertyChanged();
        }
    }

    public override void Refresh() => OnPropertyChanged(nameof(Value));
}

/// <summary>Sayısal değer (mm, derece...). Geçersiz girişte eski değere döner.</summary>
/// <remarks><paramref name="mixed"/>: çoklu seçimde değerler farklıysa "*" gösterilir.</remarks>
public sealed class NumberRow(string label, Func<double> getter, Action<double>? setter, string format = "0.##", Func<bool>? mixed = null)
    : PropertyRow(label)
{
    public bool IsReadOnly => setter is null;
    internal Func<double> Getter => getter;
    internal Action<double>? Setter => setter;
    internal string Format => format;

    public string Value
    {
        get => mixed?.Invoke() == true ? MultiSelection.Mixed : getter().ToString(format, CultureInfo.CurrentCulture);
        set
        {
            var normalized = value.Trim().Replace(',', '.');
            if (setter is not null && double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                && double.IsFinite(v) && (mixed?.Invoke() == true || Math.Abs(v - getter()) > double.Epsilon))
            {
                setter(v);
            }
            OnPropertyChanged();
        }
    }

    public override void Refresh() => OnPropertyChanged(nameof(Value));
}

public sealed class ChoiceRow(string label, IReadOnlyList<string> options, Func<string> getter, Action<string> setter) : PropertyRow(label)
{
    public IReadOnlyList<string> Options { get; } = options;
    internal Func<string> Getter => getter;
    internal Action<string> Setter => setter;

    public string Value
    {
        get => getter();
        set
        {
            if (value is not null && value != getter())
            {
                setter(value);
            }
            OnPropertyChanged();
        }
    }

    public override void Refresh() => OnPropertyChanged(nameof(Value));
}

/// <remarks><paramref name="mixed"/>: çoklu seçimde değerler farklıysa kutu belirsiz (■) görünür.</remarks>
public sealed class BoolRow(string label, Func<bool> getter, Action<bool> setter, Func<bool>? mixed = null) : PropertyRow(label)
{
    internal Func<bool> Getter => getter;
    internal Action<bool> Setter => setter;

    public bool? Value
    {
        get => mixed?.Invoke() == true ? null : getter();
        set
        {
            if (value is bool b && (mixed?.Invoke() == true || b != getter()))
            {
                setter(b);
            }
            OnPropertyChanged();
        }
    }

    public override void Refresh() => OnPropertyChanged(nameof(Value));
}

/// <summary>Dosya yolu + Gözat düğmesi.</summary>
public sealed class FileRow(string label, Func<string> getter, Action<string> setter, Func<string?> browse) : PropertyRow(label)
{
    public string Value
    {
        get => getter();
        set
        {
            if (value != getter())
            {
                setter(value);
            }
            OnPropertyChanged();
        }
    }

    public RelayCommand BrowseCommand => new(() =>
    {
        if (browse() is { } path)
        {
            Value = path;
        }
    });

    public RelayCommand ClearCommand => new(() => Value = string.Empty);

    public override void Refresh() => OnPropertyChanged(nameof(Value));
}

/// <summary>Panelde komut düğmesi (ör. "Resim ayarları…").</summary>
public sealed class ButtonRow(string label, Action action) : PropertyRow(label)
{
    public RelayCommand Command { get; } = new(action);

    public override void Refresh() { }
}
