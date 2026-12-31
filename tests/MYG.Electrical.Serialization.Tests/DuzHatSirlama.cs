using System.Globalization;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Symbols;
using static MYG.Electrical.Serialization.Tests.DuzHatSymbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>
/// Örnek proje "Düz hat sırlama": firmanın EPLAN'da çizdiği 19 sayfalık sırlama makinesi panosunun MYG Electrical
/// ile yeniden çizimi (EPLAN çerçeve/antet, EPLAN kapağı, siyah-beyaz çıktı). Sayfa sırası, cihaz tanımları,
/// üretici/sipariş kodları, PLC adresleri ve işlev metinleri özgün projeden; yerleşim 5 mm ızgaraya ve otomatik
/// kablolama kurallarına göre yeniden yapıldı. Kablolar sinyal adıyla adlandırılır (R, KMD, X10, M1-U1...); PLC
/// giriş kabloları BEYAZ, çıkış kabloları YEŞİL (proje kuralı), motor damarları KAHVE / SİYAH / GRİ / S-Y.
/// </summary>
public sealed class DuzHatSirlama
{
    public const string FileName = "DuzHatSirlama.myge";

    private const double InX = 30;
    private const double OutX = 385;

    public SymbolCatalog Catalog { get; }
    public EditorSession Session { get; }
    public ProjectDocument Doc => Session.Document;

    /// <param name="info">Proje bilgileri (örnek dosyada müşteri adı yazılmaz).</param>
    public DuzHatSirlama(ProjectInfo? info = null)
    {
        var doc = ProjectDocument.CreateNew("Düz Hat Sırlama", CoverTemplate.Eplan(PageFormat.A3), PageFormat.A3);
        doc.Project = info ?? SampleInfo();
        doc.Symbols = All();
        Catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        ProjectSymbols.Register(doc, Catalog);
        Session = new EditorSession(doc, Catalog);

        doc.Pages[0].Name = "KAPAK";
        Session.ActivePage = doc.Pages[1];
        doc.Pages[1].Name = "GİRİŞ GÜÇ";
        InputPower();
        Heating();
        DrivePage("İNVERTER", 1, [(1, 4, "GRUP 1 FAN 1"), (2, 5, "GRUP 1 FAN 2"), (3, 6, "GRUP 1 FAN 3")], "-XG1M", 1, 1, 0);
        DrivePage("İNVERTER 2", 1, [(4, 7, "GRUP 1 FAN 4"), (5, 8, "GRUP 1 FAN 5")], "-XG1M", 10, 1, 3);
        DrivePage("İNVERTER 3", 2, [(6, 10, "GRUP 2 FAN 1"), (7, 11, "GRUP 2 FAN 2"), (8, 12, "GRUP 2 FAN 3")], "-XG2M", 1, 2, 0);
        DrivePage("İNVERTER 4", 2, [(9, 13, "GRUP 2 FAN 4"), (10, 14, "GRUP 2 FAN 5")], "-XG2M", 10, 2, 3);
        TwoWayDrivePage("İNVERTER 5", [(11, 15, "ZİNCİR MOTORU", "X30", "Y30", "Y31"), (12, 16, "TURNET 1", "X31", "Y32", "Y33"),
            (13, 17, "TURNET 2", "X32", "Y34", "Y35")], 1);
        TwoWayDrivePage("İNVERTER 6", [(14, 18, "KARIŞTIRICI", "X33", "Y16", "Y17"), (15, 19, "YEDEK 1", "X34", "Y26", "Y27"),
            (16, 20, "YEDEK 2", "X35", "Y36", "Y37")], 10);
        CpuPage();
        ModulePage(1, inputs: [0, 1, 2, 3, 4], outputs: [0, 1, 2, 3, 4, 6, 7]);
        ModulePage(2, inputs: [0, 1, 2, 3, 4], outputs: [0, 1, 2, 3, 4, 6, 7]);
        ModulePage(3, inputs: [0, 1, 2, 3, 4, 5], outputs: [0, 1, 2, 3, 4, 5, 6, 7]);
        Module4Page();
        Module5Page();
        DtcPage();
        RelayOutputs();
        SpareRelayOutputs();
        HmiPage();

        Session.NumberWires(renumberAll: true);
        MotorWireColors();
        Session.ArrangeLabels(allPages: true);
        ProjectSymbols.Embed(doc, Catalog);
    }

