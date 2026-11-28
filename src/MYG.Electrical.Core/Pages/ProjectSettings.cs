namespace MYG.Electrical.Core.Pages;

/// <summary>Projeye özel ayarlar (dosyayla birlikte saklanır).</summary>
public sealed class ProjectSettings
{
    public const string DefaultReferenceFormat = "-{prefix}{n}";
    public const string DefaultWireNumberFormat = "{n}";

    /// <summary>Cihaz etiketi şablonu. Yer tutucular: {prefix} (IEC 81346-2 harfi), {n} (sıra), {page} (sayfa no).</summary>
    public string ReferenceFormat { get; set; } = DefaultReferenceFormat;

    /// <summary>Kablo numarası şablonu. Yer tutucular: {n}, {page}, {column}.</summary>
    public string WireNumberFormat { get; set; } = DefaultWireNumberFormat;

    /// <summary>Şema yazı tipi ve tanımlayıcı metin boyları.</summary>
    public TextSettings Text { get; set; } = new();
}

/// <summary>
/// Projenin yazı tipi ve tanımlayıcı metinlerin (cihaz etiketi, işlev metni, çapraz referans, pin, kablo numarası,
/// potansiyel ve sayfa bağlantısı) yüksekliği, mm. Ekran ve PDF aynı değerleri kullanır.
/// </summary>
public sealed class TextSettings
{
    public const string DefaultFontFamily = "Arial";
    public const double MinHeight = 0.8;
    public const double MaxHeight = 20;

    /// <summary>Seçilebilir yazı tipleri: Windows'ta hazır bulunan, Türkçe karakterli fontlar.</summary>
    public static IReadOnlyList<string> AvailableFonts { get; } =
        ["Arial", "Calibri", "Segoe UI", "Tahoma", "Verdana", "Consolas", "Times New Roman"];

    public string FontFamily { get; set; } = DefaultFontFamily;

    /// <summary>Cihaz etiketi (-K1), kalın.</summary>
    public double ReferenceHeight { get; set; } = 3.0;

    /// <summary>İşlev metni (etiketin altı).</summary>
    public double DescriptionHeight { get; set; } = 2.5;

    /// <summary>Kontak aynası ve ana fonksiyon konumu.</summary>
    public double CrossReferenceHeight { get; set; } = 2.5;

    /// <summary>Pin numaraları (bağlantı tanımı).</summary>
    public double PinHeight { get; set; } = 2.0;

    public double WireNumberHeight { get; set; } = 2.2;

    public double PotentialNameHeight { get; set; } = 3.0;

    /// <summary>Sayfa bağlantısı adı ve karşı uç referansı.</summary>
    public double LinkHeight { get; set; } = 2.5;

    public static double Clamp(double h) => double.IsFinite(h) ? Math.Clamp(h, MinHeight, MaxHeight) : 2.5;

    public TextSettings Clone() => (TextSettings)MemberwiseClone();
}
