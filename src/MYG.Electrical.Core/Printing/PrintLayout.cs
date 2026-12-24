using System.Globalization;

namespace MYG.Electrical.Core.Printing;

/// <summary>Bir sayfanın kağıda yerleşimi: ölçek ve mm cinsinden kayma.</summary>
/// <param name="Scale">1 = gerçek ölçü (1:1).</param>
/// <param name="OffsetX">Sayfa başlangıcının yazdırılabilir alan içindeki yatay konumu (mm).</param>
/// <param name="OffsetY">Dikey konum (mm).</param>
/// <param name="Landscape">Kağıt yatay mı?</param>
public readonly record struct PrintPlacement(double Scale, double OffsetX, double OffsetY, bool Landscape)
{
    public bool IsReduced => Scale < 0.9999;

    /// <summary>Küçültme olduysa kullanıcıya gösterilecek metin (ör. "A3 sayfa A4'e %70 basılacak"); yoksa null.</summary>
    public string? Describe(string pageLabel, string paperLabel) =>
        IsReduced ? $"{pageLabel} {paperLabel}'e %{Math.Round(Scale * 100).ToString("0", CultureInfo.InvariantCulture)} basılacak" : null;
}

/// <summary>Yazdırma ölçek / yerleşim hesabı (arayüzden bağımsız).</summary>
public static class PrintLayout
{
    /// <summary>
    /// Sayfayı yazdırılabilir alana yerleştirir. Varsayılan 1:1; sığmıyorsa orantılı küçültür, büyütmez. Ortalar.
    /// Kağıt yönü sayfaya göre seçilir (sayfa genişse yatay).
    /// </summary>
    /// <param name="pageWidth">Sayfa genişliği (mm).</param>
    /// <param name="pageHeight">Sayfa yüksekliği (mm).</param>
    /// <param name="areaShort">Yazdırılabilir alanın kısa kenarı (mm).</param>
    /// <param name="areaLong">Yazdırılabilir alanın uzun kenarı (mm).</param>
    public static PrintPlacement Place(double pageWidth, double pageHeight, double areaShort, double areaLong)
    {
        if (pageWidth <= 0 || pageHeight <= 0 || areaShort <= 0 || areaLong <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageWidth), "Sayfa ve yazdırılabilir alan ölçüleri pozitif olmalı.");
        }
        var landscape = pageWidth >= pageHeight;
        var lo = Math.Min(areaShort, areaLong);
        var hi = Math.Max(areaShort, areaLong);
        var areaW = landscape ? hi : lo;
        var areaH = landscape ? lo : hi;
        var scale = Math.Min(1.0, Math.Min(areaW / pageWidth, areaH / pageHeight));
        return new PrintPlacement(scale, (areaW - pageWidth * scale) / 2, (areaH - pageHeight * scale) / 2, landscape);
    }
}

/// <summary>"1-3, 5, 8-" biçimindeki sayfa aralığı (1 tabanlı) → 0 tabanlı sayfa indeksleri.</summary>
public static class PrintPageRange
{
    /// <returns>Sıralı, tekrarsız 0 tabanlı indeksler; geçersiz ya da boş sonuçta null.</returns>
    public static IReadOnlyList<int>? Parse(string? text, int pageCount)
    {
        if (string.IsNullOrWhiteSpace(text) || pageCount <= 0)
        {
            return null;
        }
        var set = new SortedSet<int>();
        foreach (var part in text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var dash = part.IndexOf('-', StringComparison.Ordinal);
            int from, to;
            if (dash < 0)
            {
                if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out from))
                {
                    return null;
                }
                to = from;
            }
            else
            {
                var a = part[..dash].Trim();
                var b = part[(dash + 1)..].Trim();
                from = 1;
                to = pageCount;
                if ((a.Length > 0 && !int.TryParse(a, NumberStyles.None, CultureInfo.InvariantCulture, out from))
                    || (b.Length > 0 && !int.TryParse(b, NumberStyles.None, CultureInfo.InvariantCulture, out to)))
                {
                    return null;
                }
            }
            if (from < 1 || to < from || to > pageCount)
            {
                return null;
            }
            for (var i = from; i <= to; i++)
            {
                set.Add(i - 1);
            }
        }
        return set.Count == 0 ? null : [.. set];
    }

    /// <summary>1 tabanlı [from, to] aralığını 0 tabanlı indekslere çevirir (PrintDialog.PageRange); sınır dışıysa null.</summary>
    public static IReadOnlyList<int>? FromRange(int from, int to, int pageCount) =>
        from >= 1 && to >= from && to <= pageCount ? [.. Enumerable.Range(from - 1, to - from + 1)] : null;
}
