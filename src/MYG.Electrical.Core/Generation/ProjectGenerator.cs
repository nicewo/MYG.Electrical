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
    private readonly Dictionary<string, int> _terminals = new(StringComparer.Ordinal);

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

        /// <summary>Tarifte verilen kart pin adı ("GPIO13"): sıradaki adresin yerine geçer.</summary>
        public string? Pin { get; init; }
    }

    /// <summary>Güç kaynağı; seri bağlıysa − ucu <see cref="Series"/> kaynağının + potansiyelidir.</summary>
    private sealed class Supply(string name, double volts, string voltage, string current, SpecPart part, string series)
    {
        public string Name { get; } = name;
        public double Volts { get; } = volts;
        public string Voltage { get; } = voltage;
        public string Current { get; } = current;
        public SpecPart Part { get; } = part;
        public string Series { get; } = series;
        public string Plus { get; set; } = "+24VDC";
        public string Minus { get; set; } = "0VDC";

        /// <summary>+ ucunun 0VDC'ye göre gerilimi (seri zincirde toplam).</summary>
        public double Top { get; set; }

        public bool Resolved { get; set; }
    }

    /// <summary>Röleyle çift yönlü DC motor (H-köprü): AÇ / KAPAT röleleri, limitler ve güvenlik röleleri.</summary>
    private sealed record DcMotor(string Name, string Voltage, string Supply, SpecPart Part, string KOpen, string KClose, Signal Open, Signal Close,
        Signal? OpenLimit, Signal? CloseLimit, string? KsOpen, string? KsClose, bool Interlock);

    /// <summary>230VAC aydınlatma devresi: sigorta + röle kontağı + armatür (bobin kartın/PLC'nin çıkışında).</summary>
    private sealed record LightCircuit(string Name, string Relay, SpecPart Part, SpecSignal Spec);

    private sealed record Drive(string Name, string Power, SpecPart Part, bool Reversible, Signal Fault, Signal Forward, Signal? Reverse);
    private sealed record DirectMotor(string Name, string Power, SpecPart Part, string Contactor, Signal Run);
    private sealed record HeaterGroup(string Name, int Count, string Power, bool Ssr, SpecPart Part, string Reference, Signal Run);

    private readonly List<Signal> _inputs = [];
    private readonly List<Signal> _outputs = [];
    private readonly List<Drive> _drives = [];
    private readonly List<DirectMotor> _direct = [];
    private readonly List<HeaterGroup> _heaters = [];
    private readonly List<DcMotor> _dc = [];
    private readonly List<LightCircuit> _lights = [];
    private List<Supply> _supplies = [];

    private GenerationResult Run()
    {
        var p = _spec.Proje;
        var name = Text(p.Ad, "Yeni Makine");
        // Yerleşim koordinatları A3'e göredir: proje A3 kurulur, A4 istenmişse sayfalar bitince yerleştirilir.
        var doc = ProjectDocument.CreateNew(name, CoverTemplate.Eplan(PageFormat.A3), PageFormat.A3);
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

        _supplies = PlanSupplies();
        PlanSignals();
        AssignAddresses(out var moduleCount);

        doc.Pages[0].Name = "KAPAK";
        _session.ActivePage = doc.Pages[1];
        doc.Pages[1].Name = "GİRİŞ GÜÇ";

        var powerPages = PlanPowerPages();
        if (SinglePhase && powerPages.Count > 0)
        {
            _warnings.Add("Besleme tek faz: 3 fazlı motor / ısıtıcı sayfaları R, S, T bağlantısıyla çizildi, beslemeyi kontrol edin.");
        }
        InputPower(powerPages.Count > 0, _drives.Count + _direct.Count > 0, _lights.Count > 0);
        for (var i = 0; i < powerPages.Count; i++)
        {
            powerPages[i](i < powerPages.Count - 1);
        }
        DcMotorPages();
        DcCoilPages();
        FieldPages();
        LightPages();
        PlcPages(moduleCount);
        foreach (var l in _lights)
        {
            Part(l.Relay, l.Part);
        }
        if (_spec.Hmi is not null)
        {
            HmiPage();
        }

        _session.NumberWires(renumberAll: true);
        MotorWireColors();
        if (!string.Equals(p.Kagit?.Trim(), "A3", StringComparison.OrdinalIgnoreCase))
        {
            FitToA4();
        }
        _session.ArrangeLabels(allPages: true);
        ProjectSymbols.Embed(doc, _catalog);
        _session.ActivePage = doc.Pages[0];

        var unitText = IsBoard ? "kontrol kartı" : $"{1 + moduleCount} PLC birimi" + (moduleCount > 0 ? $": CPU + {moduleCount} modül" : ": CPU");
        var summary = $"{doc.Pages.Count} sayfa: {_drives.Count} inverterli motor, {_direct.Count} direkt motor, " +
                      (_dc.Count > 0 ? $"{_dc.Count} DC motor, " : "") + $"{_heaters.Count} ısıtıcı grubu, " +
                      (_lights.Count > 0 ? $"{_lights.Count} aydınlatma devresi, " : "") +
                      $"{_inputs.Count} giriş, {_outputs.Count} çıkış ({unitText})" +
                      (_spec.Hmi is not null ? ", HMI" : "") + ".";
        return new GenerationResult(doc, _warnings, summary);
    }

    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Bu oranın altında küçülen sayfa okunması zor olduğundan uyarılır.</summary>
    private const double MinReadableRatio = 0.70;

    private void FitToA4()
    {
        // Kapağın A4 şablonu hazır: A3 kapağı küçültmek yerine o kullanılır.
        var cover = ProjectDocument.CreateNew(Doc.Project.Name, CoverTemplate.Eplan(PageFormat.A4), PageFormat.A4).Pages[0];
        cover.Name = Doc.Pages[0].Name;
        Doc.Pages[0] = cover;
        var result = _session.SetProjectPaper(PageFormat.A4);
        foreach (var page in result.Shrunk.Where(s => s.Ratio < MinReadableRatio))
        {
            _warnings.Add($"A4: '{page.Name}' sayfası {page.Ratio.ToString("0.00", TrCulture)} oranına küçültüldü.");
        }
        foreach (var page in result.NotFitting)
        {
            _warnings.Add($"A4: '{page}' sayfası sığmadı, A3 olarak bırakıldı.");
        }
    }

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
            var first = true;
            foreach (var n in Expand(Text(input.Ad, $"GİRİŞ {index}"), input.Adet))
            {
                _inputs.Add(new Signal(n.ToUpper(TrCulture), kind, input) { Pin = SignalPin(input, ref first) });
            }
        }

        index = 0;
        var dcInputs = new List<Signal>();
        var dcOutputs = new List<Signal>();
        foreach (var m in _spec.Motorlar)
        {
            index++;
            var mode = Key(m.YolVerme) switch
            {
                "direkt" or "direk" or "dol" or "kontaktor" => "direct",
                "inverter" or "surucu" or "vfd" or "" => "inverter",
                "dcrole" or "dc" or "dcmotor" or "role" => "dc",
                _ => Warn("inverter", $"'{m.Ad}': yol verme '{m.YolVerme?.Trim().ToLowerInvariant()}' tanınmadı, inverter çizildi."),
            };
            if (mode == "dc")
            {
                PlanDcMotor(m, index, dcInputs, dcOutputs);
                continue;
            }
            var direct = mode == "direct";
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
            var first = true;
            foreach (var n in Expand(Text(o.Ad, $"ÇIKIŞ {index}"), o.Adet))
            {
                var nameUp = n.ToUpper(TrCulture);
                var pin = SignalPin(o, ref first);
                if (kind == "lambarolesi")
                {
                    var k = Next("-K");
                    _outputs.Add(new Signal(nameUp, "coil", null) { CoilReference = k, Pin = pin });
                    _lights.Add(new LightCircuit(nameUp, k, PartOf(o, "role"), o));
                    continue;
                }
                _outputs.Add(new Signal(nameUp, kind, o) { Pin = pin });
            }
        }

        // DC motor sinyalleri başa: kart pin sırası (kapı 1 limitleri, kapı 2 limitleri, butonlar...) korunur
        _inputs.InsertRange(_phase is null ? 0 : 1, dcInputs);
        _outputs.InsertRange(0, dcOutputs);
    }

    /// <summary>Tarifteki pin adı; "adet" > 1 ise yalnız ilk kopyaya verilir (uyarıyla).</summary>
    private string? SignalPin(SpecSignal signal, ref bool first)
    {
        var pin = string.IsNullOrWhiteSpace(signal.Pin) ? null : signal.Pin.Trim();
        if (pin is not null && !first)
        {
            return null;
        }
        if (pin is not null && signal.Adet > 1)
        {
            _warnings.Add($"'{signal.Ad}': adet {signal.Adet} ama tek pin ({pin}) verilmiş; yalnız ilkine atandı.");
        }
        first = false;
        return pin;
    }

    /// <summary>
    /// Röleyle çift yön DC motor: AÇ ve KAPAT çıkışları (röle bobini), istenirse açık / kapalı limit girişleri ve
    /// limitlerin güvenlik röleleri. Röle etiketleri sırayla: AÇ, KAPAT, (güvenlik açık, güvenlik kapalı).
    /// </summary>
    private void PlanDcMotor(SpecMotor m, int index, List<Signal> inputs, List<Signal> outputs)
    {
        var supply = DcSupplyOf(m);
        var voltage = Text(m.Gerilim, _supplies.FirstOrDefault(s => s.Plus == supply)?.Top is { } top ? Volt(top) + "VDC" : "");
        if (m.Adet > 1 && m.Pinler.Count > 0)
        {
            _warnings.Add($"'{m.Ad}': adet {m.Adet} ama pinler tek motor için verilmiş; yalnız ilkine atandı.");
        }
        if (m.LimitGuvenlikRolesi && !m.Limitler)
        {
            _warnings.Add($"'{m.Ad}': limit güvenlik rölesi için \"limitler\": true gerekli; güvenlik rölesi çizilmedi.");
        }
        var first = true;
        foreach (var n in Expand(Text(m.Ad, $"MOTOR {index}"), m.Adet))
        {
            var usePins = first;
            first = false;
            string? P(string key) => usePins && m.Pinler.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
            var nameUp = n.ToUpper(TrCulture);
            var kOpen = Next("-K");
            var kClose = Next("-K");
            var open = new Signal($"{nameUp} AÇ", "link", null) { Pin = P("ac") };
            var close = new Signal($"{nameUp} KAPAT", "link", null) { Pin = P("kapat") };
            outputs.Add(open);
            outputs.Add(close);
            Signal? openLimit = null, closeLimit = null;
            string? ksOpen = null, ksClose = null;
            if (m.Limitler)
            {
                openLimit = new Signal($"{nameUp} AÇIK LİMİT", "link", null) { Pin = P("acikLimit") };
                closeLimit = new Signal($"{nameUp} KAPALI LİMİT", "link", null) { Pin = P("kapaliLimit") };
                inputs.Add(openLimit);
                inputs.Add(closeLimit);
                if (m.LimitGuvenlikRolesi)
                {
                    ksOpen = Next("-K");
                    ksClose = Next("-K");
                }
            }
            _dc.Add(new DcMotor(nameUp, voltage, supply, PartOf(m, "motor"), kOpen, kClose, open, close, openLimit, closeLimit, ksOpen, ksClose, m.Kilitleme));
        }
    }

    // ───────────── güç kaynakları ─────────────

    private bool SinglePhase
    {
        get
        {
            var g = (_spec.Besleme.Gerilim ?? "").Replace(" ", "").ToLowerInvariant();
            return g.StartsWith("1x", StringComparison.Ordinal) || g.Contains("1f", StringComparison.Ordinal) || g.Contains("monofaze", StringComparison.Ordinal) ||
                   ((g.Contains("230", StringComparison.Ordinal) || g.Contains("220", StringComparison.Ordinal)) && !g.Contains("400", StringComparison.Ordinal) && !g.StartsWith("3x", StringComparison.Ordinal));
        }
    }

    private bool IsBoard => Key(_spec.Plc.Tip) is "kart" or "board" or "kontrolkarti" or "esp" or "mcu";

    private static string Volt(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static double? ParseVolts(string? text)
    {
        var m = System.Text.RegularExpressions.Regex.Match((text ?? "").Replace(',', '.'), @"\d+(\.\d+)?");
        return m.Success ? double.Parse(m.Value, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>
    /// Güç kaynakları ve + / − potansiyelleri. İlk bağımsız kaynak +{V}VDC / 0VDC; diğer bağımsız kaynakların − ucu
    /// ortak 0VDC; seri kaynağın − ucu bağlandığı kaynağın + potansiyeli, + ucu toplam gerilim (+36VDC).
    /// </summary>
    private List<Supply> PlanSupplies()
    {
        var b = _spec.Besleme;
        if (b.GucKaynaklari.Count == 0)
        {
            var legacy = new Supply("KUMANDA", 24, Text(b.KumandaGerilimi, "24VDC"), (b.GucKaynagiAkim ?? "").Trim(), PartOf(b.GucKaynagi, "gucKaynagi"), "")
            {
                Top = ParseVolts(b.KumandaGerilimi) ?? 24,
                Resolved = true,
            };
            return [legacy];
        }
        var list = b.GucKaynaklari.Select((g, i) =>
        {
            var name = Text(g.Ad, $"PSU{i + 1}").ToUpper(TrCulture);
            var volts = ParseVolts(g.Gerilim) ?? Warn(24.0, $"'{name}': gerilim '{g.Gerilim}' okunamadı, 24VDC alındı.");
            return new Supply(name, volts, Text(g.Gerilim, Volt(volts) + "VDC"), (g.Akim ?? "").Trim(), PartOf(g, "gucKaynagi"), (g.SeriBaglanti ?? "").Trim());
        }).ToList();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string Unique(string name)
        {
            var n = name;
            for (var k = 2; !used.Add(n); k++)
            {
                n = $"{name}-{k}";
            }
            return n;
        }
        foreach (var s in list.Where(s => s.Series.Length == 0 || list.All(t => !string.Equals(t.Name, s.Series, StringComparison.OrdinalIgnoreCase) || t == s)))
        {
            if (s.Series.Length > 0)
            {
                _warnings.Add($"'{s.Name}': seri bağlı olduğu '{s.Series}' güç kaynağı bulunamadı; bağımsız çizildi.");
            }
            s.Top = s.Volts;
            s.Minus = "0VDC";
            s.Plus = Unique($"+{Volt(s.Volts)}VDC");
            s.Resolved = true;
        }
        for (var pass = 0; pass < list.Count; pass++)
        {
            foreach (var s in list.Where(s => !s.Resolved))
            {
                var target = list.First(t => string.Equals(t.Name, s.Series, StringComparison.OrdinalIgnoreCase));
                if (!target.Resolved)
                {
                    continue;
                }
                s.Top = target.Top + s.Volts;
                s.Minus = target.Plus;
                s.Plus = Unique($"+{Volt(s.Top)}VDC");
                s.Resolved = true;
            }
        }
        foreach (var s in list.Where(s => !s.Resolved))
        {
            _warnings.Add($"'{s.Name}': seri bağlantı döngüsü; bağımsız çizildi.");
            s.Top = s.Volts;
            s.Minus = "0VDC";
            s.Plus = Unique($"+{Volt(s.Volts)}VDC");
            s.Resolved = true;
        }
        if (list.Count > 3)
        {
            _warnings.Add($"{list.Count} güç kaynağı: giriş güç sayfasında en çok 3 kaynak rahat sığar.");
        }
        return list;
    }

    /// <summary>DC motorun + potansiyeli: "besleme" kaynak adı veya potansiyel, yoksa motor gerilimine eşit kaynak ucu.</summary>
    private string DcSupplyOf(SpecMotor m)
    {
        var b = (m.Besleme ?? "").Trim();
        if (b.Length > 0)
        {
            if (_supplies.FirstOrDefault(s => string.Equals(s.Name, b, StringComparison.OrdinalIgnoreCase)) is { } named)
            {
                return named.Plus;
            }
            if (ParseVolts(b) is { } bv && _supplies.FirstOrDefault(s => s.Top == bv) is { } byPotential)
            {
                return byPotential.Plus;
            }
        }
        if (ParseVolts(m.Gerilim) is { } v)
        {
            if (_supplies.FirstOrDefault(s => s.Top == v) is { } byVoltage)
            {
                return byVoltage.Plus;
            }
            return Warn($"+{Volt(v)}VDC", $"'{m.Ad}': {Volt(v)}VDC veren güç kaynağı yok; +{Volt(v)}VDC bağlantısı çizildi.");
        }
        return Warn(_supplies[0].Plus, $"'{m.Ad}': DC motor beslemesi belirtilmedi; {_supplies[0].Plus} kullanıldı.");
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
        ["yedek"] = "iec.contact.no",
    };

    private static readonly Dictionary<string, string> OutputSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["lamba"] = "iec.lamp", ["role"] = "iec.coil", ["valf"] = "iec.valve.solenoid", ["korna"] = "iec.horn",
        ["kontaktor"] = "iec.coil", ["genel"] = "iec.coil", ["lambarolesi"] = "iec.coil", ["yedek"] = "iec.coil",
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
            "spare" or "bos" or "rezerv" => "yedek",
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
            "lambarole" or "aydinlatma" or "aydinlatmarolesi" => "lambarolesi",
            "spare" or "bos" or "rezerv" => "yedek",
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
        if (IsBoard)
        {
            // Kontrol kartı: modül yok, kanal sayısı sinyallere göre büyür
            _cpuIn = Math.Clamp(Math.Max(_cpuIn, _inputs.Count), 0, 64);
            _cpuOut = Math.Clamp(Math.Max(_cpuOut, _outputs.Count), 0, 64);
        }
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
        ApplyPins(_inputs, _inAddresses);
        ApplyPins(_outputs, _outAddresses);
    }

    /// <summary>Pin adı verilen sinyallerin adresi pin adı olur (kutuda ve kablo numarasında görünür).</summary>
    private void ApplyPins(List<Signal> signals, List<string> addresses)
    {
        for (var i = 0; i < signals.Count && i < addresses.Count; i++)
        {
            if (signals[i].Pin is not { Length: > 0 } pin || addresses[i] == pin)
            {
                continue;
            }
            if (addresses.Contains(pin, StringComparer.OrdinalIgnoreCase))
            {
                _warnings.Add($"'{signals[i].Name}': pin {pin} başka sinyalde de var; sıradaki adres ({addresses[i]}) kullanıldı.");
                continue;
            }
            addresses[i] = pin;
            signals[i].Address = pin;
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
        var n = _terminals.GetValueOrDefault(strip) + 1;
        _terminals[strip] = n;
        t.TerminalNumber = N(n);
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

    private void InputPower(bool phasesOut, bool peOut, bool lightsOut)
    {
        var s = _spec.Besleme;
        var single = SinglePhase;
        if (single)
        {
            // 1x230VAC: ana sigorta 1P+N; L, N, PE baraları
            Pot("L", PotentialKind.L1, 40, 15, "230V");
            Pot("N", PotentialKind.N, 50, 15);
            Pot("PE", PotentialKind.PE, 70, 15);
            var main = Next("-F");
            Put("iec.mcb.1pn", 45, 35, main, string.IsNullOrWhiteSpace(s.AnaSalterAkim) ? "ANA SİGORTA" : $"ANA SİGORTA {s.AnaSalterAkim.Trim()}");
            Part(main, PartOf(s.AnaSalter, "anaSalter"));
            J(40, 55, "UR");
            J(50, 60, "UR");
            J(70, 65, "UR");
            if (_phase is not null)
            {
                _warnings.Add("Tek faz beslemede faz kontrol rölesi çizilmedi.");
            }
        }
        else
        {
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
        }

        var r = new List<double>();
        var sTaps = new List<double>();
        var t = new List<double>();
        var n = new List<double>();
        var pe = new List<double>();
        if (!single && _phase is not null)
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
        for (var i = 0; i < _supplies.Count; i++)
        {
            var px = SupplyX(i);
            r.Add(px - 10);
            n.Add(px);
            pe.Add(px + 10);
        }
        if (single)
        {
            TapBar(55, "L", lightsOut, r);
            TapBar(60, "N", lightsOut, n);
            TapBar(65, "PE", peOut, pe);
        }
        else
        {
            TapBar(55, "R", phasesOut || lightsOut, r);
            TapBar(60, "S", phasesOut, sTaps);
            TapBar(65, "T", phasesOut, t);
            TapBar(70, "N", lightsOut, n);
            TapBar(75, "PE", peOut, pe);
        }
        Supplies();
    }

    /// <summary>Güç kaynağı i'nin orta x'i: sağa yaslı, 80 mm aralıkla (tek kaynak 340).</summary>
    private double SupplyX(int i) => 340 - 80 * (_supplies.Count - 1 - i);

    /// <summary>
    /// Her kaynak için sigorta + güç kaynağı; çıkış uçları potansiyel başına bir yatay hatta (170, 175, 180...)
    /// toplanır ve sağdan sonraki sayfalara gider. Seri kaynağın − ucu alttakinin + hattına bağlanır.
    /// </summary>
    private void Supplies()
    {
        var lines = new List<(string Name, List<double> Xs)>();
        void Add(string name, double x)
        {
            var i = lines.FindIndex(l => l.Name == name);
            if (i < 0)
            {
                lines.Add((name, [x]));
            }
            else
            {
                lines[i].Xs.Add(x);
            }
        }
        var legacy = _spec.Besleme.GucKaynaklari.Count == 0;
        for (var i = 0; i < _supplies.Count; i++)
        {
            var sup = _supplies[i];
            var px = SupplyX(i);
            var f = Next("-F");
            Put("iec.mcb.1p", px - 10, 100, f, legacy ? "KUMANDA" : $"KUMANDA {sup.Name}");
            Part(f, PartOf(null, "sigorta"));
            var v = Next("-V");
            var text = sup.Voltage + (sup.Current.Length == 0 ? "" : " " + sup.Current) + (sup.Minus != "0VDC" ? " (SERİ)" : "");
            Put("iec.psu.24vdc", px, 145, v, legacy ? text : $"{sup.Name} {text}");
            Part(v, sup.Part);
            if (DeviceRegistry.Find(Doc, v) is { } rec)
            {
                rec.Properties["Çıkış"] = sup.Voltage;
                if (sup.Current.Length > 0)
                {
                    rec.Properties["Akım"] = sup.Current;
                }
            }
            Add(sup.Plus, px - 15);
            Add(sup.Minus, px + 5);
        }
        for (var i = 0; i < lines.Count; i++)
        {
            var y = 170 + 5 * i;
            var xs = lines[i].Xs.Order().ToList();
            for (var k = 0; k < xs.Count; k++)
            {
                J(xs[k], y, k == 0 ? "UR" : "LRU");
            }
            Link(lines[i].Name, OutX, y, PinDirection.Left);
        }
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

    // ───────────── DC motorlar (röleyle çift yön) ─────────────

    private const int DcPerPage = 4;

    /// <summary>
    /// DC motorlar (sayfada 4): motor sigortası (+ hattı), AÇ ve KAPAT rölelerinin C/O kontakları (H-köprü: iki röle
    /// bırakıkken motorun iki ucu 0V'ta, AÇ çekince M+ = +V, KAPAT çekince M− = +V), motor klemensleri -X2, saha motoru.
    /// </summary>
    private void DcMotorPages()
    {
        var chunks = _dc.Chunk(DcPerPage).ToList();
        for (var c = 0; c < chunks.Count; c++)
        {
            var chunk = chunks[c];
            NewPage(c == 0 ? "DC MOTORLAR" : $"DC MOTORLAR {c + 1}");
            var x0s = chunk.Select((_, k) => 50.0 + 80 * k).ToArray();
            var plus = chunk.Select(m => m.Supply).Distinct().ToList();
            for (var i = 0; i < plus.Count; i++)
            {
                var name = plus[i];
                Bar(name, 20 + 5 * i, c < chunks.Count - 1,
                    chunk.Select((m, k) => (m, k)).Where(x => x.m.Supply == name).Select(x => (x0s[x.k], 'D')).ToArray());
            }
            Bar("0VDC", 20 + 5 * plus.Count, true, x0s.Select(x => (x - 10, 'D')).ToArray());
            for (var k = 0; k < chunk.Length; k++)
            {
                var m = chunk[k];
                var x0 = x0s[k];
                var cOpen = x0 + 15;
                var cClose = x0 + 45;
                var mx = x0 + 30;
                var f = Next("-F");
                Put("iec.mcb.1p", x0, 55, f, $"{m.Name} MOTOR");
                Part(f, PartOf(null, "sigorta"));
                // +V (sigorta sonrası) rölelerin NO ucuna, 0V NC ucuna
                J(x0, 80, "UR");
                J(cOpen, 80, "LRD");
                J(cClose, 80, "LD");
                J(x0 - 10, 85, "UR");
                J(cOpen - 5, 85, "LRD");
                J(cClose - 5, 85, "LD");
                Put("iec.contact.co", cOpen, 110, m.KOpen, $"{m.Name} AÇ");
                Put("iec.contact.co", cClose, 110, m.KClose, $"{m.Name} KAPAT");
                // Ortak uçlar motor klemenslerine
                J(cOpen, 135, "UR");
                J(mx - 5, 135, "LD");
                J(cClose, 135, "UL");
                J(mx + 5, 135, "RD");
                Terminal("-X2", mx - 5, 150);
                Terminal("-X2", mx + 5, 150);
                var motor = Next("-M");
                Put("iec.motor.dc", mx, 175, motor, m.Voltage.Length == 0 ? m.Name : $"{m.Name} {m.Voltage}");
                Part(motor, m.Part);
                if (DeviceRegistry.Find(Doc, motor) is { } rec && m.Voltage.Length > 0)
                {
                    rec.Properties["Gerilim"] = m.Voltage;
                }
            }
        }
    }

    /// <summary>
    /// Röle bobinleri: kart/PLC çıkışı → (limit güvenlik rölesinin NC'si) → (karşı rölenin NC'si, kilitleme) → bobin → 0V.
    /// </summary>
    private void DcCoilPages()
    {
        var chunks = _dc.Chunk(DcPerPage).ToList();
        for (var c = 0; c < chunks.Count; c++)
        {
            NewPage(c == 0 ? "RÖLE BOBİNLERİ" : $"RÖLE BOBİNLERİ {c + 1}");
            var taps = new List<(double, char)>();
            var chunk = chunks[c];
            for (var k = 0; k < chunk.Length; k++)
            {
                var m = chunk[k];
                var x = 50.0 + 80 * k;
                CoilColumn(x, m.Open, m.KsOpen, m.OpenLimit?.Name, m.Interlock ? m.KClose : null, m.KOpen, $"{m.Name} AÇ");
                CoilColumn(x + 40, m.Close, m.KsClose, m.CloseLimit?.Name, m.Interlock ? m.KOpen : null, m.KClose, $"{m.Name} KAPAT");
                taps.Add((x, 'U'));
                taps.Add((x + 40, 'U'));
            }
            Bar("0VDC", 200, true, [.. taps]);
        }
    }

    private void CoilColumn(double x, Signal output, string? safety, string? limitName, string? interlock, string coil, string description)
    {
        Link(output.Address, x, 40, PinDirection.Down);
        var y = 60.0;
        if (safety is not null)
        {
            Put("iec.contact.nc", x, y, safety, $"{limitName} GÜVENLİK");
            y += 30;
        }
        if (interlock is not null)
        {
            // Röle 2 C/O: 1. kontak H-köprüde (11-12-14), 2. kontak kilitleme (21-22)
            var nc = Put("iec.contact.nc", x, y, interlock, "KİLİTLEME");
            nc.PinDesignations["11"] = "21";
            nc.PinDesignations["12"] = "22";
            y += 30;
        }
        Put("iec.coil", x, y, coil, description);
        Part(coil, PartOf(null, "role"));
    }

    // ───────────── saha ─────────────

    private const int FieldPerPage = 7;

    /// <summary>
    /// Saha sinyalleri: +24VDC → saha klemensi -X3 → limit switch → -X3 → kart/PLC girişi (sayfa bağlantısı) ve
    /// istenirse limit güvenlik rölesinin bobini → 0VDC.
    /// </summary>
    private void FieldPages()
    {
        var limits = _dc.SelectMany(m => new[] { (Signal: m.OpenLimit, Relay: m.KsOpen), (Signal: m.CloseLimit, Relay: m.KsClose) })
            .Where(x => x.Signal is not null).ToList();
        var chunks = limits.Chunk(FieldPerPage).ToList();
        var limitPart = _spec.Markalar.ContainsKey("limit") ? "limit" : "sensor";
        for (var c = 0; c < chunks.Count; c++)
        {
            NewPage(c == 0 ? "SAHA SİNYALLERİ" : $"SAHA SİNYALLERİ {c + 1}");
            var plus = new List<(double, char)>();
            var minus = new List<(double, char)>();
            var chunk = chunks[c];
            for (var i = 0; i < chunk.Length; i++)
            {
                var (signal, relay) = chunk[i];
                var x = 50.0 + 45 * i;
                plus.Add((x, 'D'));
                Terminal("-X3", x, 40);
                var b = Next("-B");
                Put("iec.limitswitch", x, 65, b, signal!.Name);
                Part(b, PartOf(null, limitPart));
                Terminal("-X3", x, 90);
                if (relay is not null)
                {
                    J(x, 110, "URD");
                    Link(signal.Address, x + 15, 110, PinDirection.Left);
                    Put("iec.coil", x, 135, relay, $"{signal.Name} GÜVENLİK");
                    Part(relay, PartOf(null, "role"));
                    minus.Add((x, 'U'));
                }
                else
                {
                    Link(signal.Address, x, 115, PinDirection.Up);
                }
            }
            Bar("+24VDC", 20, true, [.. plus]);
            if (minus.Count > 0)
            {
                Bar("0VDC", 200, true, [.. minus]);
            }
        }
    }

    // ───────────── aydınlatma ─────────────

    /// <summary>230VAC aydınlatma (sayfada 6): sigorta, lamba rölesinin NO kontağı, klemens -X4, armatür.</summary>
    private void LightPages()
    {
        var chunks = _lights.Chunk(6).ToList();
        var line = SinglePhase ? "L" : "R";
        for (var c = 0; c < chunks.Count; c++)
        {
            NewPage(c == 0 ? "AYDINLATMA" : $"AYDINLATMA {c + 1}");
            var chunk = chunks[c];
            var xs = chunk.Select((_, i) => 60.0 + 50 * i).ToArray();
            var more = c < chunks.Count - 1;
            Bar(line, 20, more, xs.Select(x => (x, 'D')).ToArray());
            Bar("N", 25, more, xs.Select(x => (x + 10, 'D')).ToArray());
            for (var i = 0; i < chunk.Length; i++)
            {
                var l = chunk[i];
                var x = xs[i];
                var lamp = l.Name.Replace(" RÖLESİ", "", StringComparison.Ordinal).Replace(" ROLESI", "", StringComparison.Ordinal);
                var f = Next("-F");
                Put("iec.mcb.1p", x, 55, f, lamp);
                Part(f, PartOf(null, "sigorta"));
                Put("iec.contact.no", x, 90, l.Relay, lamp);
                Terminal("-X4", x, 120);
                Terminal("-X4", x + 10, 120);
                var e = Next("-E");
                Put("iec.light", x + 5, 145, e, lamp);
                Part(e, PartOf(null, "armatur"));
            }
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
            IsBoard
                ? new("-A1", "KONTROL KARTI", PartOf(_spec.Plc, "kart"), 0, _cpuIn, 0, _cpuOut, true)
                : new("CPU", "CPU", PartOf(_spec.Plc, "plc"), 0, _cpuIn, 0, _cpuOut, true),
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
        var title = unit.Cpu ? IsBoard ? "KONTROL KARTI" : "CPU PLC" : unit.Title;
        NewPage(parts > 1 ? $"{title} ({part + 1}/{parts})" : title);
        var inSlots = Slots(unit.InStart, unit.InCount, part, _inAddresses, _inputs);
        var outSlots = Slots(unit.OutStart, unit.OutCount, part, _outAddresses, _outputs);
        var symbol = PlcSymbol(unit, part, parts, inSlots, outSlots);
        var supply = PlcX + ChannelX(8);

        // Üst: +24 VDC barası (girişler ve modül beslemesi)
        var plusTaps = new List<(double, char)> { (supply, 'D') };
        for (var i = 0; i < inSlots.Count; i++)
        {
            if (inSlots[i].Signal is { Linked: false } s && s.Kind != "yedek")
            {
                plusTaps.Add((IsSensor(s.Kind) ? Ch(i) - 20 : Ch(i), 'D'));
            }
        }
        Bar("+24VDC", 20, outgoing, [.. plusTaps]);

        var box = Put(symbol, PlcX, PlcY, unit.Reference);
        // Kanal işlevleri pin işlev yazısı olarak (yerinde düzenlenebilir); boş kanal YEDEK
        box.PinTexts = inSlots.Concat(outSlots).ToDictionary(x => x.Address, x => x.Signal?.Name ?? "YEDEK");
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
            if (inSlots[i].Signal is not { } s || s.Kind == "yedek")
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
            if (outSlots[i].Signal is not { } s || s.Kind == "yedek")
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
            Txt(-4, 25, model.Length > 0 ? model.ToUpper(TrCulture) : unit.Cpu ? IsBoard ? "KONTROL KARTI" : "PLC CPU" : unit.Title, 4, 270),
        };
        if (unit.Cpu && part == 0 && !IsBoard)
        {
            pins.Add(Pin("ETH", 4, 50, PinDirection.Down, PinFunction.Communication));
        }
        for (var i = 0; i < inputs.Count; i++)
        {
            pins.Add(Pin(inputs[i].Address, ChannelX(i), 0, PinDirection.Up, PinFunction.Input, inputs[i].Address));
        }
        for (var i = 0; i < outputs.Count; i++)
        {
            pins.Add(Pin(outputs[i].Address, ChannelX(i), 50, PinDirection.Down, PinFunction.Output, outputs[i].Address));
        }
        prims.AddRange(pins.Select(p => new CirclePrimitive(p.X, p.Y, 0.7)));
        var def = new SymbolDefinition
        {
            Id = id,
            Name = $"{unit.Title} {model}".Trim() + (parts > 1 ? $" ({part + 1}/{parts})" : ""),
            Category = IsBoard && unit.Cpu ? "PLC ve Otomasyon/Kontrol kartı" : "PLC ve Otomasyon/Makine",
            Description = $"{unit.InCount} giriş, {unit.OutCount} çıkış",
            ReferencePrefix = unit.Cpu ? IsBoard ? "A" : "CPU" : "MDL",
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
