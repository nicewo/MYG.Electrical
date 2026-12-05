namespace MYG.Electrical.Core.Pages;

/// <summary>Antet alanı anahtarları ve değer çözümleme.</summary>
public static class TitleBlockFields
{
    public const string Company = "company";
    public const string Project = "project";
    public const string Machine = "machine";
    public const string ProjectNumber = "projectNumber";
    public const string Customer = "customer";
    public const string PreparedBy = "preparedBy";
    public const string CheckedBy = "checkedBy";
    public const string Date = "date";
    public const string Revision = "revision";
    public const string PageTitle = "pageTitle";
    public const string Description = "description";
    public const string Brand = "brand";
    public const string InstallationSite = "installationSite";
    public const string ProjectManager = "projectManager";
    public const string CreatedDate = "createdDate";
    public const string ModifiedDate = "modifiedDate";
    public const string Abbreviation = "abbreviation";
    public const string CompanyAddress = "companyAddress";
    public const string CompanyPhone = "companyPhone";
    public const string DocumentNumber = "documentNumber";
    public const string Origin = "origin";

    /// <summary>"=" tesis / fonksiyon yapı tanımı (sayfada farklı verilebilir).</summary>
    public const string Plant = "plant";

    /// <summary>"+" yer yapı tanımı (sayfada farklı verilebilir).</summary>
    public const string Location = "location";

    /// <summary>Kapak başlığı: makine adı, yoksa proje adı.</summary>
    public const string Title = "title";
    public const string PageCount = "pageCount";
    public const string Logo = "logo";

    /// <summary>Proje bilgisinde düz metin olarak tutulan alanlar: anahtar, etiket, okuma, yazma.</summary>
    private static readonly (string Key, string Label, Func<ProjectInfo, string> Get, Action<ProjectInfo, string> Set)[] InfoFields =
    [
        (Company, "Firma", i => i.Company, (i, v) => i.Company = v),
        (Project, "Proje adı", i => i.Name, (i, v) => i.Name = v),
        (Machine, "Makine adı", i => i.MachineName, (i, v) => i.MachineName = v),
        (Description, "Proje açıklaması", i => i.Description, (i, v) => i.Description = v),
        (ProjectNumber, "Proje No", i => i.ProjectNumber, (i, v) => i.ProjectNumber = v),
        (Customer, "Müşteri", i => i.Customer, (i, v) => i.Customer = v),
        (Brand, "Marka", i => i.Brand, (i, v) => i.Brand = v),
        (InstallationSite, "Kurulum yeri", i => i.InstallationSite, (i, v) => i.InstallationSite = v),
        (ProjectManager, "Proje sorumlusu", i => i.ProjectManager, (i, v) => i.ProjectManager = v),
        (PreparedBy, "Düzenleyen", i => i.PreparedBy, (i, v) => i.PreparedBy = v),
        (CheckedBy, "Kontrol eden", i => i.CheckedBy, (i, v) => i.CheckedBy = v),
        (Date, "Tarih", i => i.Date, (i, v) => i.Date = v),
        (CreatedDate, "Oluşturuldu", i => i.CreatedDate, (i, v) => i.CreatedDate = v),
        (ModifiedDate, "Düzenlenme tarihi", i => i.ModifiedDate, (i, v) => i.ModifiedDate = v),
        (Revision, "Revizyon", i => i.Revision, (i, v) => i.Revision = v),
        (Abbreviation, "Kısaltma", i => i.Abbreviation, (i, v) => i.Abbreviation = v),
        (CompanyAddress, "Firma adresi", i => i.CompanyAddress, (i, v) => i.CompanyAddress = v),
        (CompanyPhone, "Firma telefonu", i => i.CompanyPhone, (i, v) => i.CompanyPhone = v),
        (DocumentNumber, "Belge no", i => i.DocumentNumber, (i, v) => i.DocumentNumber = v),
        (Origin, "Orijin", i => i.Origin, (i, v) => i.Origin = v),
        (Plant, "= Tesis", i => i.Plant, (i, v) => i.Plant = v),
        (Location, "+ Yer", i => i.Location, (i, v) => i.Location = v),
    ];

    /// <summary>Bilgi alanı olarak yerleştirilebilen alanlar (kapak tasarımı, "Bilgi alanı ekle").</summary>
    public static readonly IReadOnlyList<(string Key, string Label)> Placeable =
    [
        (Logo, "Logo"),
        (Title, "Başlık (makine, yoksa proje)"),
        .. InfoFields.Select(f => (f.Key, f.Label)),
        (PageCount, "Sayfa sayısı"),
        (PageTitle, "Sayfa başlığı"),
    ];

    public static string LabelOf(string key) => Placeable.FirstOrDefault(f => f.Key == key).Label ?? key;

    /// <summary>Bilgi alanının değeri (logo için dosya yolu).</summary>
    public static string ResolveField(ProjectDocument doc, Page? page, string key) => key switch
    {
        Title => string.IsNullOrWhiteSpace(doc.Project.MachineName) ? doc.Project.Name : doc.Project.MachineName,
        PageCount => doc.Pages.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
        Logo => doc.Project.LogoPath,
        _ => page is null ? Resolve(doc.Project, new Page(), key) : Resolve(doc.Project, page, key),
    };

    /// <summary>Sayfa bazında değiştirilebilen antet alanları (sayfa özelliklerinde).</summary>
    public static readonly IReadOnlyList<(string Key, string Label)> All =
    [
        (Company, "Firma"),
        (Project, "Proje"),
        (Machine, "Makine"),
        (Description, "Proje açıklaması"),
        (ProjectNumber, "Proje No"),
        (Customer, "Müşteri"),
        (PreparedBy, "Düzenleyen"),
        (CheckedBy, "Kontrol"),
        (Date, "Tarih"),
        (Revision, "Rev."),
        (Plant, "= Tesis"),
        (Location, "+ Yer"),
        (PageTitle, "Sayfa Başlığı"),
    ];

    /// <summary>Sayfaya özel değer varsa onu, yoksa proje değerini döndürür.</summary>
    public static string Resolve(ProjectInfo info, Page page, string key)
    {
        if (page.TitleBlock.TryGetValue(key, out var overridden) && !string.IsNullOrWhiteSpace(overridden))
        {
            return overridden;
        }
        return Raw(info, page, key);
    }

    /// <summary>
    /// Bilgi alanına yazılan değeri projeye işler (yerinde düzenleme). Sayfa başlığı sayfanın adına, kapak başlığı
    /// makine adına yazılır. Sayfa sayısı ve logo yazılamaz: false.
    /// </summary>
    public static bool TryAssign(ProjectInfo info, Page? page, string key, string value)
    {
        if (key == Title)
        {
            info.MachineName = value;
            return true;
        }
        if (key == PageTitle)
        {
            if (page is null)
            {
                return false;
            }
            page.Name = value;
            return true;
        }
        foreach (var f in InfoFields)
        {
            if (f.Key == key)
            {
                f.Set(info, value);
                return true;
            }
        }
        return false;
    }

    /// <summary>Alanın kayıtlı ham değeri (yedeğe düşmeden): yerinde düzenlemenin geri alınması için.</summary>
    public static string Raw(ProjectInfo info, Page? page, string key)
    {
        if (key == Title)
        {
            return info.MachineName;
        }
        if (key == PageTitle)
        {
            return page?.Name ?? string.Empty;
        }
        foreach (var f in InfoFields)
        {
            if (f.Key == key)
            {
                return f.Get(info);
            }
        }
        return string.Empty;
    }
}
