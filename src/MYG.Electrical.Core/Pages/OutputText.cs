using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Core.Pages;

/// <summary>Çizim ve rapor çıktılarının dili (programın menüleri Türkçe kalır).</summary>
public enum OutputLanguage
{
    Turkish,
    English,
}

/// <summary>
/// Çıktı metinleri: antet etiketleri, rapor başlıkları/sütunları ve raporlardaki sabit sözcükler (Giriş, yedek, Şema…)
/// projenin çıktı diline çevrilir. Kullanıcının yazdığı metinler (cihaz açıklaması, kanal işlevi, sayfa adı) çevrilmez.
/// İngilizce karşılıklar IEC/EPLAN İngilizce çıktılarında yaygın terimlerdir.
/// </summary>
public static class OutputText
{
    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        // Antet (EPLAN ve klasik)
        ["Değişiklik"] = "Modification", ["Tarih"] = "Date", ["İsim"] = "Name", ["Düzenleyen"] = "Drawn",
        ["Kontrol eden"] = "Checked", ["Kontrol"] = "Checked", ["Orijin"] = "Origin", ["Değiştirildi"] = "Modified",
        ["Şununla değiştirildi"] = "Replaced by", ["Sayfa"] = "Page", ["Firma"] = "Company", ["Proje"] = "Project",
        ["Makine"] = "Machine", ["Müşteri"] = "Customer", ["Proje No"] = "Project no.", ["Sayfa Başlığı"] = "Page title",
        ["Rev."] = "Rev.",

        // Rapor başlıkları
        ["Cihaz listesi"] = "Device list", ["Malzeme listesi"] = "Bill of materials", ["Klemens planı"] = "Terminal diagram",
        ["Kablo listesi"] = "Wire list", ["Kablo planı"] = "Cable diagram", ["Kablo etiketleri"] = "Wire markers",
        ["PLC G/Ç listesi"] = "PLC I/O list", ["İçindekiler"] = "Table of contents", ["GÇ test listesi"] = "I/O test list",
        ["Devreye alma G/Ç test listesi"] = "Commissioning I/O test list", ["Sembol listesi"] = "Symbol list",
        ["Pano malzeme listesi"] = "Panel bill of materials", ["Ray ve kanal kesim listesi"] = "Rail and duct cut list",
        ["Cihaz etiketleri"] = "Device labels", ["Klemens etiketleri"] = "Terminal labels",
        ["Pano kablo listesi (tahmini)"] = "Panel wire list (estimated)", ["Kapak delik planı"] = "Door drilling plan", ["Plaka delik planı"] = "Mounting plate drilling plan",
        ["Ait olduğu"] = "Belongs to", ["Çap (mm)"] = "Diameter (mm)", ["Ray"] = "Rail", ["bağlantı delikleri girilmemiş"] = "mounting holes missing",
        ["Şekil"] = "Shape", ["Ölçü (mm)"] = "Size (mm)", ["X (mm, soldan)"] = "X (mm, from left)", ["Y (mm, üstten)"] = "Y (mm, from top)",
        ["Yuvarlak"] = "Round", ["Dikdörtgen"] = "Rectangular", ["standart ölçü (katalogdan doğrulayın)"] = "standard size (verify in catalogue)",
        ["kesim ölçüsü girilmemiş"] = "cut-out size missing", ["Kanal doluluğu (tahmini)"] = "Duct fill (estimated)",

        // Sütunlar
        ["Etiket"] = "Tag", ["Açıklama"] = "Description", ["Kategori"] = "Category", ["Üretici"] = "Manufacturer",
        ["Model"] = "Model", ["Sipariş no"] = "Order no.", ["Yer"] = "Location", ["Teknik veri"] = "Technical data",
        ["Konumlar"] = "Positions", ["Sıra"] = "Item", ["Adet"] = "Qty", ["Etiketler"] = "Tags", ["Klemens"] = "Terminal",
        ["Uçlar"] = "Ends", ["Üst / iç hedef"] = "Upper / internal target", ["Alt / dış hedef"] = "Lower / external target",
        ["Potansiyel"] = "Potential", ["Kablo no"] = "Wire no.", ["Konum"] = "Position", ["Köprü"] = "Jumper",
        ["Kaynak"] = "Source", ["Hedef"] = "Target", ["Renk"] = "Colour", ["Kesit"] = "Cross-section",
        ["Kablo tipi"] = "Cable type", ["Kablo"] = "Cable", ["Tip"] = "Type", ["Damar x kesit"] = "Cores x section",
        ["Uzunluk (m)"] = "Length (m)", ["Nereden"] = "From", ["Nereye"] = "To", ["Damar"] = "Core", ["Uç"] = "End",
        ["Bağlı uç"] = "Connected to", ["Adres / uç"] = "Address / terminal", ["Tür"] = "Type", ["İşlev"] = "Function",
        ["Saha cihazı"] = "Field device", ["Sayfa adı"] = "Page name", ["Tamam"] = "OK", ["Cihaz"] = "Device",
        ["Adres"] = "Address", ["Bağlı"] = "Connected to", ["Test"] = "Test", ["Not"] = "Note", ["Ad"] = "Name",
        ["Montaj"] = "Mounting", ["Durum"] = "Status", ["Yeri"] = "Position", ["Üretici / model"] = "Manufacturer / model",
        ["Klemens şeridi"] = "Terminal strip", ["Klemens no"] = "Terminal no.", ["Kesit (mm²)"] = "Section (mm²)",
        ["Tahmini boy (mm)"] = "Est. length (mm)", ["Kaynak kanalı"] = "Source duct", ["Hedef kanalı"] = "Target duct",
        ["Kanal"] = "Duct", ["Kullanılan (mm²)"] = "Used (mm²)", ["Kapasite (mm²)"] = "Capacity (mm²)", ["Doluluk"] = "Fill",

