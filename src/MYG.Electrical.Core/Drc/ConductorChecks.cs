using System.Globalization;
using System.Text.RegularExpressions;
using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Drc;

/// <summary>
/// Kesit denetimi (EN 60204-1 12.4 / IEC 60364-4-43: koruma anma akımı In ≤ iletkenin akım taşıma kapasitesi Iz).
/// Iz: EN 60204-1 Tablo 6, PVC yalıtımlı bakır, 40 °C ortam, B2 döşeme yöntemi (kanal içinde çok damarlı kablo / pano
/// içi kablo kanalı) — en kötü yaygın durum. Kesiti bilinmeyen teller denetlenmez; tablo dışı kesitler (≥ 35 mm²) atlanır.
/// Kurallar:
/// DRC-CS-01 sigorta (MCB) anma akımı &gt; bağlı telin Iz'si (uyarı);
/// DRC-CS-02 motor koruma ayarı (yoksa ayar aralığı üstü, bilgi) &gt; bağlı telin Iz'si;
/// DRC-CS-03 motor anma akımı &gt; motora bağlı telin Iz'si (uyarı);
/// DRC-CS-04 tel kesiti klemensin kesitinden büyük (uyarı).
/// </summary>
public static partial class ConductorChecks
{
    /// <summary>Iz (A) — EN 60204-1 Tablo 6, B2, 40 °C, PVC/Cu, üç fazlı devre.</summary>
    public static readonly IReadOnlyDictionary<double, double> CapacityB2 = new Dictionary<double, double>
    {
        [0.75] = 8.5, [1] = 10.1, [1.5] = 13.1, [2.5] = 17.4, [4] = 23, [6] = 30, [10] = 40, [16] = 54, [25] = 70,
    };

    public const string Basis = "EN 60204-1 Tablo 6, B2 (kanal içi), 40 °C, PVC/Cu";

    /// <summary>"1,5 mm²", "2.5mm2", "4" → mm²; okunamazsa null.</summary>
    public static double? ParseSection(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        var m = Number().Match(text.Replace(',', '.'));
        return m.Success && double.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;
    }

    /// <summary>"16A" → 16; "9-14A" → (9, 14) için üst değer; "4-6,3 A" → 6.3. <paramref name="low"/> aralığın alt ucu.</summary>
    public static double? ParseCurrent(string? text, out double? low)
    {
        low = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        var values = Number().Matches(text.Replace(',', '.'))
            .Select(m => double.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0)
            .Where(v => v > 0).ToList();
        if (values.Count == 0)
        {
            return null;
        }
        low = values.Min();
        return values.Max();
    }

    [GeneratedRegex(@"\d+(\.\d+)?")]
    private static partial Regex Number();

    /// <summary>Kesitin Iz'si (tablo değeri tam eşleşir); tabloda yoksa null.</summary>
    public static double? Capacity(double section) =>
        CapacityB2.FirstOrDefault(kv => Math.Abs(kv.Key - section) < 0.01) is { Value: > 0 } hit ? hit.Value : null;

    private static string Mm(double v) => v.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR"));

    private static string A(double v) => v.ToString("0.#", CultureInfo.GetCultureInfo("tr-TR"));

    internal static void Run(ProjectDocument doc, ProjectNetwork network, List<DrcFinding> f)
    {
        var cores = CableCores.ByWire(doc, network);

        // Tel → kesit (tel verisi, yoksa geçtiği kablonun kesiti)
        double? SectionOf(Page page, WireConnection w) =>
            ParseSection(page.FindWireData(w.From, w.To)?.CrossSection) ?? (cores.TryGetValue(w, out var core) ? ParseSection(core.Cable.CrossSection) : null);

        foreach (var record in doc.Devices)
        {
            var category = record.Category ?? string.Empty;
            record.Properties.TryGetValue("Anma akımı", out var rated);
            record.Properties.TryGetValue("Ayar", out var setting);
            record.Properties.TryGetValue("Ayar aralığı", out var range);
            record.Properties.TryGetValue("Akım", out var motorCurrent);
            record.Properties.TryGetValue("Kesit", out var terminalSection);

            string? code = null;
            double? limit = null;
            var severity = DrcSeverity.Warning;
            string what = "";
            if (category.Contains("Otomatik sigorta", StringComparison.OrdinalIgnoreCase) && ParseCurrent(rated, out _) is { } inMcb)
            {
                (code, limit, what) = ("DRC-CS-01", inMcb, $"sigorta {A(inMcb)} A");
            }
            else if (category.Contains("Motor koruma", StringComparison.OrdinalIgnoreCase))
            {
                if (ParseCurrent(setting, out _) is { } set)
                {
                    (code, limit, what) = ("DRC-CS-02", set, $"motor koruma ayarı {A(set)} A");
                }
                else if (ParseCurrent(range, out _) is { } max)
                {
                    (code, limit, what, severity) = ("DRC-CS-02", max, $"motor koruma ayar aralığı üstü {A(max)} A (gerçek ayarı 'Ayar' özelliğine yazın)", DrcSeverity.Info);
                }
            }
            else if (category.Contains("Motorlar", StringComparison.OrdinalIgnoreCase) && ParseCurrent(motorCurrent, out _) is { } im)
            {
                (code, limit, what) = ("DRC-CS-03", im, $"motor anma akımı {A(im)} A");
            }

            foreach (var (page, placement) in DeviceRegistry.Placements(doc, record.Reference))
            {
                if (!network.Wires.TryGetValue(page, out var wires))
                {
                    continue;
                }
                var attached = wires.Where(w => w.From.OwnerId == placement.Id || w.To.OwnerId == placement.Id).ToList();

                if (code is not null && limit is { } current)
                {
                    // En ince bağlı tel belirleyici
                    var weakest = attached.Select(w => (Wire: w, Section: SectionOf(page, w)))
                        .Where(x => x.Section is { } s && Capacity(s) is not null)
                        .OrderBy(x => Capacity(x.Section!.Value))
                        .FirstOrDefault();
                    if (weakest.Section is { } section && Capacity(section) is { } iz && current > iz)
                    {
                        f.Add(new(severity, code,
                            $"{record.Reference}: {what} > {Mm(section)} mm² telin taşıma kapasitesi {A(iz)} A ({Basis}). Kesiti büyütün ya da korumayı küçültün.",
                            page, [placement.Id], network.LocationOf(page, placement.X).ToString()));
                    }
                }

                if (ParseSection(terminalSection) is { } max && TerminalStrips.IsTerminal(placement))
                {
                    var thick = attached.Select(w => SectionOf(page, w)).Where(s => s > max + 0.01).Max();
                    if (thick is { } t)
                    {
                        f.Add(new(DrcSeverity.Warning, "DRC-CS-04",
                            $"{record.Reference}: {Mm(t)} mm² tel {Mm(max)} mm² klemense bağlanmış; daha büyük klemens seçin.",
                            page, [placement.Id], network.LocationOf(page, placement.X).ToString()));
                    }
                }
            }
        }
    }
}