    /// <summary>Repodaki örnek için proje bilgisi (müşteri ve kişi adları yazılmaz).</summary>
    public static ProjectInfo SampleInfo() => new()
    {
        Name = "DÜZ HAT SIRLAMA",
        Description = "DÜZ HAT SIRLAMA",
        MachineName = "DÜZ HAT SIRLAMA",
        Company = "DATA OTOMASYON ELEKTRİK SANAYİ VE TİCARET LTD. ŞTİ.",
        CompanyAddress = "OSB. MAH.\n43100    KÜTAHYA",
        Customer = "Porselen fabrikası",
        ProjectNumber = "AP_2026_09-23",
        Brand = "VEICHI",
        InstallationSite = "KÜTAHYA",
        PreparedBy = "MYG",
        Date = "25.09.2026",
        CreatedDate = "23.09.2026",
        ModifiedDate = "25.09.2026",
        DocumentNumber = "F26_001",
        Revision = string.Empty,
    };

    // ───────────── yardımcılar ─────────────

    private void NewPage(string name) => Session.ActivePage = Session.AddPage(PageType.Schematic, name);

    private DeviceObject Put(string symbolId, double x, double y, string reference, double rotation = 0, string description = "",
        Dictionary<string, string>? pins = null)
    {
        var def = Catalog.Find(symbolId) ?? throw new InvalidOperationException(symbolId);
        var d = def.CreateDevice(x, y, reference);
        d.Rotation = rotation;
        d.Description = description;
        Session.AddPlacements([d]);
        if (pins is not null)
        {
            d.PinDesignations = pins;
        }
        return d;
    }

    /// <summary>Cihaz kaydına üretici ve sipariş kodu (EPLAN etiketinde alt satırlar).</summary>
    private void Part(string reference, string maker, string order)
    {
        if (DeviceRegistry.Find(Doc, reference) is { } rec)
        {
            rec.Manufacturer = maker;
            rec.OrderNumber = order;
        }
    }

    private DeviceObject Terminal(string strip, string number, double x, double y, double rotation = 0)
    {
        var t = Put("iec.terminal", x, y, strip, rotation);
        t.TerminalNumber = number;
        return t;
    }

    /// <summary>Bağlantı noktası: kolları R/L/U/D harfleriyle (2 kol dirsek, 3 kol T, 4 kol çapraz).</summary>
    private void J(double x, double y, string arms)
    {
        var want = arms.Select(c => c switch
        {
            'R' => PinDirection.Right,
            'L' => PinDirection.Left,
            'U' => PinDirection.Up,
            _ => PinDirection.Down,
        }).ToHashSet();
        var shape = want.Count switch { 2 => JunctionShape.Angle, 3 => JunctionShape.Tee, _ => JunctionShape.Cross };
        foreach (var rotation in new[] { 0.0, 90, 180, 270 })
        {
            var j = new JunctionObject { X = x, Y = y, Shape = shape, Rotation = rotation };
            if (j.GetGlobalPins().Select(p => p.Direction).ToHashSet().SetEquals(want))
            {
                Session.AddObject(j, select: false);
                return;
            }
        }
        throw new InvalidOperationException($"Bağlantı noktası kurulamadı: {arms} ({x}, {y})");
    }

    private void Pot(string name, PotentialKind kind, double x, double y, string voltage = "") =>
        Session.AddObject(new PotentialObject { X = x, Y = y, Name = name, PotentialKind = kind, Voltage = voltage }, select: false);

    /// <summary>Sayfa bağlantısı; <paramref name="pin"/> bağlantı ucunun baktığı yön (kablonun geldiği yön).</summary>
    private void Link(string name, double x, double y, PinDirection pin)
    {
        foreach (var rotation in new[] { 0.0, 90, 180, 270 })
        {
            var link = new PageLinkObject { X = x, Y = y, Rotation = rotation, Name = name };
            if (link.Pin.Direction == pin)
            {
                Session.AddObject(link, select: false);
                return;
            }
        }
        throw new InvalidOperationException(name);
    }

    /// <summary>Sol kenardan gelen bara.</summary>
    private void In(string name, double y) => Link(name, InX, y, PinDirection.Right);

