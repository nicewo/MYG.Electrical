namespace MYG.Electrical.Core.Pages;

/// <summary>Projeye özel ayarlar (dosyayla birlikte saklanır).</summary>
public sealed class ProjectSettings
{
    public const string DefaultReferenceFormat = "-{prefix}{n}";
    public const string DefaultWireNumberFormat = "{n}";

    /// <summary>Projenin kağıt boyu. Yeni projede A4; eski dosyada şema sayfalarından alınır.</summary>
    public PageFormat PaperFormat { get; set; } = PageFormat.A4;

    /// <summary>Cihaz etiketi şablonu. Yer tutucular: {prefix} (IEC 81346-2 harfi), {n} (sıra), {page} (sayfa no).</summary>
    public string ReferenceFormat { get; set; } = DefaultReferenceFormat;

    /// <summary>Kablo numarası şablonu. Yer tutucular: {n}, {page}, {column}.</summary>
    public string WireNumberFormat { get; set; } = DefaultWireNumberFormat;

    /// <summary>Şema yazı tipi ve tanımlayıcı metin boyları.</summary>
    public TextSettings Text { get; set; } = new();

    /// <summary>Çizim gösterim tercihleri (EPLAN görünümü).</summary>
    public DisplaySettings Display { get; set; } = new();

    /// <summary>Kablo etiketi formatı (şemada gösterim, etiket listesi / yazıcı çıktısı).</summary>
    public Network.WireLabelSettings WireLabel { get; set; } = new();

    /// <summary>Sayfa çerçevesi ve antet biçimi. Eski projeler Klasik kalır; yeni projeler EPLAN.</summary>
    public FrameStyle Frame { get; set; } = FrameStyle.Classic;

    /// <summary>Montaj plakası delik planı ölçüleri (ray/kanal vidaları).</summary>
    public PlateDrillSettings PlateDrill { get; set; } = new();

    /// <summary>Çizim ve rapor çıktılarının dili (antet etiketleri, rapor başlıkları). İhracat makinelerinde English.</summary>
    public OutputLanguage OutputLanguage { get; set; } = OutputLanguage.Turkish;

    /// <summary>
    /// PLC girişine / çıkışından giden kabloların rengi (renk verilmemiş kablolar için; klemenslerden geçen iletken
    /// boyunca). Şemada kablonun yanında, raporlarda ve kablo etiketlerinde görünür. Boşsa kural yok.
    /// </summary>
    public string PlcInputWireColor { get; set; } = string.Empty;

    public string PlcOutputWireColor { get; set; } = string.Empty;

    /// <summary>Kablo numaralandırma biçimi: sıra numarası (eski) ya da sinyal adı (EPLAN projelerindeki gibi).</summary>
    public WireNamingMode WireNaming { get; set; } = WireNamingMode.Sequential;
}

/// <summary>
/// Şemanın çizim biçimi. Her biri ayrı açılıp kapatılır; hepsi açıkken çizim EPLAN'a benzer. Ekran ve PDF aynıdır.
/// </summary>
public sealed class DisplaySettings
{
    /// <summary>Kablo numarası kablonun üzerinde eğik çentikle (EPLAN).</summary>
    public bool WireNumberTick { get; set; }

    /// <summary>T bağlantı noktası nokta yerine eğik dal çizgisiyle (EPLAN T düğümü).</summary>
    public bool EplanJunctions { get; set; }

    /// <summary>Sayfa bağlantısı dolu okla, metin "5.9 / AD" düzeninde.</summary>
    public bool EplanPageLinks { get; set; }

    /// <summary>Bobin/ana fonksiyonun kontak aynası sayfanın altında küçük kontak resimleriyle (13 ─╱─ 14 /17.4).</summary>
    public bool GraphicContactMirror { get; set; }

