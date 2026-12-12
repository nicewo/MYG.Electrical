using System.Globalization;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;
using MYG.Electrical.Core.Symbols;

namespace MYG.Electrical.Core.Generation;

/// <summary>Üretim sonucu: proje, uyarılar ve özet.</summary>
public sealed record GenerationResult(ProjectDocument Document, IReadOnlyList<string> Warnings, string Summary);

/// <summary>
/// Makine tarifinden (<see cref="MachineSpec"/>) EPLAN düzeninde proje çizer: kapak, giriş güç (ana şalter, faz
/// kontrol, kumanda sigortası, 24 VDC güç kaynağı), ısıtıcı grupları (SSR/kontaktör), inverterli motorlar (sayfada 3),
/// direkt yol vermeli motorlar (sayfada 5), PLC CPU ve G/Ç modülleri (kara kutu, sayfada 8 giriş + 8 çıkış; girişler
/// üstte, çıkışlar altta), HMI. PLC adresleri sırayla atanır; inverter arıza / çalış sinyalleri sayfa bağlantısıyla
/// modüle gider. Sonra kablolar sinyal adıyla numaralanır, motor damar renkleri yazılır, etiketler yerleşir.
/// Çizim kütüphane sembolleriyle yapılır; PLC modülleri ve inverter projeye gömülü kara kutu sembolleridir.
/// </summary>
public sealed class ProjectGenerator
{
    private const double InX = 30;
    private const double OutX = 385;
    private const double PlcX = 60;
    private const double PlcY = 120;
    private const int ChannelsPerPage = 8;

    private readonly MachineSpec _spec;
    private readonly SymbolCatalog _catalog;
    private readonly List<string> _warnings = [];
    private readonly Dictionary<string, int> _counters = new(StringComparer.Ordinal);
    private readonly string _symbolPrefix;
    private EditorSession _session = null!;
    private int _terminal;

    private ProjectGenerator(MachineSpec spec, SymbolCatalog catalog)
    {
        _spec = spec;
        _catalog = catalog;
        var slug = DeviceBuilder.Slug(string.IsNullOrWhiteSpace(spec.Proje.Ad) ? "makine" : spec.Proje.Ad);
        _symbolPrefix = DeviceBuilder.UserSymbolPrefix + "gen-" + (slug.Length > 0 ? slug : "makine") + "-";
    }

    private ProjectDocument Doc => _session.Document;

    /// <summary>Tariften proje üretir. Katalog yerleşik sembolleri içermeli; üretilen kara kutular kataloğa da eklenir.</summary>
    public static GenerationResult Generate(MachineSpec spec, SymbolCatalog catalog) => new ProjectGenerator(spec, catalog).Run();

    // ───────────── sinyal planı ─────────────

    private sealed record Signal(string Name, string Kind, SpecPart? Part)
    {
        public string Address { get; set; } = string.Empty;

        /// <summary>Kaynak/hedef başka sayfada: modülde sayfa bağlantısı çizilir (inverter, faz kontrol).</summary>
        public bool Linked => Kind == "link";

        /// <summary>Çıkışın sürdüğü bobinin etiketi (kontaktör, SSR, röle) — yoksa çıkış yükü kendi etiketini alır.</summary>
        public string? CoilReference { get; init; }
    }

    private sealed record Drive(string Name, string Power, SpecPart Part, bool Reversible, Signal Fault, Signal Forward, Signal? Reverse);
    private sealed record DirectMotor(string Name, string Power, SpecPart Part, string Contactor, Signal Run);
    private sealed record HeaterGroup(string Name, int Count, string Power, bool Ssr, SpecPart Part, string Reference, Signal Run);

    private readonly List<Signal> _inputs = [];
    private readonly List<Signal> _outputs = [];
    private readonly List<Drive> _drives = [];
    private readonly List<DirectMotor> _direct = [];
    private readonly List<HeaterGroup> _heaters = [];