    /// <summary>Sağ kenarda sonraki sayfaya giden bara.</summary>
    private void Out(string name, double y) => Link(name, OutX, y, PinDirection.Left);

    /// <summary>Soldan gelip sağdan çıkan bara; verilen x'lerde aşağı (D) ya da yukarı (U) dal.</summary>
    private void Bar(string name, double y, params (double X, char Arm)[] taps)
    {
        In(name, y);
        foreach (var group in taps.GroupBy(t => t.X).OrderBy(g => g.Key))
        {
            J(group.Key, y, "LR" + new string(group.Select(t => t.Arm).Distinct().ToArray()));
        }
        Out(name, y);
    }

    /// <summary>Aşağı dallanan yatay hat: ilk noktada yukarıdan gelir, son noktada aşağı döner.</summary>
    private void Bus(double y, double fromX, params double[] taps)
    {
        J(fromX, y, "UR");
        for (var i = 0; i < taps.Length; i++)
        {
            J(taps[i], y, i == taps.Length - 1 ? "LD" : "LRD");
        }
    }

    private static string N(int n) => n.ToString(CultureInfo.InvariantCulture);

    // ───────────── 2. sayfa: giriş güç ─────────────

    private void InputPower()
    {
        Pot("R", PotentialKind.L1, 30, 15, "400V");
        Pot("S", PotentialKind.L2, 40, 15, "400V");
        Pot("T", PotentialKind.L3, 50, 15, "400V");
        Pot("N", PotentialKind.N, 60, 15);
        Pot("PE", PotentialKind.PE, 70, 15);
        Put("iec.mpcb.3p", 40, 35, "-Q1", description: "3P250A");
        Part("-Q1", "SIEMENS", "3VM1225-3ED32");
        J(30, 55, "UR");
        J(40, 60, "UR");
        J(50, 65, "UR");
        J(60, 70, "UR");
        J(70, 75, "UR");
        TapBar(55, "R", 100, 230);
        TapBar(60, "S", 150, 265);
        TapBar(65, "T", 300, 330);
        TapBar(70, "N", 110, 160, 340);
        TapBar(75, "PE", 155, 350);

        // Klima
        Put("iec.mcb.1p", 100, 100, "-F1", description: "1PC16");
        Part("-F1", "SIEMENS", "5SL6116-7YA");
        Put("iec.motor.1ph", 105, 145, "-KLIMA1", description: "PANO KLİMASI");
        Part("-KLIMA1", "PLASTİM", "PAD1100.01");

        // Priz ve pano lambası (kapak switch'i ile)
        Put("iec.mcb.1p", 150, 100, "-F2", description: "1PC16");
        Part("-F2", "SIEMENS", "5SL6116-7YA");
        J(150, 120, "UDR");
        J(190, 120, "LD");
        Put("iec.socket", 155, 145, "-X1", description: "220VAC PRİZ");
        Put("iec.limitswitch", 190, 145, "-S7", description: "KAPAK SWİTCH");
        Part("-S7", "WEİLLER", "WS1011");
        Put("iec.lamp", 190, 180, "-H1", description: "220 VAC LAMBA");

        // Voltmetreler
        Put("iec.voltmeter", 230, 180, "-V2");
        Put("iec.voltmeter", 265, 180, "-V3");
        Put("iec.voltmeter", 300, 180, "-V4");
        foreach (var v in new[] { "-V2", "-V3", "-V4" })
        {
            Part(v, "GWEST", "VOLTMETER");
        }
        Bar("N", 230, (190, 'U'), (230, 'U'), (265, 'U'), (300, 'U'));

        // Kumanda fazı ve 24 VDC güç kaynağı
        Put("iec.mcb.1p", 330, 100, "-F3", description: "1PC16");
        Part("-F3", "SIEMENS", "5SL6116-7YA");
        J(330, 120, "UDR");
        Out("KMD", 120);
        Put("iec.psu.24vdc", 340, 145, "-V1", description: "24 VDC");
        Part("-V1", "ALLEN-BRADLEY", "1606-XLB");
        J(325, 170, "UR");
        Out("+24VDC", 170);
        J(345, 175, "UR");
        Out("0VDC", 175);
    }

