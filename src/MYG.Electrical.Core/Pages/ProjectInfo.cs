namespace MYG.Electrical.Core.Pages;

/// <summary>Proje ve kapak bilgileri.</summary>
public sealed class ProjectInfo
{
    public string Name { get; set; } = "Yeni Proje";
    public string Company { get; set; } = "MYG TECH";
    public string Revision { get; set; } = "A";
    public string MachineName { get; set; } = string.Empty;
    public string ProjectNumber { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
    public string PreparedBy { get; set; } = string.Empty;
    public string CheckedBy { get; set; } = string.Empty;
    public string Date { get; set; } = DateTime.Today.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Firma logosu dosya yolu (PNG/JPG). Boş olabilir.</summary>
    public string LogoPath { get; set; } = string.Empty;

    /// <summary>Proje açıklaması (antetin ortasındaki büyük yazı, kapakta "Proje açıklaması").</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Ana marka (kapakta "Marka", ör. VEICHI).</summary>
    public string Brand { get; set; } = string.Empty;

    public string InstallationSite { get; set; } = string.Empty;
    public string ProjectManager { get; set; } = string.Empty;

    /// <summary>Oluşturma tarihi; yeni projede bugün.</summary>
    public string CreatedDate { get; set; } = string.Empty;

    /// <summary>Son düzenlenme tarihi; kaydederken güncellenir.</summary>
    public string ModifiedDate { get; set; } = string.Empty;

    public string Abbreviation { get; set; } = string.Empty;

    /// <summary>Firma adresi (çok satır olabilir) ve telefonu — kapakta firmanın altında.</summary>
    public string CompanyAddress { get; set; } = string.Empty;
    public string CompanyPhone { get; set; } = string.Empty;

    /// <summary>Belge / form numarası (kapakta sağ üst, ör. F26_001).</summary>
    public string DocumentNumber { get; set; } = string.Empty;

    /// <summary>Antet "Orijin" alanı (projenin türetildiği proje/şablon).</summary>
    public string Origin { get; set; } = string.Empty;

    /// <summary>Yapı tanımları: "=" tesis/fonksiyon ve "+" yer (sayfa bazında da verilebilir).</summary>
    public string Plant { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;

    /// <summary>Revizyon tablosu (antette son üç değişiklik).</summary>
    public List<RevisionEntry> Revisions { get; set; } = [];
}

/// <summary>Antetteki revizyon tablosunun bir satırı.</summary>
public sealed class RevisionEntry
{
    public string Change { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