    private GenerationResult Run()
    {
        var format = string.Equals(_spec.Proje.Kagit?.Trim(), "A4", StringComparison.OrdinalIgnoreCase) ? PageFormat.A4 : PageFormat.A3;
        if (format == PageFormat.A4)
        {
            _warnings.Add("A4 seçildi: yerleşim A3 için yapıldığından bazı sayfalar sığmayabilir.");
        }
        var p = _spec.Proje;
        var name = Text(p.Ad, "Yeni Makine");
        var doc = ProjectDocument.CreateNew(name, CoverTemplate.Eplan(format));
        var today = DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        doc.Project = new ProjectInfo
        {
            Name = name.ToUpper(TrCulture),
            MachineName = Text(p.Makine, name).ToUpper(TrCulture),
            Description = Text(p.Aciklama, Text(p.Makine, name)).ToUpper(TrCulture),
            Customer = p.Musteri ?? string.Empty,
            Company = p.Firma ?? string.Empty,
            ProjectNumber = p.ProjeNo ?? string.Empty,
            PreparedBy = p.Hazirlayan ?? string.Empty,
            InstallationSite = p.Yer ?? string.Empty,
            Date = Text(p.Tarih, today),
            CreatedDate = today,
            ModifiedDate = today,
        };
        _session = new EditorSession(doc, _catalog);

        PlanSignals();
        AssignAddresses(out var moduleCount);

        doc.Pages[0].Name = "KAPAK";
        _session.ActivePage = doc.Pages[1];
        doc.Pages[1].Name = "GİRİŞ GÜÇ";

        var powerPages = PlanPowerPages();
        InputPower(powerPages.Count > 0, _drives.Count + _direct.Count > 0);
        for (var i = 0; i < powerPages.Count; i++)
        {
            powerPages[i](i < powerPages.Count - 1);
        }
        PlcPages(moduleCount);
        if (_spec.Hmi is not null)
        {
            HmiPage();
        }

        _session.NumberWires(renumberAll: true);
        MotorWireColors();
        _session.ArrangeLabels(allPages: true);
        ProjectSymbols.Embed(doc, _catalog);
        _session.ActivePage = doc.Pages[0];

        var summary = $"{doc.Pages.Count} sayfa: {_drives.Count} inverterli motor, {_direct.Count} direkt motor, {_heaters.Count} ısıtıcı grubu, " +
                      $"{_inputs.Count} giriş, {_outputs.Count} çıkış ({1 + moduleCount} PLC birimi" + (moduleCount > 0 ? $": CPU + {moduleCount} modül" : ": CPU") + ")" +
                      (_spec.Hmi is not null ? ", HMI" : "") + ".";
        return new GenerationResult(doc, _warnings, summary);
    }

    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    private static string Text(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static string N(int n) => n.ToString(CultureInfo.InvariantCulture);

    private string Next(string prefix)
    {
        var n = _counters.GetValueOrDefault(prefix) + 1;
        _counters[prefix] = n;
        return prefix + N(n);
    }

    /// <summary>Kalemin marka bilgisi, yoksa "markalar" içindeki varsayılan.</summary>
    private SpecPart PartOf(SpecPart? item, string kind)
    {
        var fallback = _spec.Markalar.GetValueOrDefault(kind);
        if (item is null || item.IsEmpty)
        {
            return fallback ?? new SpecPart();
        }
        return new SpecPart
        {
            Marka = Text(item.Marka, fallback?.Marka ?? string.Empty),
            Model = Text(item.Model, fallback?.Model ?? string.Empty),
            SiparisNo = Text(item.SiparisNo, fallback?.SiparisNo ?? string.Empty),
        };
    }

    private static IEnumerable<string> Expand(string name, int count)
    {
        count = Math.Clamp(count, 1, 99);
        return count == 1 ? [name] : Enumerable.Range(1, count).Select(i => $"{name} {i}");
    }

    private void PlanSignals()
    {
        if (_spec.Besleme.FazKontrol)
        {
            var s = new Signal("FAZ KONTROL", "link", null);
            _inputs.Add(s);
            _phase = s;
        }
        var index = 0;
        foreach (var input in _spec.Girisler)
        {
            index++;
            var kind = NormalizeInput(input.Tip, index);
            foreach (var n in Expand(Text(input.Ad, $"GİRİŞ {index}"), input.Adet))
            {
                _inputs.Add(new Signal(n.ToUpper(TrCulture), kind, input));
            }
        }

        index = 0;
        foreach (var m in _spec.Motorlar)
        {
            index++;
            var direct = (m.YolVerme ?? "").Trim().ToLowerInvariant() switch
            {
                "direkt" or "direk" or "dol" or "kontaktor" or "kontaktör" => true,
                "inverter" or "surucu" or "sürücü" or "vfd" or "" => false,
                var other => Warn(false, $"'{m.Ad}': yol verme '{other}' tanınmadı, inverter çizildi."),
            };
            foreach (var n in Expand(Text(m.Ad, $"MOTOR {index}"), m.Adet))
            {
                var nameUp = n.ToUpper(TrCulture);
                if (direct)
                {
                    if (m.CiftYon)
                    {
                        _warnings.Add($"'{n}': direkt yol vermede çift yön henüz çizilmiyor; tek yön çizildi.");
                    }
                    var k = Next("-K");
                    var run = new Signal($"{nameUp} KONTAKTÖR", "coil", null) { CoilReference = k };
                    _outputs.Add(run);
                    _direct.Add(new DirectMotor(nameUp, m.Guc ?? "", PartOf(m, "kontaktor"), k, run));
                }
                else
                {
                    var fault = new Signal($"{nameUp} ARIZA", "link", null);
                    var fwd = new Signal(m.CiftYon ? $"{nameUp} İLERİ" : $"{nameUp} ÇALIŞ", "link", null);
                    var rev = m.CiftYon ? new Signal($"{nameUp} GERİ", "link", null) : null;
                    _inputs.Add(fault);
                    _outputs.Add(fwd);
                    if (rev is not null)
                    {
                        _outputs.Add(rev);
                    }
                    _drives.Add(new Drive(nameUp, m.Guc ?? "", PartOf(m, "inverter"), m.CiftYon, fault, fwd, rev));
                }
            }
        }

        index = 0;
        foreach (var h in _spec.Isiticilar)
        {
            index++;
            var ssr = (h.Kontrol ?? "ssr").Trim().ToLowerInvariant() is not ("kontaktor" or "kontaktör" or "contactor");
            var name = Text(h.Ad, $"ISITICI GRUP {index}").ToUpper(TrCulture);
            var reference = ssr ? Next("-SSR") : Next("-K");
            var run = new Signal(ssr ? $"{name} SSR" : $"{name} KONTAKTÖR", "coil", null) { CoilReference = reference };
            _outputs.Add(run);
            var count = Math.Clamp(h.Adet, 1, 9);
            if (count != h.Adet)
            {
                _warnings.Add($"'{name}': grupta {h.Adet} ısıtıcı yerine {count} çizildi (1–9).");
            }
            _heaters.Add(new HeaterGroup(name, count, h.Guc ?? "", ssr, PartOf(h, ssr ? "ssr" : "kontaktor"), reference, run));
        }

        index = 0;
        foreach (var o in _spec.Cikislar)
        {
            index++;
            var kind = NormalizeOutput(o.Tip, index);
            foreach (var n in Expand(Text(o.Ad, $"ÇIKIŞ {index}"), o.Adet))
            {
                _outputs.Add(new Signal(n.ToUpper(TrCulture), kind, o));
            }
        }
    }

    private Signal? _phase;

    private T Warn<T>(T value, string message)
    {
        _warnings.Add(message);
        return value;
    }

    private static readonly Dictionary<string, string> InputSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["buton"] = "iec.pushbutton.no", ["butonnc"] = "iec.pushbutton.nc", ["acilstop"] = "iec.estop", ["secici"] = "iec.selector.2pos",
        ["anahtar"] = "iec.keyswitch", ["sensor"] = "iec.sensor.pnp", ["optik"] = "iec.sensor.photo", ["kapasitif"] = "iec.sensor.cap",
        ["limit"] = "iec.limitswitch", ["kapi"] = "iec.door.sensor", ["emniyetkapi"] = "iec.safety.switch", ["termostat"] = "iec.thermostat.nc",
        ["basinc"] = "iec.pressureswitch.no", ["seviye"] = "iec.levelswitch.no", ["akis"] = "iec.flowswitch.no", ["genel"] = "iec.contact.no",
    };