    /// <summary>Q1 çıkışından gelen baranın dalları ve sonraki sayfaya çıkışı.</summary>
    private void TapBar(double y, string name, params double[] taps)
    {
        foreach (var x in taps.Distinct().Order())
        {
            J(x, y, "LRD");
        }
        Out(name, y);
    }

    // ───────────── 3. sayfa: SSR ısıtıcı grupları ─────────────

    private void Heating()
    {
        NewPage("SSR");
        double[] groups = [55, 240];
        var taps = new List<(string Bar, double X)>();
        foreach (var x0 in groups)
        {
            taps.AddRange([("R", x0 - 10), ("S", x0), ("T", x0 + 10)]);
            taps.AddRange([("N", x0 + 45), ("T", x0 + 55), ("S", x0 + 65), ("R", x0 + 75), ("KMD", x0 + 85), ("N", x0 + 95)]);
        }
        double[] bars = [20, 25, 30, 35, 40];
        string[] names = ["R", "S", "T", "N", "KMD"];
        for (var i = 0; i < names.Length; i++)
        {
            Bar(names[i], bars[i], taps.Where(t => t.Bar == names[i]).Select(t => (t.X, 'D')).ToArray());
        }

        for (var g = 0; g < groups.Length; g++)
        {
            var x0 = groups[g];
            var n = g + 1;
            var q = "-Q" + N(n + 1);
            Put("iec.mpcb.3p", x0, 60, q);
            Part(q, "SIEMENS", "3VM1080-3ED32");
            for (var p = 0; p < 3; p++)
            {
                var am = "-AM" + N(g * 3 + p + 1);
                Put("iec.ammeter", x0 - 10 + 10 * p, 85 + 15 * p, am, description: $"GRUP {n} L{p + 1}");
                Part(am, "ENTES", "A30.MN");
            }
            Put("iec.contactor.3p", x0, 145, "-SSR" + N(n), description: $"GRUP {n} SSR");
            Part("-SSR" + N(n), "GEFRAN", "GRS-H90A");
            Put("iec.contactor.3p", x0, 175, "-K" + N(n), description: $"GRUP {n} KONTAKTÖR");
            Part("-K" + N(n), "SIEMENS", "3RT2047-1AP00");

            // Buat (bağlantı kutusu) ve 5 ısıtıcı
            var buat = "-B" + N(n);
            Terminal(buat, "L1", x0 - 10, 200);
            Terminal(buat, "L2", x0, 200);
            Terminal(buat, "L3", x0 + 10, 200);
            Session.AddObject(new RectangleObject { X = x0 - 20, Y = 192.5, Width = 40, Height = 15, Dashed = true }, select: false);
            Session.AddObject(new TextObject { X = x0 - 19, Y = 210, Text = $"GRUP {n} BUAT", Height = 1.8 }, select: false);
            var heaters = Enumerable.Range(0, 5).Select(i => x0 + 35 + 30 * i).ToArray();
            Bus(215, x0 - 10, heaters.Select(h => h - 10).ToArray());
            Bus(220, x0, heaters.ToArray());
            Bus(225, x0 + 10, heaters.Select(h => h + 10).ToArray());
            for (var i = 0; i < heaters.Length; i++)
            {
                Put("iec.heater.3ph", heaters[i], 245, "-E" + N(g * 5 + i + 1), description: "ISITICI");
            }
            Session.AddObject(new RectangleObject { X = x0 + 20, Y = 230, Width = 150, Height = 30, Dashed = true }, select: false);

            // Multimetre (RS485 COM1)
            var mmt = "MMT" + N(n);
            Put(Multimeter, x0 + 40, 60, mmt);
            Part(mmt, "ENTES", "EMM-04CS");
            Link("COM1-", x0 + 105, 100, PinDirection.Up);
            Link("COM1+", x0 + 115, 92, PinDirection.Up);
        }
    }

    // ───────────── 4–9. sayfa: inverterler ─────────────

    private static readonly string[] Phases = ["R", "S", "T"];

    /// <summary>Tek yönlü fan inverterleri: TB arıza → modül girişi, X1 ← modül çıkışı (çalış).</summary>
    private void DrivePage(string name, int group, (int Drive, int Fuse, string Motor)[] drives, string strip, int firstTerminal, int module, int firstChannel)
    {
        NewPage(name);
        var signals = drives.Select((d, i) => (d.Drive, d.Fuse, d.Motor, Fault: Address(module, true, firstChannel + i),
            Forward: Address(module, false, firstChannel + i), Reverse: (string?)null)).ToArray();
        DrivesOnPage(signals, strip, firstTerminal, group);
    }

