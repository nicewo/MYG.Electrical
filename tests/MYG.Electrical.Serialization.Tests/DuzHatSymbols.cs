using System.Globalization;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>
/// "Düz hat sırlama" örnek projesinin kara kutu cihazları (EPLAN projesindeki gibi): VEICHI AC10 inverter,
/// VH210 PLC CPU, VH-0808ETN G/Ç modülleri, Entes multimetre, Delta DTC sıcaklık kontrol cihazı ve VEICHI HMI.
/// Hepsi "user.duzhat-" önekli kullanıcı sembolleridir; proje dosyasına gömülür.
/// </summary>
public static class DuzHatSymbols
{
    public const string Prefix = "user.duzhat-";
    public const string Drive = Prefix + "ac10";
    public const string Cpu = Prefix + "vh210";
    public const string Multimeter = Prefix + "emm04";
    public const string Dtc = Prefix + "dtc";
    public const string Hmi = Prefix + "hmi";

    public static string ModuleId(int n) => Prefix + "modul-" + n.ToString(CultureInfo.InvariantCulture);

    private const double PinCircle = 0.7;
    private const double PinText = 1.8;

    /// <summary>Modüllerin giriş (A1..A8) ve çıkış (B1..B8) işlevleri, EPLAN projesindeki yazılarla.</summary>
    public static readonly string[][] ModuleInputs =
    [
        ["GRUP 1\nFAN 1\nARIZA", "GRUP 1\nFAN 2\nARIZA", "GRUP 1\nFAN 3\nARIZA", "GRUP 1\nFAN 4\nARIZA", "GRUP 1\nFAN 5\nARIZA", "", "", ""],
        ["GRUP 2\nFAN 1\nARIZA", "GRUP 2\nFAN 2\nARIZA", "GRUP 2\nFAN 3\nARIZA", "GRUP 2\nFAN 4\nARIZA", "GRUP 2\nFAN 5\nARIZA", "", "", ""],
        ["ZİNCİR\nMOTORU\nARIZA", "TURNET 1\nMOTORU\nARIZA", "TURNET 2\nMOTORU\nARIZA", "KARIŞTIRICI\nMOTORU\nARIZA", "YEDEK 1\nMOTORU\nARIZA", "YEDEK 2\nMOTORU\nARIZA", "", ""],
        ["GRUP 1\nSSR\nON", "GRUP 2\nSSR\nON", "", "ÜRÜN VAR\n1\nSENSÖR", "ÜRÜN VAR\n2\nSENSÖR", "ÜRÜN VAR\n3\nSENSÖR", "", ""],
        ["YEDEK\nINPUT\n1", "YEDEK\nINPUT\n2", "YEDEK\nINPUT\n3", "YEDEK\nINPUT\n4", "YEDEK\nINPUT\n5", "YEDEK\nINPUT\n6", "YEDEK\nINPUT\n7", "YEDEK\nINPUT\n8"],
    ];

    public static readonly string[][] ModuleOutputs =
    [
        ["GRUP 1\nFAN 1\nRUN", "GRUP 1\nFAN 2\nRUN", "GRUP 1\nFAN 3\nRUN", "GRUP 1\nFAN 4\nRUN", "GRUP 1\nFAN 5\nRUN", "", "KARIŞTIRICI\nİLERİ\nRUN", "KARIŞTIRICI\nGERİ\nRUN"],
        ["GRUP 2\nFAN 1\nRUN", "GRUP 2\nFAN 2\nRUN", "GRUP 2\nFAN 3\nRUN", "GRUP 2\nFAN 4\nRUN", "GRUP 2\nFAN 5\nRUN", "", "YEDEK 1 İNV\nİLERİ\nRUN", "YEDEK 1 İNV\nGERİ\nRUN"],
        ["ZİNCİR M.\nİLERİ\nRUN", "ZİNCİR M.\nGERİ\nRUN", "TURNET 1\nİLERİ\nRUN", "TURNET 1\nGERİ\nRUN", "TURNET 2\nİLERİ\nRUN", "TURNET 2\nGERİ\nRUN", "YEDEK 2 İNV\nİLERİ\nRUN", "YEDEK 2 İNV\nGERİ\nRUN"],
        ["GRUP 1\nSSR MURR\nRUN", "GRUP 2\nSSR MURR\nRUN", "GRUP 1\nKONTAKTÖR\nRUN", "GRUP 2\nKONTAKTÖR\nRUN", "", "YIKAMA\nSU VALF\n1", "YIKAMA\nSU VALF\n2", ""],
        ["YEDEK\nRÖLE\n1", "YEDEK\nRÖLE\n2", "YEDEK\nRÖLE\n3", "YEDEK\nRÖLE\n4", "YEDEK\nRÖLE\n5", "YEDEK\nRÖLE\n6", "YEDEK\nRÖLE\n7", "YEDEK\nRÖLE\n8"],
    ];