        // Hücre sözcükleri
        ["Giriş"] = "Input", ["Çıkış"] = "Output", ["yedek"] = "spare", ["Şema"] = "Schematic", ["Kapak"] = "Cover",
        ["Pano yerleşimi"] = "Panel layout", ["Rapor"] = "Report", ["Bilgisi eksik"] = "Data missing",
        ["(işlev yazılmamış)"] = "(no function text)", ["Metre"] = "Metre",

        // Rapor sayfası ve kontrol listesi
        ["satır"] = "rows", ["Test eden"] = "Tested by", ["İmza"] = "Signature", ["Sonuç"] = "Result",
        ["Tümü tamam"] = "All OK", ["Eksik var (Not sütununa bakın)"] = "Open points (see Note column)",
        ["Yedek (boş) kanallar — kablo bağlı olmamalı:"] = "Spare channels — must not be wired:",
        ["kanal"] = "channels", ["Toplam"] = "Total",

        // Kablolama listesi
        ["Kablolama listesi"] = "Wiring list", ["Boy (mm)"] = "Length (mm)", ["Yüksük"] = "Ferrule", ["Demet"] = "Bundle",
        ["Plaka"] = "Plate", ["Kapak–plaka"] = "Door–plate", ["Ayrı panolar"] = "Separate panels", ["Yerleşmemiş"] = "Not placed",
    };

    public static OutputLanguage Of(ProjectDocument? doc) => doc?.Settings?.OutputLanguage ?? OutputLanguage.Turkish;

    /// <summary>Türkçe metnin çıktı dilindeki karşılığı (sözlükte yoksa olduğu gibi).</summary>
    public static string T(OutputLanguage lang, string turkish) =>
        lang == OutputLanguage.English && English.TryGetValue(turkish, out var en) ? en : turkish;

    public static string T(ProjectDocument? doc, string turkish) => T(Of(doc), turkish);

    /// <summary>Rapor hücresi: tam eşleşen sözcükler ve "Kablo 4G2,5", "3 kablo", "12.5 m", "Sinyali ver → …", "… zorla → … çalıştı".</summary>
    public static string Cell(OutputLanguage lang, string text)
    {
        if (lang != OutputLanguage.English || text.Length == 0)
        {
            return text;
        }
        if (English.TryGetValue(text, out var en))
        {
            return en;
        }
        if (text.StartsWith("Kablo ", StringComparison.Ordinal))
        {
            return "Cable " + text[6..];
        }
        if (text.EndsWith(" kablo", StringComparison.Ordinal))
        {
            return text[..^6] + " cables";
        }
        if (text.StartsWith("Sinyali ver → ", StringComparison.Ordinal))
        {
            return "Apply signal → " + text[14..].Replace("LED / izleme", "LED / watch", StringComparison.Ordinal);
        }
        if (text.Contains(" zorla → ", StringComparison.Ordinal))
        {
            return text.Replace(" zorla → ", " force → ", StringComparison.Ordinal).Replace(" çalıştı", " runs", StringComparison.Ordinal);
        }
        if (text.Contains(" etiketli cihaz", StringComparison.Ordinal))
        {
            return "Device " + text.Replace(" etiketli cihaz", "…", StringComparison.Ordinal);
        }
        return text;
    }

    /// <summary>Tablonun başlığı, sütunları ve sabit sözcükleri çıktı diline çevrilmiş kopyası.</summary>
    public static ReportTable Translate(ReportTable table, OutputLanguage lang) => lang == OutputLanguage.Turkish
        ? table
        : new ReportTable(T(lang, table.Title), table.Headers.Select(h => T(lang, h)).ToList(),
            table.Rows.Select(r => (IReadOnlyList<string>)r.Select(c => Cell(lang, c)).ToList()).ToList());

    public static ReportTable Translate(ReportTable table, ProjectDocument? doc) => Translate(table, Of(doc));
}