    /// <summary>İleri/geri çalışan motorlar (zincir, turnet, karıştırıcı, yedekler).</summary>
    private void TwoWayDrivePage(string name, (int Drive, int Fuse, string Motor, string Fault, string Forward, string Reverse)[] drives, int firstTerminal)
    {
        NewPage(name);
        DrivesOnPage(drives.Select(d => (d.Drive, d.Fuse, d.Motor, d.Fault, d.Forward, (string?)d.Reverse)).ToArray(), "-XG3", firstTerminal, 0);
    }

    private void DrivesOnPage((int Drive, int Fuse, string Motor, string Fault, string Forward, string? Reverse)[] drives,
        string strip, int firstTerminal, int group)
    {
        var x0s = drives.Select((_, k) => 40.0 + 120 * k).ToArray();
        var phaseTaps = new Dictionary<string, List<(double, char)>> { ["R"] = [], ["S"] = [], ["T"] = [] };
        for (var k = 0; k < drives.Length; k++)
        {
            phaseTaps[Phases[(drives[k].Drive - 1) % 3]].Add((x0s[k] + 5, 'D'));
        }
        Bar("R", 20, [.. phaseTaps["R"]]);
        Bar("S", 25, [.. phaseTaps["S"]]);
        Bar("T", 30, [.. phaseTaps["T"]]);
        Bar("N", 35, x0s.Select(x => (x + 25, 'D')).ToArray());
        Bar("+24VDC", 40, x0s.Select(x => (x + 50, 'D')).ToArray());
        Bar("0VDC", 45, x0s.Select(x => (x + 60, 'D')).ToArray());

        var terminal = firstTerminal;
        for (var k = 0; k < drives.Length; k++)
        {
            var (drive, fuse, motor, fault, forward, reverse) = drives[k];
            var x0 = x0s[k];
            var f = "-F" + N(fuse);
            Put("iec.mcb.1p", x0 + 5, 60, f, description: "1PC16");
            Part(f, "SIEMENS", "5SL6116-7YA");
            var drv = "DRV" + N(drive);
            Put(Drive, x0, 75, drv);
            Part(drv, "VEICHI", "AC10-T/S2-R75G-B-E");

            J(x0 + 50, 80, "UL");   // TC ← +24 VDC (arıza rölesi ortak ucu)
            J(x0 + 60, 110, "UL");  // GND ← 0 VDC
            Link(fault, x0 + 80, 85, PinDirection.Left);          // TB → modül girişi
            Link(forward, x0 + 80, 140, PinDirection.Left);       // X1 ← modül çıkışı
            if (reverse is not null)
            {
                Link(reverse, x0 + 80, 145, PinDirection.Left);   // X2 ← geri
            }
            Link("COM2+", x0 + 80, 130, PinDirection.Left);
            Link("COM2-", x0 + 80, 135, PinDirection.Left);
            Link("RESET", x0 + 80, 150, PinDirection.Left);       // X3 ← CPU Y5

            // Motor klemensleri ve motor
            for (var p = 0; p < 3; p++)
            {
                Terminal(strip, N(terminal++), x0 + 5 + 10 * p, 175);
            }
            var m = "-M" + N(drive);
            Put("iec.motor.3ph.pe", x0 + 15, 215, m, description: motor);
            Link("PE", x0 + 35, 195, PinDirection.Down);
        }
        _ = group;
    }