    public static readonly string[] CpuInputs = ["PANO\nACİL\nSTOP", "SAHA 1\nACİL\nSTOP", "SAHA 2\nACİL\nSTOP", "SAHA 3\nACİL\nSTOP", "", "START\nBUTON", "STOP\nBUTON", ""];
    public static readonly string[] CpuOutputs = ["KULE\nKIRMIZI", "KULE\nSARI", "KULE\nYEŞİL", "KULE\nSİREN", "", "ARIZA\nRESET", "", "220 VAC\nBUZZER\nRÖLE"];

    /// <summary>CPU ve modüllerde giriş / çıkış pinlerinin x konumu (35 mm aralık, ilk kanal 35).</summary>
    public static double ChannelX(int i) => 35 + i * 35;

    /// <summary>Modülün giriş / çıkış adresleri: modül n için X{n}0..X{n}7 ve Y{n}0..Y{n}7 (EPLAN projesindeki gibi).</summary>
    public static string Address(int module, bool input, int channel) => $"{(input ? 'X' : 'Y')}{module}{channel}";

    public static List<SymbolDefinition> All()
    {
        var list = new List<SymbolDefinition> { AC10(), VH210(), Emm04(), DeltaDtc(), Vi20() };
        for (var i = 0; i < ModuleInputs.Length; i++)
        {
            list.Add(Module(i + 1));
        }
        return list;
    }

    private static SymbolDefinition Def(string id, string name, string category, string prefix, ReferencePosition position,
        List<SymbolPrimitive> prims, List<ConnectionPoint> pins, string description) => new()
        {
            Id = id,
            Name = name,
            Category = category,
            Description = description,
            ReferencePrefix = prefix,
            Role = SymbolRole.Standalone,
            ReferencePosition = position,
            Primitives = prims,
            ConnectionPoints = pins,
        };

    /// <summary>Kutu kenarındaki pin: kenarda küçük daire, adı kutunun içinde.</summary>
    private static ConnectionPoint Pin(string id, double x, double y, PinDirection d, PinFunction f = PinFunction.General, string? label = null)
    {
        var p = new ConnectionPoint(id, x, y, d, f);
        const double inset = 1.6;
        (p.LabelX, p.LabelY, p.LabelAlign) = d switch
        {
            PinDirection.Up => (x + 1, y + inset + PinText / 2, TextAlign.Left),
            PinDirection.Down => (x + 1, y - inset - PinText / 2, TextAlign.Left),
            PinDirection.Right => (x - inset, y, TextAlign.Right),
            _ => (x + inset, y, TextAlign.Left),
        };
        p.LabelHeight = PinText;
        _ = label;
        return p;
    }

    private static void Circles(List<SymbolPrimitive> prims, IEnumerable<ConnectionPoint> pins) =>
        prims.AddRange(pins.Select(p => new CirclePrimitive(p.X, p.Y, PinCircle)));

    private static TextPrimitive Txt(double x, double y, string text, double h, double rotation = 0, bool left = false) =>
        new(x, y, text, h) { Rotation = rotation, LeftAligned = left };

