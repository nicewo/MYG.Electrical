using System.Text.Json;
using System.Text.Json.Serialization;

namespace MYG.Electrical.Core.Generation;

/// <summary>
/// Makine tarifi (yapay zekâdan veya elle yazılan JSON, <c>"format": "myg-makine/1"</c>): proje bilgileri, besleme,
/// PLC, motorlar, ısıtıcılar, giriş ve çıkış sinyalleri, HMI. <see cref="ProjectGenerator"/> bundan EPLAN düzeninde
/// proje çizer. Anahtarlar Türkçe (ASCII), değerler serbest metin.
/// </summary>
public sealed class MachineSpec
{
    public const string CurrentFormat = "myg-makine/1";

    public string Format { get; set; } = CurrentFormat;
    public SpecProject Proje { get; set; } = new();
    public SpecSupply Besleme { get; set; } = new();
    public SpecPlc Plc { get; set; } = new();
    public List<SpecMotor> Motorlar { get; set; } = [];
    public List<SpecHeater> Isiticilar { get; set; } = [];
    public List<SpecSignal> Girisler { get; set; } = [];
    public List<SpecSignal> Cikislar { get; set; } = [];
    public SpecPart? Hmi { get; set; }

    /// <summary>Varsayılan markalar, cihaz türüne göre (inverter, kontaktor, sigorta, motorKoruma, anaSalter, gucKaynagi, role, buton, lamba, sensor, ssr, valf, modul).</summary>
    public Dictionary<string, SpecPart> Markalar { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Metinden okur. Yapay zekânın cevabından kopyalanan metin olabilir: ```json bloğu ve öncesindeki/sonrasındaki
    /// açıklama atlanır (ilk '{' ile son '}' arası). Hatada null ve açıklama.
    /// </summary>
    public static MachineSpec? Parse(string text, out string? error)
    {
        error = null;
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            error = "Metinde JSON bulunamadı. Yapay zekânın verdiği { ... } bloğunu yapıştırın.";
            return null;
        }
        try
        {
            var spec = JsonSerializer.Deserialize<MachineSpec>(text[start..(end + 1)], JsonOptions);
            if (spec is null)
            {
                error = "JSON boş.";
                return null;
            }
            spec.Normalize();
            return spec;
        }
        catch (JsonException ex)
        {
            var where = ex.LineNumber is { } line ? $" (satır {line + 1}, sütun {ex.BytePositionInLine + 1})" : "";
            error = $"JSON okunamadı{where}: {ex.Message.Split(". Path:")[0]}";
            return null;
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>Boş listeler ve null alanlar (yapay zekâ "null" yazabilir) varsayılana çekilir.</summary>
    private void Normalize()
    {
        Proje ??= new();
        Besleme ??= new();
        Plc ??= new();
        Motorlar = (Motorlar ?? []).Where(m => m is not null).ToList();
        Isiticilar = (Isiticilar ?? []).Where(h => h is not null).ToList();
        Girisler = (Girisler ?? []).Where(s => s is not null).ToList();
        Cikislar = (Cikislar ?? []).Where(s => s is not null).ToList();
        Markalar = new Dictionary<string, SpecPart>(Markalar ?? [], StringComparer.OrdinalIgnoreCase);
        Besleme.GucKaynaklari = (Besleme.GucKaynaklari ?? []).Where(g => g is not null).ToList();
        foreach (var m in Motorlar)
        {
            m.Pinler = new Dictionary<string, string>(m.Pinler ?? [], StringComparer.OrdinalIgnoreCase);
        }
    }
}

/// <summary>Marka / model / sipariş no (cihaz etiketinin alt satırları).</summary>
public class SpecPart
{
    public string Marka { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SiparisNo { get; set; } = string.Empty;

    [JsonIgnore]
    public bool IsEmpty => string.IsNullOrWhiteSpace(Marka) && string.IsNullOrWhiteSpace(Model) && string.IsNullOrWhiteSpace(SiparisNo);
}

public sealed class SpecProject
{
    public string Ad { get; set; } = "Yeni Makine";
    public string Makine { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public string Musteri { get; set; } = string.Empty;
    public string Firma { get; set; } = string.Empty;
    public string ProjeNo { get; set; } = string.Empty;
    public string Hazirlayan { get; set; } = string.Empty;
    public string Tarih { get; set; } = string.Empty;
    public string Yer { get; set; } = string.Empty;

    /// <summary>"A3" (varsayılan) veya "A4".</summary>
    public string Kagit { get; set; } = "A3";
}

public sealed class SpecSupply
{
    public string Gerilim { get; set; } = "3x400V";
    public string AnaSalterAkim { get; set; } = string.Empty;
    public SpecPart? AnaSalter { get; set; }

    /// <summary>Faz sırası / faz kontrol rölesi (kontağı PLC girişine).</summary>
    public bool FazKontrol { get; set; }

    public string KumandaGerilimi { get; set; } = "24VDC";
    public string GucKaynagiAkim { get; set; } = string.Empty;
    public SpecPart? GucKaynagi { get; set; }

    /// <summary>
    /// Birden fazla güç kaynağı (24VDC, 12VDC...). Boşsa tek kaynak: <see cref="KumandaGerilimi"/> +
    /// <see cref="GucKaynagiAkim"/> (eski tarifler). <c>seriBaglanti</c> verilen kaynağın − ucu o kaynağın + ucuna
    /// bağlanır; üst uç toplam gerilimde tek potansiyel olarak çizilir (24V + 12V = +36VDC).
    /// </summary>
    public List<SpecPowerSupply> GucKaynaklari { get; set; } = [];
}

public sealed class SpecPowerSupply : SpecPart
{
    public string Ad { get; set; } = string.Empty;
    public string Gerilim { get; set; } = "24VDC";
    public string Akim { get; set; } = string.Empty;

    /// <summary>Seri bağlandığı kaynağın adı: bu kaynağın − ucu onun + ucuna bağlıdır.</summary>
    public string SeriBaglanti { get; set; } = string.Empty;
}

public sealed class SpecPlc : SpecPart
{
    /// <summary>"plc" (varsayılan) veya "kart" (özel kontrol kartı, ör. ESP32: modül eklenmez, kanallar pin adıyla).</summary>
    public string Tip { get; set; } = "plc";

    /// <summary>"word" (Delta AS: X0.0…X0.15), "sekizli" (Delta DVP: X0…X7, X10), "ondalik" (X0, X1…), "bayt" (Siemens I0.0…I0.7).</summary>
    public string AdresBicimi { get; set; } = "word";

    public string GirisBaslangic { get; set; } = string.Empty;
    public string CikisBaslangic { get; set; } = string.Empty;
    public int CpuGiris { get; set; } = 16;
    public int CpuCikis { get; set; } = 16;
    public int ModulGiris { get; set; } = 16;
    public int ModulCikis { get; set; } = 16;
    public SpecPart? Modul { get; set; }
}

public sealed class SpecMotor : SpecPart
{
    public string Ad { get; set; } = string.Empty;
    public string Guc { get; set; } = string.Empty;

    /// <summary>"inverter" (varsayılan), "direkt" (motor koruma şalteri + kontaktör) veya "dcRole" (DC motor, AÇ/KAPAT
    /// rölesiyle H-köprü çift yön).</summary>
    public string YolVerme { get; set; } = "inverter";

    /// <summary>DC motor gerilimi ("36VDC").</summary>
    public string Gerilim { get; set; } = string.Empty;

    /// <summary>DC motorun beslendiği güç kaynağının adı veya potansiyel ("+36VDC"). Boşsa gerilime göre bulunur.</summary>
    public string Besleme { get; set; } = string.Empty;

    /// <summary>DC: açık / kapalı limit girişlerini ekle.</summary>
    public bool Limitler { get; set; }

    /// <summary>DC: her limit bir güvenlik rölesi çeker; NC kontağı aynı yöndeki motor rölesinin bobinini keser.</summary>
    public bool LimitGuvenlikRolesi { get; set; }

    /// <summary>DC: AÇ ve KAPAT rölelerinin birbirinin bobin hattında NC kilitlemesi.</summary>
    public bool Kilitleme { get; set; } = true;

    /// <summary>DC: otomatik sinyallerin kart pinleri; anahtarlar "ac", "kapat", "acikLimit", "kapaliLimit".</summary>
    public Dictionary<string, string> Pinler { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>İleri / geri (inverterde ikinci çalış sinyali).</summary>
    public bool CiftYon { get; set; }

    public int Adet { get; set; } = 1;
}

public sealed class SpecHeater : SpecPart
{
    public string Ad { get; set; } = string.Empty;

    /// <summary>Gruptaki ısıtıcı sayısı (3 fazlı yıldız ısıtıcılar).</summary>
    public int Adet { get; set; } = 3;

    public string Guc { get; set; } = string.Empty;

    /// <summary>"ssr" (varsayılan) veya "kontaktor".</summary>
    public string Kontrol { get; set; } = "ssr";
}

public sealed class SpecSignal : SpecPart
{
    public string Ad { get; set; } = string.Empty;

    /// <summary>Giriş: buton, butonNc, acilStop, secici, anahtar, sensor, optik, kapasitif, limit, kapi, emniyetKapi, termostat, basinc, seviye, akis, genel.
    /// Çıkış: lamba, role, valf, korna, kontaktor, lambaRolesi (230VAC aydınlatma), genel. Her ikisinde "yedek": kanal ayrılır, cihaz çizilmez.</summary>
    public string Tip { get; set; } = "genel";

    /// <summary>Kart pin adı ("GPIO13"); verilirse sıradaki adres yerine kutuda bu ad görünür.</summary>
    public string Pin { get; set; } = string.Empty;

    public int Adet { get; set; } = 1;
}