    /// <summary>Motor kablolarının damar renkleri (EPLAN projesindeki gibi): U KAHVE, V SİYAH, W GRİ, PE S-Y.</summary>
    private void MotorWireColors()
    {
        var network = Session.Network;
        foreach (var page in Doc.Pages)
        {
            if (!network.Wires.TryGetValue(page, out var wires))
            {
                continue;
            }
            foreach (var w in wires)
            {
                var color = (page.Find(w.From.OwnerId), page.Find(w.To.OwnerId)) switch
                {
                    (DeviceObject a, _) when a.Reference.StartsWith("-M", StringComparison.Ordinal) && a.SymbolId == "iec.motor.3ph.pe" => MotorColor(w.From.PinId),
                    (_, DeviceObject b) when b.Reference.StartsWith("-M", StringComparison.Ordinal) && b.SymbolId == "iec.motor.3ph.pe" => MotorColor(w.To.PinId),
                    _ => null,
                };
                if (color is null)
                {
                    continue;
                }
                if (page.FindWireData(w.From, w.To) is { } data)
                {
                    data.Color = color;
                }
                else
                {
                    page.WireData.Add(new WireData { A = w.From, B = w.To, Color = color });
                }
            }
        }

        static string? MotorColor(string pin) => pin switch { "U1" => "KAHVE", "V1" => "SİYAH", "W1" => "GRİ", "PE" => "S-Y", _ => null };
    }

    // ───────────── 10. sayfa: CPU ─────────────

    private const double PlcX = 60;
    private const double PlcY = 120;

    private static double Ch(int i) => PlcX + ChannelX(i);

    private void CpuPage()
    {
        NewPage("CPU PLC");
        var x0 = Ch(0);
        Bar("+24VDC", 20, (PlcX + 20, 'D'), (Ch(0), 'D'), (Ch(1), 'D'), (Ch(2), 'D'), (Ch(3), 'D'), (Ch(5), 'D'), (Ch(6), 'D'));
        Bar("0VDC", 25, (PlcX + 30, 'D'), (Ch(8), 'D'));
        Put(Cpu, PlcX, PlcY, "CPU");
        Part("CPU", "VEICHI", "VH210-0808TN");
        Link("COM1+", PlcX + 4, 105, PinDirection.Down);
        Link("COM1-", PlcX + 12, 95, PinDirection.Down);

        // Acil stoplar (pano + 3 saha), start / stop
        Put("iec.estop", x0, 60, "-S1");
        Part("-S1", "SCHNEIDER", "XB4BS8442");
        for (var i = 1; i <= 3; i++)
        {
            Put("iec.estop", Ch(i), 50, "-S" + N(i + 1));
            Part("-S" + N(i + 1), "SCHNEIDER", "XB4BS8442");
            Terminal("-XIN", "X" + N(i), Ch(i), 85);
        }
        Session.AddObject(new RectangleObject { X = Ch(1) - 20, Y = 37.5, Width = Ch(3) - Ch(1) + 30, Height = 25, Dashed = true }, select: false);
        Session.AddObject(new TextObject { X = Ch(1) - 18, Y = 35, Text = "SAHA", Height = 2.5 }, select: false);
        Put("iec.pushbutton.no", Ch(5), 60, "-S5");
        Part("-S5", "SCHNEIDER", "XB4");
        Put("iec.pushbutton.nc", Ch(6), 60, "-S6");
        Part("-S6", "SCHNEIDER", "XB4");

        // Kule lambası (4 parça aynı tanım) ve buzzer rölesi
        string[] stack = ["KIRMIZI", "SARI", "YEŞİL", "SİREN"];
        string[] strip = ["K", "S", "Y", "B"];
        for (var i = 0; i < 4; i++)
        {
            Terminal("-XSNYL", strip[i], Ch(i), 200);
            Put(i == 3 ? "iec.horn" : "iec.lamp", Ch(i), 230, "-H" + N(i + 2), description: stack[i]);
        }
        Link("RESET", Ch(5), 185, PinDirection.Up);
        Put("iec.coil", Ch(7), 200, "-R1");
        Part("-R1", "WAGO", "788-312");
        Link("ETHERNET", PlcX + 4, 185, PinDirection.Up);
        Bar("+24VDC", 255, (Ch(0), 'U'), (Ch(1), 'U'), (Ch(2), 'U'), (Ch(3), 'U'), (Ch(7), 'U'));
        Bar("0VDC", 262, (Ch(8), 'U'));
    }

    // ───────────── 11–15. sayfa: G/Ç modülleri ─────────────

    private void ModuleHead(int n, params double[] plusTaps)
    {
        NewPage("MODUL " + N(n));
        Bar("+24VDC", 20, [(Ch(8), 'D'), .. plusTaps.Select(x => (x, 'D'))]);
        Bar("0VDC", 25);
        var mdl = "MDL" + N(n);
        Put(ModuleId(n), PlcX, PlcY, mdl);
        Part(mdl, "VEICHI", "VH-0808ETN");
    }