    /// <summary>
    /// EPLAN tarzı cihaz etiketi: sembolün solunda sağa hizalı, tanım kalın değil; altında işlev metni, üretici,
    /// model ve sipariş no ayrı satırlarda (-F1 / 1PC16 / SIEMENS / 5SL6116-7YA).
    /// </summary>
    public bool EplanLabels { get; set; }

    /// <summary>Kablo rengi (elle verilen ya da PLC kuralından) kablonun yanında küçük yazıyla (KAHVE, BEYAZ...).</summary>
    public bool ShowWireColor { get; set; }

    /// <summary>Hepsi açık mı.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsEplan => WireNumberTick && EplanJunctions && EplanPageLinks && GraphicContactMirror && EplanLabels && ShowWireColor;

    public void SetEplan(bool on) =>
        (WireNumberTick, EplanJunctions, EplanPageLinks, GraphicContactMirror, EplanLabels, ShowWireColor) = (on, on, on, on, on, on);

    public DisplaySettings Clone() => (DisplaySettings)MemberwiseClone();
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

    /// <summary>Pin işlev yazısı (PLC kutusunda kanalın işlevi: "PANO ACİL STOP").</summary>
    public double PinFunctionHeight { get; set; } = 3.0;

    public static double Clamp(double h) => double.IsFinite(h) ? Math.Clamp(h, MinHeight, MaxHeight) : 2.5;

    /// <summary>
    /// EPLAN çıktılarındaki ölçüler (firma projelerinden ölçüldü): tanım 2,5; işlev/üretici satırları 1,8;
    /// pin 1,8; kablo adı 1,4; sayfa bağlantısı 2,5; çapraz referans 1,8; yazı tipi Tahoma.
    /// </summary>
    public void SetEplan()
    {
        FontFamily = "Tahoma";
        ReferenceHeight = 2.5;
        DescriptionHeight = 1.8;
        CrossReferenceHeight = 1.8;
        PinHeight = 1.8;
        WireNumberHeight = 1.4;
        PotentialNameHeight = 2.5;
        LinkHeight = 2.5;
        PinFunctionHeight = 3.0;
    }

    public TextSettings Clone() => (TextSettings)MemberwiseClone();
}

/// <summary>Sayfa çerçevesi ve antet biçimi.</summary>
public enum FrameStyle
{
    /// <summary>Cilt paylı çerçeve, 24 mm antet (eski sürümler).</summary>
    Classic,

    /// <summary>
    /// EPLAN çıktısı gibi: kenardan 5 mm çerçeve, tam genişlik kolon şeridi (kapakta da), 14 mm antet (revizyon
    /// tablosu, düzenleyen/kontrol, proje açıklaması, firma, sayfa açıklaması, proje no, = / +, Sayfa n / toplam),
    /// köşelerde önceki ve sonraki sayfa numarası.
    /// </summary>
    Eplan,
}

/// <summary>Kablolara numara verme biçimi.</summary>
public enum WireNamingMode
{
    /// <summary>Potansiyel adı, yoksa şablondaki sıra numarası ({n}).</summary>
    Sequential,

    /// <summary>Potansiyel adı, PLC adresi (X10), sayfa bağlantısı adı, akış yönündeki cihaz ucu (M1-U1); yoksa sıra no.</summary>
    Signal,
}

/// <summary>
/// Montaj plakası delikleri (atölye varsayılanları, projeye göre değiştirilebilir): ray vidaları uçlardan
/// <see cref="RailEndMm"/> içeride ve en çok <see cref="RailPitchMm"/> arayla; kanal vidaları uçlardan
/// <see cref="DuctEndMm"/> ve en çok <see cref="DuctPitchMm"/> arayla; delik çapı M5 diş açma matkabı 4,2 mm.
/// </summary>
public sealed class PlateDrillSettings
{
    public double RailPitchMm { get; set; } = 150;
    public double RailEndMm { get; set; } = 20;
    public double DuctPitchMm { get; set; } = 300;
    public double DuctEndMm { get; set; } = 30;
    public double HoleMm { get; set; } = 4.2;
}
