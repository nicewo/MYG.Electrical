using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Cabinet;

/// <summary>
/// Ölçüsü girilmemiş cihazlar için sembol türünden tahmini ölçü (pano yerleşimi yine de çalışsın diye).
/// Kayıtta ölçü varsa o kullanılır; tahminler "doğrulanmadı" işaretlidir. Saha cihazları (motor, sensör...) panoya girmez.
/// </summary>
public static class FootprintEstimator
{
    private static readonly string[] FieldPrefixes =
        ["iec.motor", "iec.heater", "iec.thermocouple", "iec.sensor", "iec.limitswitch", "iec.valve", "iec.horn", "iec.light", "iec.fan", "iec.socket"];

    internal static string Key(ProjectDocument doc, DeviceRecord r)
    {
        var symbol = DeviceRegistry.Placements(doc, r.Reference).Select(p => p.Placement.SymbolId).FirstOrDefault() ?? string.Empty;
        return (symbol + " " + r.Category + " " + r.Description + " " + r.Model).ToLowerInvariant();
    }

    /// <summary>Saha cihazı mı (panoya yerleşmez: motor, sensör, valf, ısıtıcı...).</summary>
    public static bool IsFieldDevice(ProjectDocument doc, DeviceRecord r)
    {
        if (r.Footprint is { IsValid: true })
        {
            return false;
        }
        var symbol = DeviceRegistry.Placements(doc, r.Reference).Select(p => p.Placement.SymbolId).FirstOrDefault() ?? string.Empty;
        return FieldPrefixes.Any(p => symbol.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Kayıttaki ölçü, yoksa tahmini ölçü; saha cihazında null.</summary>
    public static Footprint? Resolve(ProjectDocument doc, DeviceRecord r)
    {
        if (r.Footprint is { IsValid: true } own)
        {
            return own;
        }
        return IsFieldDevice(doc, r) ? null : Estimate(Key(doc, r));
    }

    internal static Footprint Estimate(string key)
    {
        static Footprint F(double w, double h, double d, MountType m) => new() { Width = w, Height = h, Depth = d, Mount = m, Verify = true };
        bool Has(params string[] words) => words.Any(key.Contains);

        if (Has("hmi"))
        {
            return F(215, 161, 36, MountType.Door);
        }
        if (Has("pushbutton", "estop", "buton", "lamp", "ammeter", "voltmeter", "ampermetre", "voltmetre"))
        {
            return F(30, 30, 50, MountType.Door);
        }
        if (Has("dtc"))
        {
            return F(48, 48, 80, MountType.Door);
        }
        if (Has("terminal", "klemens"))
        {
            return F(6.2, 42, 45, MountType.DinRail);
        }
        if (Has("mcb", "sigorta", "rcd", "kaçak"))
        {
            var poles = Has("4p") ? 4 : Has("3p") ? 3 : Has("2p") ? 2 : 1;
            return F(18 * poles, 90, 76, MountType.DinRail);
        }
        if (Has("mpcb", "motor koruma"))
        {
            return F(45, 90, 80, MountType.DinRail);
        }
        if (Has("vfd", "sürücü", "surucu", "ac10", "ac300", "inverter"))
        {
            return F(150, 250, 180, MountType.Plate);
        }
        if (Has("trafo", "transformer", " ct "))
        {
            return F(60, 70, 50, MountType.Plate);
        }
        if (Has("psu", "güç kaynağı", "guc-kaynagi", "power supply"))
        {
            return F(60, 90, 100, MountType.DinRail);
        }
        if (Has("faz-role", "röle", "role", "relay"))
        {
            return F(22.5, 80, 65, MountType.DinRail);
        }
        if (Has("coil", "bobin", "kontaktör", "kontaktor", "contact"))
        {
            return F(45, 85, 85, MountType.DinRail);
        }
        if (Has("modul", "modül"))
        {
            return F(40, 100, 75, MountType.DinRail);
        }
        if (Has("plc"))
        {
            return F(90, 100, 75, MountType.DinRail);
        }
        if (Has("switch", "analizor", "analizör", "emm04", "meter", "sayaç"))
        {
            return F(72, 90, 65, MountType.DinRail);
        }
        return F(36, 90, 70, MountType.DinRail);
    }
}