    /// <summary>Modül 1–3: girişler ve çıkışlar inverter sayfalarına sinyal bağlantısıyla gider.</summary>
    private void ModulePage(int n, int[] inputs, int[] outputs)
    {
        ModuleHead(n);
        foreach (var i in inputs)
        {
            Link(Address(n, true, i), Ch(i), 95, PinDirection.Down);
        }
        foreach (var o in outputs)
        {
            Link(Address(n, false, o), Ch(o), 195, PinDirection.Up);
        }
        Bar("0VDC", 262, (Ch(8), 'U'));
    }

    /// <summary>Modül 4: DTC alarmları, ürün sensörleri; SSR kuplaj röleleri, kontaktör ve valf röleleri.</summary>
    private void Module4Page()
    {
        ModuleHead(4, Ch(3) - 20, Ch(4) - 20, Ch(5) - 20);
        Link("X40", Ch(0), 95, PinDirection.Down);
        Link("X41", Ch(1), 95, PinDirection.Down);
        for (var i = 3; i <= 5; i++)
        {
            var sx = Ch(i) - 20;
            var b = "-B" + N(i);
            Put("iec.sensor.photo", sx, 50, b);
            Part(b, "SICK", "GRTE18S-P2347");
            J(Ch(i), 50, "LD");
            Terminal("-XIN", "X4" + N(i), Ch(i), 85);
            Link("0VDC", sx, 75, PinDirection.Up);
        }
        Session.AddObject(new RectangleObject { X = Ch(3) - 32.5, Y = 32.5, Width = Ch(5) - Ch(3) + 37.5, Height = 30, Dashed = true }, select: false);

        (int Channel, string Reference, string Symbol, string Description, string Maker, string Order)[] coils =
        [
            (0, "-G1", "iec.coil", "GRUP 1 SSR MURR", "MURR", "52520"),
            (1, "-G2", "iec.coil", "GRUP 2 SSR MURR", "MURR", "52520"),
            (2, "-R2", "iec.coil", "GRUP 1 KONTAKTÖR", "WAGO", "788-312"),
            (3, "-R3", "iec.coil", "GRUP 2 KONTAKTÖR", "WAGO", "788-312"),
            (5, "-R4", "iec.coil", "YIKAMA SU VALF 1", "WAGO", "788-312"),
            (6, "-R5", "iec.coil", "YIKAMA SU VALF 2", "WAGO", "788-312"),
        ];
        foreach (var c in coils)
        {
            Put(c.Symbol, Ch(c.Channel), 200, c.Reference);
            Part(c.Reference, c.Maker, c.Order);
        }
        Bar("+24VDC", 255, coils.Select(c => (Ch(c.Channel), 'U')).ToArray());
        Bar("0VDC", 262, (Ch(8), 'U'));
    }

    /// <summary>Modül 5: yedek girişler (klemens) ve yedek röleler.</summary>
    private void Module5Page()
    {
        ModuleHead(5);
        for (var i = 0; i < 8; i++)
        {
            Terminal("-XIN1", Address(5, true, i), Ch(i), 85);
            var r = "-R" + N(6 + i);
            Put("iec.coil", Ch(i), 200, r);
            Part(r, "WAGO", "788-312");
        }
        Bar("+24VDC", 255, Enumerable.Range(0, 8).Select(i => (Ch(i), 'U')).ToArray());
        Bar("0VDC", 262, (Ch(8), 'U'));
    }

    // ───────────── 16. sayfa: DTC ─────────────

    private void DtcPage()
    {
        NewPage("DTC");
        foreach (var (n, x0) in new[] { (1, 60.0), (2, 230.0) })
        {
            var dtc = "DTC" + N(n);
            Put(Dtc, x0, 60, dtc);
            Part(dtc, "DELTA", n == 1 ? "DTC1000V" : "DTC2000V");
            Terminal("-XTRM", $"G{n}+", x0 + 45, 67, 90);
            Terminal("-XTRM", $"G{n}-", x0 + 45, 74, 90);
            J(x0 + 75, 67, "LD");
            J(x0 + 85, 74, "LD");
            Put("iec.thermocouple", x0 + 80, 110, "-TRM" + N(n), description: "J TYPE");
            Session.AddObject(new RectangleObject { X = x0 + 65, Y = 95, Width = 30, Height = 25, Dashed = true }, select: false);
            Link("X4" + N(n - 1), x0 + 50, 116, PinDirection.Left);
            J(x0 + 15, 165, "UR");
            Link("COM2-", x0 + 50, 165, PinDirection.Left);
            J(x0 + 21, 160, "UR");
            Link("COM2+", x0 + 50, 160, PinDirection.Left);
        }
        Bar("+24VDC", 250, (69, 'U'), (239, 'U'));
        Bar("0VDC", 256, (63, 'U'), (233, 'U'));
    }

