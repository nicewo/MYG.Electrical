using PdfSharp.Fonts;

namespace MYG.Electrical.Infrastructure.Pdf;

/// <summary>
/// PDFsharp (Core) için sistem fontlarını bulan çözümleyici. Projede seçilen yazı tipi (Arial, Calibri, Segoe UI,
/// Tahoma, Verdana, Consolas, Times New Roman) Windows font klasöründen gömülür; bulunamazsa Arial, Linux'ta
/// Liberation Sans / DejaVu Sans kullanılır. Türkçe karakterler (ç, ğ, ı, ö, ş, ü) bu fontlarda mevcuttur.
/// </summary>
public sealed class PdfFontResolver : IFontResolver
{
    /// <summary>PDFsharp'a verilen aile adlarının ön eki: "MYG Sans|Calibri".</summary>
    public const string FamilyName = "MYG Sans";
    private const string BoldSuffix = "|b";

    /// <summary>Aile → (normal, kalın) dosya adları (Windows Fonts klasörü).</summary>
    private static readonly Dictionary<string, (string Regular, string Bold)> WindowsFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Arial"] = ("arial.ttf", "arialbd.ttf"),
        ["Calibri"] = ("calibri.ttf", "calibrib.ttf"),
        ["Segoe UI"] = ("segoeui.ttf", "segoeuib.ttf"),
        ["Tahoma"] = ("tahoma.ttf", "tahomabd.ttf"),
        ["Verdana"] = ("verdana.ttf", "verdanab.ttf"),
        ["Consolas"] = ("consola.ttf", "consolab.ttf"),
        ["Times New Roman"] = ("times.ttf", "timesbd.ttf"),
    };

    private static readonly string[] RegularFallbacks =
    [
        Path.Combine(FontsFolder, "arial.ttf"),
        Path.Combine(FontsFolder, "segoeui.ttf"),
        "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
    ];

    private static readonly string[] BoldFallbacks =
    [
        Path.Combine(FontsFolder, "arialbd.ttf"),
        Path.Combine(FontsFolder, "segoeuib.ttf"),
        "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    ];

    private static string FontsFolder => Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    private static readonly Lock InstallLock = new();

    /// <summary>Çözümleyiciyi bir kez global olarak kaydeder.</summary>
    public static void EnsureInstalled()
    {
        lock (InstallLock)
        {
            if (GlobalFontSettings.FontResolver is not PdfFontResolver)
            {
                GlobalFontSettings.FontResolver = new PdfFontResolver();
            }
        }
    }

    /// <summary>XFont için aile adı: projenin yazı tipini taşır.</summary>
    public static string FamilyFor(string? family) =>
        string.IsNullOrWhiteSpace(family) ? FamilyName : $"{FamilyName}|{family.Trim()}";

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        var family = familyName.StartsWith(FamilyName + "|", StringComparison.Ordinal)
            ? familyName[(FamilyName.Length + 1)..]
            : string.Empty;
        return new FontResolverInfo(family + (isBold ? BoldSuffix : string.Empty));
    }

    public byte[]? GetFont(string faceName)
    {
        var bold = faceName.EndsWith(BoldSuffix, StringComparison.Ordinal);
        var family = bold ? faceName[..^BoldSuffix.Length] : faceName;
        var path = Candidates(family, bold).FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("PDF için uygun bir TrueType font bulunamadı (Arial / Liberation Sans / DejaVu Sans).");
        return File.ReadAllBytes(path);
    }

    /// <summary>Önce seçilen ailenin dosyası, sonra genel yedekler (kalın yoksa normal).</summary>
    public static IEnumerable<string> Candidates(string family, bool bold)
    {
        if (WindowsFiles.TryGetValue(family, out var files))
        {
            yield return Path.Combine(FontsFolder, bold ? files.Bold : files.Regular);
            if (bold)
            {
                yield return Path.Combine(FontsFolder, files.Regular);
            }
        }
        foreach (var p in bold ? BoldFallbacks.Concat(RegularFallbacks) : RegularFallbacks)
        {
            yield return p;
        }
    }
}