    /// <summary>VEICHI AC10 inverter: üstte R/L S T/N, altta U V W, sağda kumanda uçları; içinde dik "VEICHI AC10".</summary>
    private static SymbolDefinition AC10()
    {
        var pins = new List<ConnectionPoint>
        {
            Pin("R/L", 5, 0, PinDirection.Up, PinFunction.Power), Pin("S", 15, 0, PinDirection.Up, PinFunction.Power),
            Pin("T/N", 25, 0, PinDirection.Up, PinFunction.Power),
            Pin("U", 5, 85, PinDirection.Down, PinFunction.Power), Pin("V", 15, 85, PinDirection.Down, PinFunction.Power),
            Pin("W", 25, 85, PinDirection.Down, PinFunction.Power),
        };
        string[] right = ["TC", "TB", "TA", "", "Y", "24V", "GND", "10V", "AI", "AO", "A+", "B-", "X1", "X2", "X3", "X4"];
        for (var i = 0; i < right.Length; i++)
        {
            if (right[i].Length == 0)
            {
                continue;
            }
            var f = right[i] switch
            {
                "A+" or "B-" => PinFunction.Communication,
                "24V" => PinFunction.SupplyPositive,
                "GND" => PinFunction.SupplyNegative,
                _ => PinFunction.General,
            };
            pins.Add(Pin(right[i], 40, 5 + i * 5, PinDirection.Right, f));
        }
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, 40, 85), Txt(12, 42.5, "VEICHI AC10", 5, 270) };
        Circles(prims, pins);
        return Def(Drive, "VEICHI AC10 inverter", "Motor ve Sürücü/Düz Hat", "DRV", ReferencePosition.Left, prims, pins,
            "AC10-T/S2-R75G-B-E, 0,75 kW. TB: arıza rölesi, X1: çalış, X3: reset, A+/B-: RS485.");
    }

    /// <summary>VEICHI VH210-0808TN CPU: üstte besleme ve X0..X7, altta haberleşme ve Y0..Y7; kanal işlevleri içeride.</summary>
    private static SymbolDefinition VH210()
    {
        var pins = new List<ConnectionPoint>
        {
            Pin("A", 4, 0, PinDirection.Up, PinFunction.Communication), Pin("B", 12, 0, PinDirection.Up, PinFunction.Communication),
            Pin("+24V", 20, 0, PinDirection.Up, PinFunction.SupplyPositive), Pin("0V", 30, 0, PinDirection.Up, PinFunction.SupplyNegative),
            Pin("ETHERNET", 4, 50, PinDirection.Down, PinFunction.Communication),
            Pin("SS", ChannelX(8), 0, PinDirection.Up, PinFunction.SupplyNegative),
            Pin("COM", ChannelX(8), 50, PinDirection.Down, PinFunction.SupplyPositive),
        };
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, ChannelX(8) + 10, 50), Txt(-4, 25, "VEICHI VH210", 5, 270) };
        for (var i = 0; i < 8; i++)
        {
            var x = ChannelX(i);
            pins.Add(Pin("X" + i, x, 0, PinDirection.Up, PinFunction.Input));
            pins.Add(Pin("Y" + i, x, 50, PinDirection.Down, PinFunction.Output));
            prims.Add(Txt(x + 1, 9, CpuInputs[i], 2.5, left: true));
            prims.Add(Txt(x + 1, 37, CpuOutputs[i], 2.5, left: true));
        }
        Circles(prims, pins);
        return Def(Cpu, "VEICHI VH210 CPU", "PLC ve Otomasyon/Düz Hat", "CPU", ReferencePosition.Left, prims, pins,
            "VH210-0808TN: 8 giriş, 8 transistör çıkış, Ethernet, RS485.");
    }

    /// <summary>VH-0808ETN G/Ç modülü: üstte A1..A8 girişler ve A9 +24V, altta B1..B8 çıkışlar ve B9 COM.</summary>
    private static SymbolDefinition Module(int n)
    {
        var pins = new List<ConnectionPoint>
        {
            Pin("A9", ChannelX(8), 0, PinDirection.Up, PinFunction.SupplyPositive),
            Pin("B9", ChannelX(8), 50, PinDirection.Down, PinFunction.SupplyNegative),
        };
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, ChannelX(8) + 10, 50), Txt(-4, 25, "VEICHI 0808ETN", 5, 270),
            Txt(ChannelX(8) + 1.5, 4, "+24V", 1.8, left: true), Txt(ChannelX(8) + 1.5, 46, "COM", 1.8, left: true) };
        for (var i = 0; i < 8; i++)
        {
            var x = ChannelX(i);
            var a = Pin("A" + (i + 1), x, 0, PinDirection.Up, PinFunction.Input);
            a.Description = Address(n, input: true, i);
            var b = Pin("B" + (i + 1), x, 50, PinDirection.Down, PinFunction.Output);
            b.Description = Address(n, input: false, i);
            pins.Add(a);
            pins.Add(b);
            prims.Add(Txt(x + 1, 9, ModuleInputs[n - 1][i], 2.5, left: true));
            prims.Add(Txt(x + 1, 33, ModuleOutputs[n - 1][i], 2.5, left: true));
        }
        Circles(prims, pins);
        return Def(ModuleId(n), $"VH-0808ETN modül {n}", "PLC ve Otomasyon/Düz Hat", "MDL", ReferencePosition.Left, prims, pins,
            "VEICHI VH-0808ETN: 8 giriş, 8 röle çıkış.");
    }

    /// <summary>Entes EMM-04CS multimetre: üstte ölçüm gerilimleri ve besleme, altta akım girişleri ve RS485.</summary>
    private static SymbolDefinition Emm04()
    {
        string[] top = ["N", "V3", "V2", "V1", "A1", "A2"];
        string[] bottom = ["K1", "L1", "K2", "L2", "K3", "L3", "B(-)", "A(+)"];
        var pins = new List<ConnectionPoint>();
        for (var i = 0; i < top.Length; i++)
        {
            var f = top[i] switch { "N" => PinFunction.Neutral, "A1" or "A2" => PinFunction.General, _ => PinFunction.Power };
            pins.Add(Pin(top[i], 5 + i * 10, 0, PinDirection.Up, f));
        }
        for (var i = 0; i < bottom.Length; i++)
        {
            pins.Add(Pin(bottom[i], 5 + i * 10, 25, PinDirection.Down, i >= 6 ? PinFunction.Communication : PinFunction.General));
        }
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, 80, 25), Txt(40, 11, "ENTES\nMULTIMETER", 3.5) };
        Circles(prims, pins);
        return Def(Multimeter, "Entes EMM-04CS multimetre", "Ölçüm/Düz Hat", "MMT", ReferencePosition.Left, prims, pins,
            "Üç faz gerilim, akım (K/L), RS485 Modbus.");
    }

    /// <summary>Delta DTC sıcaklık kontrol cihazı: sağda 1..9 (1-2 termokupl, 8 alarm çıkışı), altta 0V 24V − +.</summary>
    private static SymbolDefinition DeltaDtc()
    {
        var pins = new List<ConnectionPoint>();
        for (var i = 1; i <= 9; i++)
        {
            pins.Add(Pin(i.ToString(CultureInfo.InvariantCulture), 25, i * 7, PinDirection.Right, i == 8 ? PinFunction.Output : PinFunction.General));
        }
        pins.Add(Pin("0V", 3, 70, PinDirection.Down, PinFunction.SupplyNegative));
        pins.Add(Pin("24V", 9, 70, PinDirection.Down, PinFunction.SupplyPositive));
        pins.Add(Pin("-", 15, 70, PinDirection.Down, PinFunction.Communication));
        pins.Add(Pin("+", 21, 70, PinDirection.Down, PinFunction.Communication));
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, 25, 70), Txt(9, 35, "DELTA DTC", 5, 270) };
        Circles(prims, pins);
        return Def(Dtc, "Delta DTC sıcaklık kontrol", "Ölçüm/Düz Hat", "DTC", ReferencePosition.Left, prims, pins,
            "DTC1000V / DTC2000V: J tipi termokupl girişi, alarm çıkışı, RS485.");
    }

    /// <summary>VEICHI VI20-101S-FE HMI: alt kenarda besleme, RS485 ve Ethernet.</summary>
    private static SymbolDefinition Vi20()
    {
        var pins = new List<ConnectionPoint>
        {
            Pin("-", 10, 60, PinDirection.Down, PinFunction.SupplyNegative), Pin("+", 20, 60, PinDirection.Down, PinFunction.SupplyPositive),
            Pin("A+", 80, 60, PinDirection.Down, PinFunction.Communication), Pin("B-", 90, 60, PinDirection.Down, PinFunction.Communication),
            Pin("ETHERNET", 120, 60, PinDirection.Down, PinFunction.Communication),
        };
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, 140, 60), Txt(70, 25, "VEICHI VI20 HMI", 5) };
        Circles(prims, pins);
        return Def(Hmi, "VEICHI VI20 HMI", "PLC ve Otomasyon/Düz Hat", "HMI", ReferencePosition.Left, prims, pins,
            "VI20-101S-FE 10\" operatör paneli: 24 VDC, RS485 (COM1/COM2), Ethernet.");
    }
}
