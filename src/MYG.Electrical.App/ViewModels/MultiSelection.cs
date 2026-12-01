namespace MYG.Electrical.App.ViewModels;

/// <summary>
/// Çoklu seçimde sağ panelin ortak özellikleri: her nesnenin satırları ayrı ayrı kurulur, hepsinde bulunan düzenlenebilir
/// satırlar birleştirilir. Değerler aynıysa değer, farklıysa "*" görünür; yazılan değer hepsine tek geri alma adımında uygulanır.
/// </summary>
public static class MultiSelection
{
    /// <summary>Değerler farklı olduğunda gösterilen işaret.</summary>
    public const string Mixed = "*";

    /// <summary>Her nesnede ayrı olması gereken kimlik alanları (hepsine aynı değer yazmak anlamsız/zararlı).</summary>
    private static readonly HashSet<string> IdentityLabels = ["Tanım", "Klemens no", "Bağlantı adı", "Ad", "Alan"];

    /// <param name="perObject">Her seçili nesnenin kendi satırları (tek seçimdeki gibi).</param>
    /// <param name="batch">Değişiklikleri tek geri alma adımına toplayan kapsam (ör. <c>session.BeginBatch</c>).</param>
    public static List<PropertyRow> Merge(IReadOnlyList<IReadOnlyList<PropertyRow>> perObject, Func<string, IDisposable> batch)
    {
        var result = new List<PropertyRow>();
        if (perObject.Count == 0)
        {
            return result;
        }

        var keyed = perObject.Select(Index).ToList();
        string? lastSection = null;
        foreach (var key in keyed[0].Order)
        {
            if (!keyed[0].Rows.TryGetValue(key, out var first))
            {
                continue;
            }
            if (keyed.Skip(1).Any(k => !k.Rows.ContainsKey(key)))
            {
                continue;
            }
            var rows = keyed.Select(k => k.Rows[key]).ToList();
            if (rows.Any(r => r.GetType() != first.GetType()) || Build(first.Label, rows, batch) is not { } merged)
            {
                continue;
            }
            if (key.Section != lastSection)
            {
                lastSection = key.Section;
                if (key.Section.Length > 0)
                {
                    var titles = keyed.Select(k => k.Titles[key.Section]).Distinct().ToList();
                    result.Add(new SectionRow(titles.Count == 1 ? titles[0] : key.Section));
                }
            }
            result.Add(merged);
        }
        return result;
    }

    private readonly record struct RowKey(string Section, string Label, Type Kind);

    private sealed record Indexed(List<RowKey> Order, Dictionary<RowKey, PropertyRow> Rows, Dictionary<string, string> Titles);

    /// <summary>
    /// Satırları (bölüm türü, etiket, satır türü) anahtarıyla dizinler. Bölüm başlığının ilk kelimesi bölüm türüdür
    /// ("Cihaz -K1" → "Cihaz") ki farklı cihazların kayıt alanları eşleşsin. Aynı nesnede tekrar eden anahtar atlanır.
    /// </summary>
    private static Indexed Index(IReadOnlyList<PropertyRow> rows)
    {
        var order = new List<RowKey>();
        var map = new Dictionary<RowKey, PropertyRow>();
        var duplicates = new HashSet<RowKey>();
        var titles = new Dictionary<string, string>();
        var section = string.Empty;
        foreach (var row in rows)
        {
            if (row is SectionRow sr)
            {
                section = sr.Label.Split(' ', 2)[0];
                titles.TryAdd(section, sr.Label);
                continue;
            }
            if (!IsEditable(row) || (section.Length == 0 && IdentityLabels.Contains(row.Label)) || row.Label is "Klemens no" or "Cihaz tanımı")
            {
                continue;
            }
            var key = new RowKey(section, row.Label, row.GetType());
            if (map.TryAdd(key, row))
            {
                order.Add(key);
            }
            else
            {
                duplicates.Add(key);
            }
        }
        foreach (var d in duplicates)
        {
            map.Remove(d);
        }
        return new Indexed(order, map, titles);
    }

    private static bool IsEditable(PropertyRow row) => row switch
    {
        TextRow t => !t.IsReadOnly,
        NumberRow n => !n.IsReadOnly,
        ChoiceRow or BoolRow => true,
        _ => false,
    };

    private static PropertyRow? Build(string label, IReadOnlyList<PropertyRow> rows, Func<string, IDisposable> batch)
    {
        void ApplyAll<T>(IEnumerable<T> targets, Action<T> apply)
        {
            using (batch(label))
            {
                foreach (var t in targets)
                {
                    apply(t);
                }
            }
        }

        switch (rows[0])
        {
            case TextRow:
            {
                var list = rows.Cast<TextRow>().ToList();
                return new TextRow(label, () => Common(list.Select(r => r.Getter())) ?? Mixed,
                    v =>
                    {
                        if (v != Mixed)
                        {
                            ApplyAll(list, r => r.Setter!(v));
                        }
                    });
            }
            case NumberRow n:
            {
                var list = rows.Cast<NumberRow>().ToList();
                bool IsMixed()
                {
                    var values = list.Select(r => r.Getter()).ToList();
                    return values.Any(v => Math.Abs(v - values[0]) > 1e-9);
                }
                return new NumberRow(label, () => list[0].Getter(), v => ApplyAll(list, r => r.Setter!(v)), n.Format, IsMixed);
            }
            case ChoiceRow c:
            {
                var list = rows.Cast<ChoiceRow>().ToList();
                if (list.Any(r => !r.Options.SequenceEqual(c.Options)))
                {
                    return null;
                }
                return new ChoiceRow(label, [Mixed, .. c.Options], () => Common(list.Select(r => r.Getter())) ?? Mixed,
                    v =>
                    {
                        if (v != Mixed)
                        {
                            ApplyAll(list, r => r.Setter(v));
                        }
                    });
            }
            case BoolRow:
            {
                var list = rows.Cast<BoolRow>().ToList();
                return new BoolRow(label, () => list[0].Getter(), v => ApplyAll(list, r => r.Setter(v)),
                    () => list.Select(r => r.Getter()).Distinct().Count() > 1);
            }
            default:
                return null;
        }
    }

    private static string? Common(IEnumerable<string> values)
    {
        string? first = null;
        foreach (var v in values)
        {
            if (first is null)
            {
                first = v;
            }
            else if (v != first)
            {
                return null;
            }
        }
        return first;
    }
}