    // ───────────── 17–18. sayfa: röle çıkışları ─────────────

    private void RelayOutputs()
    {
        NewPage("RÖLE ÇIKIŞLAR");
        var wago = new Dictionary<string, string> { ["13"] = "21", ["14"] = "24" };
        (double X, string Relay, bool Kmd, Dictionary<string, string>? Pins)[] contacts =
        [
            (40, "-G1", false, null), (80, "-G2", false, null), (130, "-R2", true, wago), (170, "-R3", true, wago),
            (230, "-R1", true, wago), (280, "-R4", true, wago), (330, "-R5", true, wago),
        ];
        Bar("+24VDC", 20, contacts.Where(c => !c.Kmd).Select(c => (c.X, 'D')).ToArray());
        Bar("KMD", 25, contacts.Where(c => c.Kmd).Select(c => (c.X, 'D')).ToArray());
        foreach (var c in contacts)
        {
            Put("iec.contact.no", c.X, 60, c.Relay, pins: c.Pins);
        }
        Put("iec.coil", 40, 150, "-SSR1", description: "GRUP 1 SSR");
        Put("iec.coil", 80, 150, "-SSR2", description: "GRUP 2 SSR");
        Put("iec.coil", 130, 150, "-K1", description: "GRUP 1 KONTAKTÖR");
        Put("iec.coil", 170, 150, "-K2", description: "GRUP 2 KONTAKTÖR");
        Terminal("-XOUT", "Y7", 230, 150);
        Put("iec.valve.solenoid", 280, 200, "-Y16", description: "220VAC SELENOİD VALF");
        Put("iec.valve.solenoid", 330, 200, "-Y17", description: "220VAC SELENOİD VALF");
        Session.AddObject(new RectangleObject { X = 260, Y = 180, Width = 90, Height = 40, Dashed = true }, select: false);
        Bar("0VDC", 255, (40, 'U'), (80, 'U'));
        Bar("N", 262, (130, 'U'), (170, 'U'), (280, 'U'), (330, 'U'));
    }

    private void SpareRelayOutputs()
    {
        NewPage("YEDEK RÖLE ÇIKIŞLAR");
        var first = new Dictionary<string, string> { ["13"] = "11", ["14"] = "14" };
        var second = new Dictionary<string, string> { ["13"] = "21", ["14"] = "24" };
        var plus = new List<(double, char)>();
        var kmd = new List<(double, char)>();
        for (var i = 0; i < 8; i++)
        {
            var x = 30 + 45 * i;
            plus.Add((x, 'D'));
            kmd.Add((x + 20, 'D'));
        }
        Bar("+24VDC", 20, [.. plus]);
        Bar("KMD", 25, [.. kmd]);
        for (var i = 0; i < 8; i++)
        {
            var x = 30 + 45 * i;
            var r = "-R" + N(6 + i);
            Put("iec.contact.no", x, 60, r, pins: first);
            Put("iec.contact.no", x + 20, 60, r, pins: second);
            Terminal("-XOUT", $"Y5{i}+", x, 120);
            Terminal("-XOUT", $"Y5{i}F", x + 20, 120);
        }
    }

    // ───────────── 19. sayfa: HMI ─────────────

    private void HmiPage()
    {
        NewPage("HMI");
        Put(Hmi, 100, 60, "-HMI");
        Part("-HMI", "VEICHI", "VI20-101S-FE");
        Link("0VDC", 110, 140, PinDirection.Up);
        Link("+24VDC", 120, 160, PinDirection.Up);
        Link("COM2+", 180, 140, PinDirection.Up);
        Link("COM2-", 190, 160, PinDirection.Up);
        Link("ETHERNET", 220, 140, PinDirection.Up);
    }
}
