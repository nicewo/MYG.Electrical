using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Reports;

namespace MYG.Electrical.Core.Plc;

/// <summary>PLC / modül / sürücü kutusunun bir giriş ya da çıkış kanalı (pin) ve şemadaki işlev yazısı.</summary>
public sealed record PlcChannel(Page Page, DeviceObject Device, string PinId, string Address, PinFunction Function, string Text)
{
    public bool IsInput => Function == PinFunction.Input;
}

/// <summary>Satır satır kanal yazısı ataması (panodan yapıştırma sonucu).</summary>
public sealed record ChannelAssignment(PlcChannel Channel, string Text);

/// <summary>
/// Kanal tablosu: projedeki G/Ç kanallarını listeler, Excel'den yapıştırılan sinyal listesini kanallara dağıtır,
/// PLC yazılımına aktarılacak etiket (sembol) tablolarını üretir.
/// </summary>
public static partial class PlcChannels
{
    /// <summary>Kanal tablosunda görünmesi için en az bu kadar giriş/çıkış pini (sensör, buton gibi tekil cihazlar dışarıda).</summary>
    public const int MinChannels = 4;

    /// <summary>TIA Portal etiket tablosu sayfa adı ve sütunları (PLC tags dışa aktarımının aynısı).</summary>
    public const string TiaSheet = "PLC Tags";

    public static readonly IReadOnlyList<string> TiaHeaders =
        ["Name", "Path", "Data Type", "Logical Address", "Comment", "Hmi Visible", "Hmi Accessible", "Hmi Writeable", "Typeobject ID", "Version ID"];

    /// <summary>Cihaz kanal tablosuna girer mi: PLC/modül sembolü ya da en az <see cref="MinChannels"/> G/Ç pini olan kutu (sürücü dahil).</summary>
    public static bool HasChannels(DeviceObject d) =>
        d.SymbolId.StartsWith("iec.plc.", StringComparison.Ordinal) && d.ConnectionPoints.Any(IsIo)
        || d.ConnectionPoints.Count(IsIo) >= MinChannels;

    private static bool IsIo(ConnectionPoint c) => c.Function is PinFunction.Input or PinFunction.Output;

    /// <summary>Tek cihazın kanalları, semboldeki pin sırasıyla (girişler sonra çıkışlar değil, çizildiği gibi).</summary>
    public static IReadOnlyList<PlcChannel> Of(Page page, DeviceObject d) =>
        d.ConnectionPoints.Where(IsIo).Select(c => new PlcChannel(page, d, c.Id, d.PinLabel(c.Id), c.Function, d.PinText(c.Id))).ToList();