    private static readonly Dictionary<string, string> OutputSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["lamba"] = "iec.lamp", ["role"] = "iec.coil", ["valf"] = "iec.valve.solenoid", ["korna"] = "iec.horn",
        ["kontaktor"] = "iec.coil", ["genel"] = "iec.coil",
    };

    private static string Key(string? tip) => new string((tip ?? "").Trim().ToLower(TrCulture)
        .Replace('ı', 'i').Replace('ş', 's').Replace('ç', 'c').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o')
        .Where(char.IsLetter).ToArray());

    private string NormalizeInput(string? tip, int index)
    {
        var key = Key(tip) switch
        {
            "acil" or "estop" or "emergency" => "acilstop",
            "buzzer" => "genel",
            "isiklibuton" => "buton",
            "endüktif" or "enduktif" or "proximity" or "pnp" => "sensor",
            "fotosel" or "photo" => "optik",
            "switch" or "limitswitch" => "limit",
            var k => k,
        };
        if (!InputSymbols.ContainsKey(key))
        {
            _warnings.Add($"{index}. giriş: tip '{tip}' tanınmadı, genel kontak çizildi.");
            return "genel";
        }
        return key;
    }

    private string NormalizeOutput(string? tip, int index)
    {
        var key = Key(tip) switch
        {
            "buzzer" or "siren" => "korna",
            "selenoid" or "solenoid" => "valf",
            "kuleLambasi" or "kulelambasi" or "lamp" => "lamba",
            "kuplaj" or "kuplajrole" or "relay" => "role",
            var k => k,
        };
        if (!OutputSymbols.ContainsKey(key))
        {
            _warnings.Add($"{index}. çıkış: tip '{tip}' tanınmadı, röle bobini çizildi.");
            return "genel";
        }
        return key;
    }

    // ───────────── PLC adresleri ─────────────

    private PinSequence _sequence;
    private List<string> _inAddresses = [];
    private List<string> _outAddresses = [];
    private int _cpuIn;
    private int _cpuOut;
    private int _modIn;
    private int _modOut;

    private void AssignAddresses(out int modules)
    {
        var plc = _spec.Plc;
        (_sequence, var inStart, var outStart) = (plc.AdresBicimi ?? "").Trim().ToLowerInvariant() switch
        {
            "sekizli" or "octal" or "dvp" => (PinSequence.Octal, "X0", "Y0"),
            "ondalik" or "ondalık" or "decimal" => (PinSequence.Decimal, "X0", "Y0"),
            "bayt" or "byte" or "siemens" => (PinSequence.Byte8, "I0.0", "Q0.0"),
            _ => (PinSequence.Word16, "X0.0", "Y0.0"),
        };
        inStart = Text(plc.GirisBaslangic, inStart);
        outStart = Text(plc.CikisBaslangic, outStart);
        _cpuIn = Math.Clamp(plc.CpuGiris, 0, 64);
        _cpuOut = Math.Clamp(plc.CpuCikis, 0, 64);
        _modIn = Math.Clamp(plc.ModulGiris, 0, 64);
        _modOut = Math.Clamp(plc.ModulCikis, 0, 64);
        int Need(int count, int cpu, int mod) => count <= cpu ? 0 : mod == 0 ? int.MaxValue : (count - cpu + mod - 1) / mod;
        var needIn = Need(_inputs.Count, _cpuIn, _modIn);
        var needOut = Need(_outputs.Count, _cpuOut, _modOut);
        if (needIn == int.MaxValue || needOut == int.MaxValue)
        {
            _warnings.Add("PLC kanal sayısı yetmiyor ve modül kanal sayısı 0: modül kanalları 16 alındı.");
            _modIn = _modIn == 0 ? 16 : _modIn;
            _modOut = _modOut == 0 ? 16 : _modOut;
            needIn = Need(_inputs.Count, _cpuIn, _modIn);
            needOut = Need(_outputs.Count, _cpuOut, _modOut);
        }
        modules = Math.Max(needIn, needOut);
        if (modules > 12)
        {
            _warnings.Add($"{modules} G/Ç modülü gerekti; çok fazla sinyal olabilir.");
        }
        _inAddresses = UnitAddresses(inStart, _cpuIn, _modIn, modules);
        _outAddresses = UnitAddresses(outStart, _cpuOut, _modOut, modules);
        for (var i = 0; i < _inputs.Count; i++)
        {
            _inputs[i].Address = _inAddresses[i];
        }
        for (var i = 0; i < _outputs.Count; i++)
        {
            _outputs[i].Address = _outAddresses[i];
        }
    }

    /// <summary>
    /// CPU ve modüllerin adresleri art arda. Word/bayt biçiminde her modül yeni word/baytla başlar (Delta AS: CPU
    /// Y0.0–Y0.11, modül Y1.0…; Siemens: modül yeni baytta); sekizli/ondalıkta adresler kesintisiz devam eder.
    /// </summary>
    private List<string> UnitAddresses(string start, int cpu, int module, int modules)
    {
        var list = PinNaming.Sequence(start, cpu, _sequence).ToList();
        var grouped = _sequence is PinSequence.Word16 or PinSequence.Byte8;
        for (var m = 0; m < modules; m++)
        {
            var first = list.Count == 0 ? start : grouped ? NextGroup(list[^1]) : PinNaming.Next(list[^1], _sequence);
            list.AddRange(PinNaming.Sequence(first, module, _sequence));
        }
        return list;
    }

    /// <summary>"Y0.11" → "Y1.0" (sonraki word/bayt).</summary>
    private static string NextGroup(string address)
    {
        var m = System.Text.RegularExpressions.Regex.Match(address, @"^(\D*)(\d+)\.(\d+)$");
        return m.Success
            ? m.Groups[1].Value + N(int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) + 1) + ".0"
            : PinNaming.Next(address);
    }

    // ───────────── çizim yardımcıları ─────────────

    private void NewPage(string name) => _session.ActivePage = _session.AddPage(PageType.Schematic, name);

    private DeviceObject Put(string symbolId, double x, double y, string reference, string description = "")
    {
        var def = _catalog.Find(symbolId) ?? throw new InvalidOperationException($"Sembol yok: {symbolId}");
        var d = def.CreateDevice(x, y, reference);
        d.Description = description;
        _session.AddPlacements([d]);
        return d;
    }

    private void Part(string reference, SpecPart part)
    {
        if (DeviceRegistry.Find(Doc, reference) is { } rec && !part.IsEmpty)
        {
            rec.Manufacturer = part.Marka.Trim();
            rec.Model = part.Model.Trim();
            rec.OrderNumber = part.SiparisNo.Trim();
        }
    }

    private void Terminal(string strip, double x, double y)
    {
        var t = Put("iec.terminal", x, y, strip);
        t.TerminalNumber = N(++_terminal);
    }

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
                _session.AddObject(j, select: false);
                return;
            }
        }
        throw new InvalidOperationException($"Bağlantı noktası kurulamadı: {arms}");
    }

    private void Pot(string name, PotentialKind kind, double x, double y, string voltage = "") =>
        _session.AddObject(new PotentialObject { X = x, Y = y, Name = name, PotentialKind = kind, Voltage = voltage }, select: false);

    private void Link(string name, double x, double y, PinDirection pin)
    {
        foreach (var rotation in new[] { 0.0, 90, 180, 270 })
        {
            var link = new PageLinkObject { X = x, Y = y, Rotation = rotation, Name = name };
            if (link.Pin.Direction == pin)
            {
                _session.AddObject(link, select: false);
                return;
            }
        }
        throw new InvalidOperationException(name);
    }

    /// <summary>Soldan gelen bara; dallar aşağı (D) veya yukarı (U); <paramref name="outgoing"/> ise sağdan sonraki sayfaya.</summary>
    private void Bar(string name, double y, bool outgoing, params (double X, char Arm)[] taps)
    {
        Link(name, InX, y, PinDirection.Right);
        var groups = taps.GroupBy(t => t.X).OrderBy(g => g.Key).ToList();
        for (var i = 0; i < groups.Count; i++)
        {
            var last = i == groups.Count - 1 && !outgoing;
            J(groups[i].Key, y, (last ? "L" : "LR") + new string(groups[i].Select(t => t.Arm).Distinct().ToArray()));
        }
        if (outgoing || groups.Count == 0)
        {
            Link(name, OutX, y, PinDirection.Left);
        }
    }

    /// <summary>Aşağı dallanan yatay hat (ısıtıcı dağıtımı): ilk noktada yukarıdan gelir, son noktada aşağı döner.</summary>
    private void Bus(double y, double fromX, IReadOnlyList<double> taps)
    {
        J(fromX, y, "UR");
        for (var i = 0; i < taps.Count; i++)
        {
            J(taps[i], y, i == taps.Count - 1 ? "LD" : "LRD");
        }
    }

    // ───────────── giriş güç ─────────────

    private void InputPower(bool phasesOut, bool peOut)
    {
        var s = _spec.Besleme;
        Pot("R", PotentialKind.L1, 30, 15, "400V");
        Pot("S", PotentialKind.L2, 40, 15, "400V");
        Pot("T", PotentialKind.L3, 50, 15, "400V");
        Pot("N", PotentialKind.N, 60, 15);
        Pot("PE", PotentialKind.PE, 70, 15);
        Put("iec.disconnector.3p", 40, 35, "-Q1", string.IsNullOrWhiteSpace(s.AnaSalterAkim) ? "ANA ŞALTER" : $"ANA ŞALTER {s.AnaSalterAkim.Trim()}");
        _counters["-Q"] = 1;
        Part("-Q1", PartOf(s.AnaSalter, "anaSalter"));
        J(30, 55, "UR");
        J(40, 60, "UR");
        J(50, 65, "UR");
        J(60, 70, "UR");
        J(70, 75, "UR");

        var r = new List<double> { 330 };
        var sTaps = new List<double>();
        var t = new List<double>();
        if (_phase is not null)
        {
            var k = Next("-K");
            Put("iec.relay.phase", 110, 100, k, "FAZ KONTROL");
            Part(k, PartOf(null, "fazKontrol"));
            r.Add(100);
            sTaps.Add(110);
            t.Add(120);
            Link("+24VDC", 100, 130, PinDirection.Up);
            Link(_phase.Address, 120, 130, PinDirection.Up);
        }
        TapBar(55, "R", phasesOut, r);
        TapBar(60, "S", phasesOut, sTaps);
        TapBar(65, "T", phasesOut, t);
        TapBar(70, "N", false, [340]);
        TapBar(75, "PE", peOut, [350]);

        var f = Next("-F");
        Put("iec.mcb.1p", 330, 100, f, "KUMANDA");
        Part(f, PartOf(null, "sigorta"));
        var psu = "-V1";
        Put("iec.psu.24vdc", 340, 145, psu, Text(s.KumandaGerilimi, "24VDC") + (string.IsNullOrWhiteSpace(s.GucKaynagiAkim) ? "" : " " + s.GucKaynagiAkim.Trim()));
        Part(psu, PartOf(s.GucKaynagi, "gucKaynagi"));
        J(325, 170, "UR");
        Link("+24VDC", OutX, 170, PinDirection.Left);
        J(345, 175, "UR");
        Link("0VDC", OutX, 175, PinDirection.Left);
    }

    /// <summary>Ana şalter çıkışından gelen baranın dalları; <paramref name="outgoing"/> ise sonraki sayfaya.</summary>
    private void TapBar(double y, string name, bool outgoing, IReadOnlyList<double> taps)
    {
        var xs = taps.Distinct().Order().ToList();
        if (xs.Count == 0 && !outgoing)
        {
            // Kullanılmayan bara: sağa kısa çıkış (bağlantı ucu açık kalmasın)
            Link(name, OutX, y, PinDirection.Left);
            return;
        }
        for (var i = 0; i < xs.Count; i++)
        {
            J(xs[i], y, i == xs.Count - 1 && !outgoing ? "LD" : "LRD");
        }
        if (outgoing)
        {
            Link(name, OutX, y, PinDirection.Left);
        }
    }

    // ───────────── güç sayfaları ─────────────

    /// <summary>R/S/T barasını kullanan sayfalar (ısıtıcı, inverter, direkt motor) sırayla; argüman: baranın devam edip etmediği.</summary>
    private List<Action<bool>> PlanPowerPages()
    {
        var pages = new List<Action<bool>>();
        // Isıtıcı grupları sayfaya genişliğe göre yerleşir (x 50 … 375)
        var current = new List<HeaterGroup>();
        double width = 0;
        foreach (var h in _heaters)
        {
            var w = 30 * (h.Count + 1) + 40;
            if (current.Count > 0 && width + w > 330)
            {
                var batch = current;
                pages.Add(o => HeaterPage(batch, o));
                current = [];
                width = 0;
            }
            current.Add(h);
            width += w;
        }
        if (current.Count > 0)
        {
            var batch = current;
            pages.Add(o => HeaterPage(batch, o));
        }
        foreach (var chunk in _drives.Chunk(3))
        {
            pages.Add(o => DrivePage(chunk, o));
        }
        foreach (var chunk in _direct.Chunk(5))
        {
            pages.Add(o => DirectPage(chunk, o));
        }
        return pages;
    }

    private int _heaterPage;
    private int _drivePage;
    private int _directPage;

    private void HeaterPage(IReadOnlyList<HeaterGroup> groups, bool outgoing)
    {
        _heaterPage++;
        NewPage(_heaterPage == 1 ? "ISITMA" : $"ISITMA {_heaterPage}");
        var x0s = new List<double>();
        double x = 60;
        foreach (var g in groups)
        {
            x0s.Add(x);
            x += 30 * (g.Count + 1) + 40;
        }
        Bar("R", 20, outgoing, x0s.Select(v => (v - 10, 'D')).ToArray());
        Bar("S", 25, outgoing, x0s.Select(v => (v, 'D')).ToArray());
        Bar("T", 30, outgoing, x0s.Select(v => (v + 10, 'D')).ToArray());
        for (var i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            var x0 = x0s[i];
            var q = Next("-Q");
            Put("iec.mpcb.3p", x0, 60, q, g.Name);
            Part(q, PartOf(null, "motorKoruma"));
            Put("iec.contactor.3p", x0, 95, g.Reference, g.Ssr ? $"{g.Name} SSR" : $"{g.Name} KONTAKTÖR");
            Part(g.Reference, g.Part);
            var heaters = Enumerable.Range(0, g.Count).Select(k => x0 + 30 * (k + 1)).ToList();
            Bus(120, x0 - 10, heaters.Select(h => h - 10).ToList());
            Bus(125, x0, heaters);
            Bus(130, x0 + 10, heaters.Select(h => h + 10).ToList());
            foreach (var h in heaters)
            {
                Put("iec.heater.3ph", h, 155, Next("-E"), string.IsNullOrWhiteSpace(g.Power) ? "ISITICI" : $"ISITICI {g.Power}");
            }
        }
    }

    /// <summary>İnverterli motorlar (sayfada 3): sigorta, inverter (kara kutu), klemens, motor; kumanda uçları sayfa bağlantısıyla.</summary>
    private void DrivePage(IReadOnlyList<Drive> drives, bool outgoing)
    {
        _drivePage++;
        NewPage(_drivePage == 1 ? "İNVERTER" : $"İNVERTER {_drivePage}");
        var x0s = drives.Select((_, k) => 40.0 + 120 * k).ToArray();
        Bar("R", 20, outgoing, x0s.Select(v => (v + 5, 'D')).ToArray());
        Bar("S", 25, outgoing, x0s.Select(v => (v + 15, 'D')).ToArray());
        Bar("T", 30, outgoing, x0s.Select(v => (v + 25, 'D')).ToArray());
        var drive = DriveSymbol();
        for (var k = 0; k < drives.Count; k++)
        {
            var d = drives[k];
            var x0 = x0s[k];
            var f = Next("-F");
            Put("iec.mcb", x0 + 15, 60, f, d.Name);
            Part(f, PartOf(null, "sigorta"));
            var drv = Next("DRV");
            Put(drive, x0, 75, drv, string.IsNullOrWhiteSpace(d.Power) ? d.Name : $"{d.Name} {d.Power}");
            Part(drv, d.Part);
            Link(d.Fault.Address, x0 + 80, 85, PinDirection.Left);   // TA → modül girişi (arıza)
            Link("+24VDC", x0 + 80, 90, PinDirection.Left);          // TC (arıza rölesi ortak ucu)
            Link("0VDC", x0 + 80, 105, PinDirection.Left);           // COM
            Link(d.Forward.Address, x0 + 80, 110, PinDirection.Left); // FWD ← modül çıkışı
            if (d.Reverse is not null)
            {
                Link(d.Reverse.Address, x0 + 80, 115, PinDirection.Left);
            }
            for (var p = 0; p < 3; p++)
            {
                Terminal("-X2", x0 + 5 + 10 * p, 175);
            }
            Put("iec.motor.3ph.pe", x0 + 15, 215, Next("-M"), string.IsNullOrWhiteSpace(d.Power) ? d.Name : $"{d.Name} {d.Power}");
            Link("PE", x0 + 35, 195, PinDirection.Down);
        }
    }

    /// <summary>Direkt yol vermeli motorlar (sayfada 5): motor koruma şalteri, kontaktör, klemens, motor.</summary>
    private void DirectPage(IReadOnlyList<DirectMotor> motors, bool outgoing)
    {
        _directPage++;
        NewPage(_directPage == 1 ? "MOTORLAR" : $"MOTORLAR {_directPage}");
        var x0s = motors.Select((_, k) => 40.0 + 70 * k).ToArray();
        Bar("R", 20, outgoing, x0s.Select(v => (v + 5, 'D')).ToArray());
        Bar("S", 25, outgoing, x0s.Select(v => (v + 15, 'D')).ToArray());
        Bar("T", 30, outgoing, x0s.Select(v => (v + 25, 'D')).ToArray());
        for (var k = 0; k < motors.Count; k++)
        {
            var m = motors[k];
            var x0 = x0s[k];
            var q = Next("-Q");
            Put("iec.mpcb.3p", x0 + 15, 60, q, m.Name);
            Part(q, PartOf(null, "motorKoruma"));
            Put("iec.contactor.3p", x0 + 15, 95, m.Contactor, m.Name);
            Part(m.Contactor, m.Part);
            for (var p = 0; p < 3; p++)
            {
                Terminal("-X2", x0 + 5 + 10 * p, 125);
            }
            Put("iec.motor.3ph.pe", x0 + 15, 165, Next("-M"), string.IsNullOrWhiteSpace(m.Power) ? m.Name : $"{m.Name} {m.Power}");
            Link("PE", x0 + 35, 145, PinDirection.Down);
        }
    }

    // ───────────── PLC ─────────────

    private static double ChannelX(int i) => 35 + i * 35;

    private static double Ch(int i) => PlcX + ChannelX(i);

    /// <summary>PLC birimi: CPU (0) veya modül (1..); kanal sayıları ve adres aralığının başı.</summary>
    private sealed record PlcUnit(string Reference, string Title, SpecPart Part, int InStart, int InCount, int OutStart, int OutCount, bool Cpu);

    private void PlcPages(int moduleCount)
    {
        var units = new List<PlcUnit>
        {
            new("CPU", "CPU", PartOf(_spec.Plc, "plc"), 0, _cpuIn, 0, _cpuOut, true),
        };
        for (var m = 0; m < moduleCount; m++)
        {
            units.Add(new($"MDL{m + 1}", $"MODÜL {m + 1}", PartOf(_spec.Plc.Modul, "modul"), _cpuIn + m * _modIn, _modIn, _cpuOut + m * _modOut, _modOut, false));
        }
        var pages = units.SelectMany(u => Enumerable.Range(0, Math.Max(1, (Math.Max(u.InCount, u.OutCount) + ChannelsPerPage - 1) / ChannelsPerPage))
            .Select(k => (Unit: u, Part: k, Parts: Math.Max(1, (Math.Max(u.InCount, u.OutCount) + ChannelsPerPage - 1) / ChannelsPerPage)))).ToList();
        for (var i = 0; i < pages.Count; i++)
        {
            var (unit, part, parts) = pages[i];
            var last = i == pages.Count - 1 && _spec.Hmi is null;
            PlcPage(unit, part, parts, outgoing: !last);
        }
    }

    private void PlcPage(PlcUnit unit, int part, int parts, bool outgoing)
    {
        var title = unit.Cpu ? "CPU PLC" : unit.Title;
        NewPage(parts > 1 ? $"{title} ({part + 1}/{parts})" : title);
        var inSlots = Slots(unit.InStart, unit.InCount, part, _inAddresses, _inputs);
        var outSlots = Slots(unit.OutStart, unit.OutCount, part, _outAddresses, _outputs);
        var symbol = PlcSymbol(unit, part, parts, inSlots, outSlots);
        var supply = PlcX + ChannelX(8);

        // Üst: +24 VDC barası (girişler ve modül beslemesi)
        var plusTaps = new List<(double, char)> { (supply, 'D') };
        for (var i = 0; i < inSlots.Count; i++)
        {
            if (inSlots[i].Signal is { Linked: false } s)
            {
                plusTaps.Add((IsSensor(s.Kind) ? Ch(i) - 20 : Ch(i), 'D'));
            }
        }
        Bar("+24VDC", 20, outgoing, [.. plusTaps]);

        Put(symbol, PlcX, PlcY, unit.Reference);
        if (part == 0)
        {
            Part(unit.Reference, unit.Part);
        }
        if (unit.Cpu && part == 0 && _spec.Hmi is not null)
        {
            Link("ETHERNET", PlcX + 4, 195, PinDirection.Up);
        }

        for (var i = 0; i < inSlots.Count; i++)
        {
            if (inSlots[i].Signal is not { } s)
            {
                continue;
            }
            var x = Ch(i);
            if (s.Linked)
            {
                Link(s.Address, x, 95, PinDirection.Down);
            }
            else if (IsSensor(s.Kind))
            {
                var b = Next("-B");
                Put(InputSymbols[s.Kind], x - 20, 60, b, s.Name);
                Part(b, PartOf(s.Part, "sensor"));
                J(x, 60, "LD");
                Link("0VDC", x - 20, 85, PinDirection.Up);
            }
            else
            {
                var prefix = s.Kind is "buton" or "butonnc" or "acilstop" or "secici" or "anahtar" ? "-S" : "-B";
                var r = Next(prefix);
                Put(InputSymbols[s.Kind], x, 70, r, s.Name);
                Part(r, PartOf(s.Part, prefix == "-S" ? "buton" : "sensor"));
            }
        }

        // Alt: çıkış yükleri ve 0 VDC barası
        var minusTaps = new List<(double, char)> { (supply, 'U') };
        for (var i = 0; i < outSlots.Count; i++)
        {
            if (outSlots[i].Signal is not { } s)
            {
                continue;
            }
            var x = Ch(i);
            if (s.Linked)
            {
                Link(s.Address, x, 195, PinDirection.Up);
                continue;
            }
            var symbolId = s.Kind == "coil" ? "iec.coil" : OutputSymbols[s.Kind];
            var reference = s.CoilReference ?? Next(s.Kind switch { "lamba" or "korna" => "-H", "valf" => "-Y", _ => "-K" });
            Put(symbolId, x, 200, reference, s.Name);
            if (s.CoilReference is null)
            {
                Part(reference, PartOf(s.Part, s.Kind switch { "lamba" or "korna" => "lamba", "valf" => "valf", _ => "role" }));
            }
            minusTaps.Add((x, 'U'));
        }
        Bar("0VDC", 262, outgoing, [.. minusTaps]);
    }

    private static bool IsSensor(string kind) => kind is "sensor" or "optik" or "kapasitif";

    private static List<(string Address, Signal? Signal)> Slots(int start, int count, int part, List<string> addresses, List<Signal> signals)
    {
        var list = new List<(string, Signal?)>();
        for (var i = part * ChannelsPerPage; i < Math.Min(count, (part + 1) * ChannelsPerPage); i++)
        {
            var index = start + i;
            list.Add((addresses[index], index < signals.Count ? signals[index] : null));
        }
        return list;
    }

    /// <summary>PLC birimi sayfası için kara kutu: üstte girişler, altta çıkışlar (35 mm), sağda besleme, içinde kanal işlevleri.</summary>
    private string PlcSymbol(PlcUnit unit, int part, int parts, IReadOnlyList<(string Address, Signal? Signal)> inputs,
        IReadOnlyList<(string Address, Signal? Signal)> outputs)
    {
        var id = _symbolPrefix + DeviceBuilder.Slug(unit.Reference) + (parts > 1 ? "-" + N(part + 1) : "");
        var width = ChannelX(8) + 10;
        var pins = new List<ConnectionPoint>
        {
            Pin("L+", ChannelX(8), 0, PinDirection.Up, PinFunction.SupplyPositive),
            Pin("M", ChannelX(8), 50, PinDirection.Down, PinFunction.SupplyNegative),
        };
        var model = string.Join(" ", new[] { unit.Part.Marka, unit.Part.Model }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var prims = new List<SymbolPrimitive>
        {
            new RectPrimitive(0, 0, width, 50),
            Txt(-4, 25, model.Length > 0 ? model.ToUpper(TrCulture) : unit.Cpu ? "PLC CPU" : unit.Title, 4, 270),
        };
        if (unit.Cpu && part == 0)
        {
            pins.Add(Pin("ETH", 4, 50, PinDirection.Down, PinFunction.Communication));
        }
        for (var i = 0; i < inputs.Count; i++)
        {
            pins.Add(Pin(inputs[i].Address, ChannelX(i), 0, PinDirection.Up, PinFunction.Input, inputs[i].Address));
            prims.Add(Txt(ChannelX(i) + 1, 9, Lines(inputs[i].Signal?.Name ?? "YEDEK"), 2.2, left: true));
        }
        for (var i = 0; i < outputs.Count; i++)
        {
            pins.Add(Pin(outputs[i].Address, ChannelX(i), 50, PinDirection.Down, PinFunction.Output, outputs[i].Address));
            prims.Add(Txt(ChannelX(i) + 1, 34, Lines(outputs[i].Signal?.Name ?? "YEDEK"), 2.2, left: true));
        }
        prims.AddRange(pins.Select(p => new CirclePrimitive(p.X, p.Y, 0.7)));
        var def = new SymbolDefinition
        {
            Id = id,
            Name = $"{unit.Title} {model}".Trim() + (parts > 1 ? $" ({part + 1}/{parts})" : ""),
            Category = "PLC ve Otomasyon/Makine",
            Description = $"{unit.InCount} giriş, {unit.OutCount} çıkış",
            ReferencePrefix = unit.Cpu ? "CPU" : "MDL",
            Role = parts == 1 ? SymbolRole.Standalone : part == 0 ? SymbolRole.Main : SymbolRole.Contact,
            ReferencePosition = ReferencePosition.Left,
            Primitives = prims,
            ConnectionPoints = pins,
        };
        Register(def);
        return id;
    }

    /// <summary>İnverter kara kutusu: üstte L1 L2 L3, altta U V W, sağda TA TC (arıza rölesi), COM, FWD, REV.</summary>
    private string DriveSymbol()
    {
        var id = _symbolPrefix + "inverter";
        if (Doc.Symbols.Any(s => s.Id == id))
        {
            return id;
        }
        var pins = new List<ConnectionPoint>
        {
            Pin("L1", 5, 0, PinDirection.Up, PinFunction.Power), Pin("L2", 15, 0, PinDirection.Up, PinFunction.Power),
            Pin("L3", 25, 0, PinDirection.Up, PinFunction.Power),
            Pin("U", 5, 85, PinDirection.Down, PinFunction.Power), Pin("V", 15, 85, PinDirection.Down, PinFunction.Power),
            Pin("W", 25, 85, PinDirection.Down, PinFunction.Power),
            Pin("TA", 40, 10, PinDirection.Right), Pin("TC", 40, 15, PinDirection.Right),
            Pin("COM", 40, 30, PinDirection.Right, PinFunction.SupplyNegative), Pin("FWD", 40, 35, PinDirection.Right),
            Pin("REV", 40, 40, PinDirection.Right),
        };
        var prims = new List<SymbolPrimitive> { new RectPrimitive(0, 0, 40, 85), Txt(12, 42.5, "İNVERTER", 5, 270) };
        prims.AddRange(pins.Select(p => new CirclePrimitive(p.X, p.Y, 0.7)));
        Register(new SymbolDefinition
        {
            Id = id,
            Name = "İnverter (3 faz)",
            Category = "Motor ve Sürücü/Makine",
            Description = "TA-TC: arıza rölesi, FWD/REV: çalış, COM: ortak.",
            ReferencePrefix = "DRV",
            Role = SymbolRole.Standalone,
            ReferencePosition = ReferencePosition.Left,
            Primitives = prims,
            ConnectionPoints = pins,
        });
        return id;
    }

    private void Register(SymbolDefinition def)
    {
        def.Library = "Proje";
        Doc.Symbols.RemoveAll(s => s.Id == def.Id);
        Doc.Symbols.Add(def);
        ProjectSymbols.Register(Doc, _catalog);
    }

    private static ConnectionPoint Pin(string id, double x, double y, PinDirection d, PinFunction f = PinFunction.General, string? description = null)
    {
        var p = new ConnectionPoint(id, x, y, d, f);
        const double inset = 1.6;
        const double h = 1.8;
        (p.LabelX, p.LabelY, p.LabelAlign) = d switch
        {
            PinDirection.Up => (x + 1, y + inset + h / 2, TextAlign.Left),
            PinDirection.Down => (x + 1, y - inset - h / 2, TextAlign.Left),
            PinDirection.Right => (x - inset, y, TextAlign.Right),
            _ => (x + inset, y, TextAlign.Left),
        };
        p.LabelHeight = h;
        if (description is not null)
        {
            p.Description = description;
        }
        return p;
    }

    private static TextPrimitive Txt(double x, double y, string text, double h, double rotation = 0, bool left = false) =>
        new(x, y, text, h) { Rotation = rotation, LeftAligned = left };

    /// <summary>Kanal yazısı: kelimeler en çok 3 satıra, satır ~11 karakter.</summary>
    private static string Lines(string text)
    {
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length > 0 && current.Length + 1 + word.Length > 11)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = current.Length == 0 ? word : current + " " + word;
            }
        }
        if (current.Length > 0)
        {
            lines.Add(current);
        }
        return string.Join("\n", lines.Take(3));
    }

    // ───────────── HMI ─────────────

    private void HmiPage()
    {
        NewPage("HMI");
        Bar("+24VDC", 20, false, (90, 'D'));
        Bar("0VDC", 25, false, (100, 'D'));
        Put("iec.hmi", 100, 80, "-HMI", "OPERATÖR PANELİ");
        Part("-HMI", PartOf(_spec.Hmi, "hmi"));
        Link("PE", 110, 45, PinDirection.Down);
        Link("ETHERNET", 170, 70, PinDirection.Left);
    }

    // ───────────── kablo renkleri ─────────────

    private void MotorWireColors()
    {
        var network = _session.Network;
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
                    (DeviceObject a, _) when a.SymbolId == "iec.motor.3ph.pe" => MotorColor(w.From.PinId),
                    (_, DeviceObject b) when b.SymbolId == "iec.motor.3ph.pe" => MotorColor(w.To.PinId),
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
}