    /// <summary>Projedeki bütün kanallar: cihaz etiketine (doğal sıra), sonra sayfa ve konuma göre.</summary>
    public static IReadOnlyList<PlcChannel> All(ProjectDocument doc) =>
        doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>().Where(HasChannels).Select(d => (Page: p, Device: d)))
            .OrderBy(x => x.Device.Reference, NaturalComparer.Instance)
            .ThenBy(x => doc.Pages.IndexOf(x.Page))
            .ThenBy(x => x.Device.X)
            .SelectMany(x => Of(x.Page, x.Device))
            .ToList();

    /// <summary>
    /// Panodan (Excel, Word, not defteri) yapıştırılan metni kanallara dağıtır.
    /// Satırın ilk hücresi listedeki bir adrese (X0.0, I0.1, %Q0.3, Y5...) uyuyorsa o kanala yazılır ve sonraki
    /// adressiz satırlar oradan devam eder; uymuyorsa satırlar <paramref name="start"/> kanalından itibaren sırayla
    /// dağıtılır. Sekmeyle ayrılmış birden çok hücrede adresten sonraki ilk dolu hücre işlev kabul edilir
    /// ("X0.0 | Acil stop | -S1" gibi). Siemens Almanca adresleri (E0.0 / A0.0) I/Q kanalına eşlenir.
    /// Boş satır kanalı boşaltmaz, atlanır; "-" yazısı kanalı boşaltır.
    /// </summary>
    public static IReadOnlyList<ChannelAssignment> Distribute(string text, IReadOnlyList<PlcChannel> channels, int start = 0)
    {
        var result = new List<ChannelAssignment>();
        if (channels.Count == 0 || string.IsNullOrWhiteSpace(text))
        {
            return result;
        }
        var byAddress = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < channels.Count; i++)
        {
            byAddress.TryAdd(MatchKey(channels[i].Address), i);
        }
        var next = Math.Clamp(start, 0, channels.Count - 1);
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        // Excel'in sondaki boş satırı
        var count = lines.Length;
        while (count > 0 && lines[count - 1].Trim().Length == 0)
        {
            count--;
        }
        for (var l = 0; l < count; l++)
        {
            var cells = lines[l].Split('\t').Select(c => c.Trim()).ToList();
            if (cells.All(c => c.Length == 0))
            {
                next++;
                continue;
            }
            var index = next;
            var first = cells.FindIndex(c => c.Length > 0);
            if (byAddress.TryGetValue(MatchKey(cells[first]), out var at))
            {
                index = at;
                cells.RemoveAt(first);
            }
            if (index >= channels.Count)
            {
                break;
            }
            var value = cells.FirstOrDefault(c => c.Length > 0) ?? string.Empty;
            if (value.Length > 0)
            {
                result.Add(new ChannelAssignment(channels[index], value == "-" ? string.Empty : value));
            }
            next = index + 1;
        }
        // Aynı kanala iki satır düşerse sonuncusu geçerli
        return result.GroupBy(a => (a.Channel.Device.Id, a.Channel.PinId)).Select(g => g.Last()).ToList();
    }

    /// <summary>Eşleştirme anahtarı: Siemens adresi I/Q biçiminde (E0.5 → I0.5), diğerleri sade.</summary>
    private static string MatchKey(string address) => SiemensBitAddress(address)?.TrimStart('%') ?? NormalizeAddress(address);

    /// <summary>"%I0.0", "i0.0 ", "X 0.0" → "I0.0" / "X0.0" (karşılaştırma için).</summary>
    public static string NormalizeAddress(string address) =>
        address.Replace(" ", string.Empty, StringComparison.Ordinal).TrimStart('%').ToUpperInvariant();

    /// <summary>Siemens bit adresi: I0.0, Q1.7, %I0.0 → "%I0.0"; değilse null (Delta X0.0, VEICHI X0 TIA'ya gitmez).</summary>
    public static string? SiemensBitAddress(string address)
    {
        var a = NormalizeAddress(address);
        // Almanca adresler (E/A) da kabul: E0.0 → %I0.0, A0.0 → %Q0.0
        var m = SiemensBit().Match(a);
        if (!m.Success)
        {
            return null;
        }
        var area = m.Groups[1].Value switch { "E" => "I", "A" => "Q", var x => x };
        return $"%{area}{m.Groups[2].Value}.{m.Groups[3].Value}";
    }

    [GeneratedRegex(@"^([IQEA])(\d{1,5})\.([0-7])$")]
    private static partial Regex SiemensBit();

    /// <summary>
    /// İşlev yazısından PLC etiket adı: Türkçe karakterler sadeleşir, harf/rakam dışı "_" olur, rakamla
    /// başlıyorsa adres öne eklenir ("1. kat lamba" → "X0_1_kat_lamba"). En çok 40 karakter.
    /// </summary>
    public static string TagName(string text, string address)
    {
        var flat = Flatten(text.Replace('|', ' ').Replace('\n', ' '));
        var sb = new StringBuilder(flat.Length);
        foreach (var ch in flat)
        {
            var ok = ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9';
            if (ok)
            {
                sb.Append(ch);
            }
            else if (sb.Length > 0 && sb[^1] != '_')
            {
                sb.Append('_');
            }
        }
        var name = sb.ToString().Trim('_');
        var addr = new string(NormalizeAddress(address).Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        if (name.Length == 0)
        {
            return addr.Length > 0 ? addr : "Kanal";
        }
        if (char.IsDigit(name[0]))
        {
            name = $"{addr}_{name}";
        }
        return name.Length > 40 ? name[..40].TrimEnd('_') : name;
    }

    private static string Flatten(string s)
    {
        s = s.Replace('ı', 'i').Replace('İ', 'I');
        var decomposed = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Adların tekilliği: aynı ad ikinci kez geçerse _2, _3 eki.</summary>
    private static Func<string, string> UniqueNames()
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return name =>
        {
            var n = name;
            for (var i = 2; !used.Add(n); i++)
            {
                n = $"{name}_{i}";
            }
            return n;
        };
    }

    /// <summary>
    /// TIA Portal "PLC Tags" tablosu (PLC etiketleri → İçe aktar, .xlsx). Yalnız yazısı olan ve Siemens bit adresli
    /// kanallar alınır; <paramref name="skipped"/> atlananların sayısı (Delta/VEICHI adresi ya da analog).
    /// </summary>
    public static ReportTable TiaTagTable(IEnumerable<PlcChannel> channels, out int skipped, string tagTable = "Default tag table")
    {
        skipped = 0;
        var unique = UniqueNames();
        var rows = new List<IReadOnlyList<string>>();
        foreach (var c in channels.Where(c => c.Text.Length > 0))
        {
            if (SiemensBitAddress(c.Address) is not { } address)
            {
                skipped++;
                continue;
            }
            rows.Add([unique(TagName(c.Text, c.Address)), tagTable, "Bool", address, OneLine(c.Text), "True", "True", "True", "", ""]);
        }
        return new ReportTable(TiaSheet, TiaHeaders, rows);
    }

    /// <summary>
    /// Genel sembol listesi (Delta ISPSoft, VEICHI, HMI yazılımları için): Ad; Adres; Tip; Açıklama; Cihaz; Tür.
    /// Yazısı olmayan kanallar da listelenir (yedekler) — istenirse süzülür.
    /// </summary>
    public static ReportTable SymbolList(IEnumerable<PlcChannel> channels, bool onlyNamed = true)
    {
        var unique = UniqueNames();
        var rows = channels.Where(c => !onlyNamed || c.Text.Length > 0)
            .Select(c => (IReadOnlyList<string>)
            [
                c.Text.Length > 0 ? unique(TagName(c.Text, c.Address)) : string.Empty, NormalizeAddress(c.Address), "BOOL",
                OneLine(c.Text), c.Device.Reference, c.IsInput ? "Giriş" : "Çıkış",
            ])
            .ToList();
        return new ReportTable("Sembol listesi", ["Ad", "Adres", "Tip", "Açıklama", "Cihaz", "Tür"], rows);
    }

    /// <summary>Çok satırlı (| ya da Enter) işlev yazısını tek satıra indirir: "KULE | KIRMIZI" → "KULE KIRMIZI".</summary>
    public static string OneLine(string text) =>
        string.Join(' ', text.Split(['|', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>Kanalın bağlı olduğu saha cihazları ("-S1:14, -X2:5"), bağlı değilse boş.</summary>
    public static string ConnectedTo(ProjectDocument doc, ProjectNetwork network, PlcChannel c) =>
        ProjectReports.ConnectedTo(doc, network, new PinRef(c.Device.Id, c.PinId));

    /// <summary>Devreye alma test listesi sütunları (Excel ve PDF aynı).</summary>
    public static readonly IReadOnlyList<string> TestHeaders = ["Tamam", "Cihaz", "Adres", "Tür", "İşlev", "Bağlı", "Konum", "Test", "Not"];

    /// <summary>
    /// Devreye alma G/Ç test listesi: işlevi yazılı her kanal için bir satır, nasıl test edileceği yazılı. Giriş: sahadan
    /// sinyal ver, PLC LED'i / programda adres 1 olmalı. Çıkış: programdan zorla (force), bağlı cihaz çalışmalı.
    /// Yazısız ama şemada bağlı kanal da satır olur ("(işlev yazılmamış)"); ne yazısı ne bağlantısı olanlar cihaz başına
    /// <paramref name="spares"/> içinde yedek listesi olarak döner.
    /// </summary>
    public static ReportTable CommissioningList(ProjectDocument doc, ProjectNetwork network, out IReadOnlyList<(string Device, string Addresses)> spares, IEnumerable<PlcChannel>? channels = null)
    {
        var all = (channels ?? All(doc)).ToList();
        var rows = new List<IReadOnlyList<string>>();
        var spareList = new List<PlcChannel>();
        foreach (var c in all)
        {
            var connected = ConnectedTo(doc, network, c);
            if (c.Text.Trim().Length == 0 && connected.Length == 0)
            {
                spareList.Add(c);
                continue;
            }
            var addr = NormalizeAddress(c.Address);
            var test = c.IsInput
                ? $"Sinyali ver → {addr} LED / izleme = 1"
                : $"{addr} zorla → {(connected.Length > 0 ? connected.Split(',')[0].Trim() : "cihaz")} çalıştı";
            var text = c.Text.Trim().Length > 0 ? OneLine(c.Text) : "(işlev yazılmamış)";
            rows.Add(["", c.Device.Reference, addr, c.IsInput ? "Giriş" : "Çıkış", text, connected,
                LocationOf(network, c), test, ""]);
        }
        spares = spareList
            .GroupBy(c => c.Device.Reference)
            .Select(g => (g.Key, string.Join(", ", g.Select(c => NormalizeAddress(c.Address)))))
            .ToList();
        return new ReportTable("GÇ test listesi", TestHeaders, rows);
    }

    /// <summary>Kanal pininin sayfa/kolon konumu ("/5.3").</summary>
    public static string LocationOf(ProjectNetwork network, PlcChannel c)
    {
        var pin = c.Device.GetGlobalPins().FirstOrDefault(p => p.PinId == c.PinId);
        return network.LocationOf(c.Page, pin.PinId is null ? c.Device.X : pin.Position.X).ToString();
    }
}
