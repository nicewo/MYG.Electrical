using System.Collections.ObjectModel;
using System.Globalization;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.App.Services;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Sağ panel: seçili nesne, yoksa sayfa ve proje (kapak/antet) özellikleri.</summary>
public sealed class PropertiesViewModel(IDialogService dialogs, Action<ImageObject> editImage, Action fileImagesChanged,
    Action<DeviceObject> openDevice, Action openCoverTemplates, Action<DeviceObject>? openChannels = null,
    Action<PageFormat>? setProjectPaper = null) : ObservableObject
{
    private static readonly IReadOnlyList<string> Rotations = ["0", "90", "180", "270"];
    private static readonly IReadOnlyList<string> Formats = Enum.GetNames<PageFormat>();
    private static readonly Dictionary<PageOrientation, string> OrientationNames = new()
    {
        [PageOrientation.Landscape] = "Yatay",
        [PageOrientation.Portrait] = "Dikey",
    };
    private static readonly Dictionary<PageType, string> PageTypeNames = new()
    {
        [PageType.Cover] = "Kapak",
        [PageType.Schematic] = "Şema",
        [PageType.PanelLayout] = "Pano yerleşimi",
    };

    private static readonly Dictionary<Core.Rendering.TextAlign, string> AlignNames = new()
    {
        [Core.Rendering.TextAlign.Left] = "Sol",
        [Core.Rendering.TextAlign.Center] = "Orta",
        [Core.Rendering.TextAlign.Right] = "Sağ",
    };

    private EditorSession? _session;
    private string _header = string.Empty;

    public ObservableCollection<PropertyRow> Rows { get; } = [];

    /// <summary>Satır kurucularının hedefi: normalde <see cref="Rows"/>, çoklu seçimde nesne başına geçici liste.</summary>
    private IList<PropertyRow> Out => (IList<PropertyRow>?)_capture ?? Rows;
    private List<PropertyRow>? _capture;

    public string Header
    {
        get => _header;
        private set => SetField(ref _header, value);
    }

    public void Attach(EditorSession? session)
    {
        if (_session is not null)
        {
            _session.SelectionChanged -= OnSelectionChanged;
            _session.SceneChanged -= OnSceneChanged;
            _session.ActivePageChanged -= OnSelectionChanged;
        }
        _session = session;
        if (session is not null)
        {
            session.SelectionChanged += OnSelectionChanged;
            session.SceneChanged += OnSceneChanged;
            session.ActivePageChanged += OnSelectionChanged;
        }
        Rebuild();
    }

    private void OnSelectionChanged(object? sender, EventArgs e) => Rebuild();

    private void OnSceneChanged(object? sender, SceneChangedEventArgs e)
    {
        foreach (var row in Rows)
        {
            row.Refresh();
        }
    }

    private void Rebuild()
    {
        Rows.Clear();
        if (_session is null)
        {
            Header = string.Empty;
            return;
        }
        var selected = _session.SelectedObjects;
        switch (selected.Count)
        {
            case 0 when _session.SelectedWire is not null:
                BuildWireRows();
                break;
            case 0:
                Header = "Sayfa ve Proje";
                BuildPageRows(_session.ActivePage);
                if (_session.ActivePage.Type == PageType.Cover)
                {
                    BuildCoverRows(_session.ActivePage);
                }
                BuildProjectRows(_session.Document.Project);
                break;
            case 1:
                BuildObjectRows(selected[0]);
                break;
            default:
                BuildMultiRows(selected);
                break;
        }
    }

    // ---------- Çoklu seçim ----------

    /// <summary>
    /// Seçili nesnelerin ortak, düzenlenebilir özellikleri. Aynı değerler yazılır, farklıysa "*"; değişiklik hepsine
    /// tek geri alma adımında uygulanır.
    /// </summary>
    private void BuildMultiRows(IReadOnlyList<DrawingObject> selected)
    {
        var s = _session!;
        var perObject = new List<IReadOnlyList<PropertyRow>>();
        var kinds = new List<string>();
        foreach (var obj in selected)
        {
            _capture = [];
            try
            {
                BuildObjectRows(obj);
                perObject.Add(_capture);
                kinds.Add(Header.Split(' ', 2)[0]);
            }
            finally
            {
                _capture = null;
            }
        }
        var summary = string.Join(", ", kinds.GroupBy(k => k).Select(g => $"{g.Count()} {g.Key}"));
        Header = $"{selected.Count} nesne seçili ({summary})";
        var merged = MultiSelection.Merge(perObject, s.BeginBatch);
        if (merged.Count == 0)
        {
            Rows.Add(new TextRow("Bilgi", () => "Seçili nesnelerin ortak özelliği yok.", null));
        }
        foreach (var row in merged)
        {
            Rows.Add(row);
        }
        Rows.Add(new TextRow("İpucu", () => "* = değerler farklı. Yazdığınız değer hepsine uygulanır (tek Geri Al). Taşı: sürükle · Döndür: R · Sil: Del", null));
    }

    // ---------- Nesne ----------

    private void BuildObjectRows(DrawingObject obj)
    {
        var s = _session!;
        void Set<T>(string name, Func<T> get, Action<T> set, T value) => s.SetProperty(obj, name, get, set, value);
        NumberRow Num(string label, Func<double> get, Action<double> set) => new(label, get, v => Set(label, get, set, v));

        switch (obj)
        {
            case DeviceObject d:
                var def = s.Catalog.Find(d.SymbolId);
                Header = $"Cihaz {d.Reference}";
                Out.Add(new ButtonRow("Cihaz özellikleri… (çift tık)", () => openDevice(d)));
                Out.Add(new TextRow("Tanım", () => d.Reference, v => s.RenameReference(d, v)));
                Out.Add(new TextRow("Sembol", () => def?.Name ?? d.SymbolId, null));
                Out.Add(new TextRow("İşlev metni", () => d.Description, v => Set("İşlev metni", () => d.Description, x => d.Description = x, v.Trim())));
                if (Core.Devices.TerminalStrips.IsTerminal(d))
                {
                    AddTerminalRows(d);
                }
                AddSymbolTransformRows(d, Num);
                AddLabelRows(d);
                AddDeviceRecordRows(d);
                // PLC kanalları: pin kodu ve işlevi (EPLAN kutusundaki gibi kutunun içinde yazılır)
                var io = d.ConnectionPoints.Where(c => c.Function is PinFunction.Input or PinFunction.Output || d.PinText(c.Id).Length > 0).ToList();
                if (io.Count > 0)
                {
                    Out.Add(new SectionRow("Pin işlevleri (kutuda yazılır; \"|\" ile satır böl)"));
                    if (openChannels is not null && Core.Plc.PlcChannels.HasChannels(d))
                    {
                        Out.Add(new ButtonRow("Kanal tablosu… (Excel'den yapıştır)", () => openChannels(d)));
                    }
                    foreach (var c in io)
                    {
                        var pinId = c.Id;
                        Out.Add(new TextRow(d.PinLabel(pinId), () => d.PinText(pinId), v => s.SetPinText(d, pinId, v)));
                    }
                }
                Out.Add(new SectionRow("Bağlantı noktaları"));
                foreach (var pin in d.ConnectionPoints)
                {
                    var p = pin;
                    Out.Add(new TextRow(d.PinLabel(p.Id), () => DescribePin(d, p), null));
                }
                break;

            case PotentialObject pot:
                Header = $"Potansiyel {pot.Name}";
                Out.Add(new TextRow("Ad", () => pot.Name, v => SetPotentialName(pot, v.Trim())));
                Out.Add(new ChoiceRow("Tür", PotentialKindNames.Values.ToList(), () => PotentialKindNames[pot.PotentialKind],
                    v => Set("Potansiyel türü", () => pot.PotentialKind, x => pot.PotentialKind = x, PotentialKindNames.First(k => k.Value == v).Key)));
                Out.Add(new TextRow("Gerilim", () => pot.Voltage, v => Set("Gerilim", () => pot.Voltage, x => pot.Voltage = x, v.Trim())));
                Out.Add(new TextRow("Açıklama", () => pot.Description, v => Set("Açıklama", () => pot.Description, x => pot.Description = x, v.Trim())));
                AddConnectorTransformRows(pot, Num);
                Out.Add(new TextRow("Not", () => "Renk yalnızca görsel yardımdır; potansiyel adı ve türü ayrıca saklanır.", null));
                break;

            case DevicePinObject pin:
                Header = $"Pin {pin.Name}";
                Out.Add(new TextRow("Bağlantı adı", () => pin.Name, v => Set("Bağlantı adı", () => pin.Name, x => pin.Name = x, v.Trim())));
                Out.Add(new ChoiceRow("İşlev", PinNameViewModel.AllFunctions.Select(f => f.Text).ToList(),
                    () => PinNameViewModel.AllFunctions.FirstOrDefault(f => f.Value == pin.Function)?.Text ?? "Genel",
                    v => Set("Pin işlevi", () => pin.Function, x => pin.Function = x, PinNameViewModel.AllFunctions.First(f => f.Text == v).Value)));
                Out.Add(new TextRow("Açıklama", () => pin.Description, v => Set("Açıklama", () => pin.Description, x => pin.Description = x, v.Trim())));
                AddConnectorTransformRows(pin, Num);
                AddPinTextRows(pin);
                Out.Add(new TextRow("Not", () => "Kutu ve pinleri seçip Ekle → Cihaz tasarımı → Seçimden cihaz oluştur.", null));
                break;

            case PageLinkObject link:
                Header = $"Sayfa bağlantısı {link.Name}";
                Out.Add(new TextRow("Ad", () => link.Name, v => Set("Bağlantı adı", () => link.Name, x => link.Name = x, v.Trim())));
                Out.Add(new TextRow("Açıklama", () => link.Description, v => Set("Açıklama", () => link.Description, x => link.Description = x, v.Trim())));
                Out.Add(new ChoiceRow("Yazı yeri", LinkTextSideNames.Values.ToList(), () => LinkTextSideNames[link.TextSide],
                    v => Set("Yazı yeri", () => link.TextSide, x => link.TextSide = x, LinkTextSideNames.First(k => k.Value == v).Key)));
                Out.Add(new TextRow("Karşı uç", () => DescribeLinkTargets(link), null));
                Out.Add(new TextRow("Potansiyel", () => DescribePotential(s.Network.PotentialOf(link.Pin.Ref)), null));
                AddConnectorTransformRows(link, Num);
                break;

            case SymbolObject sym:
                Header = "Sembol";
                Out.Add(new TextRow("Sembol", () => s.Catalog.Find(sym.SymbolId)?.Name ?? sym.SymbolId, null));
                AddSymbolTransformRows(sym, Num);
                break;

            case LineObject l:
                Header = "Çizgi";
                Out.Add(Num("X1", () => l.X1, v => l.X1 = v));
                Out.Add(Num("Y1", () => l.Y1, v => l.Y1 = v));
                Out.Add(Num("X2", () => l.X2, v => l.X2 = v));
                Out.Add(Num("Y2", () => l.Y2, v => l.Y2 = v));
                Out.Add(Num("Kalınlık", () => l.Thickness, v => l.Thickness = Math.Max(0.05, v)));
                Out.Add(new NumberRow("Uzunluk", () => l.Start.DistanceTo(l.End), null));
                break;

            case CableObject cbl:
            {
                Header = $"Kablo {cbl.Reference}";
                TextRow Str(string label, Func<string> get, Action<string> set) => new(label, get, v => Set(label, get, set, v.Trim()));
                Out.Add(Str("Etiket", () => cbl.Reference, v => cbl.Reference = v));
                Out.Add(Str("Kablo tipi", () => cbl.CableType, v => cbl.CableType = v));
                Out.Add(Num("Damar sayısı", () => cbl.Cores, v => cbl.Cores = Math.Clamp((int)Math.Round(v), 1, 99)));
                Out.Add(new BoolRow("Yeşil-sarı damarlı (G)", () => cbl.HasPe, v => Set("Yeşil-sarı", () => cbl.HasPe, x => cbl.HasPe = x, v)));
                Out.Add(Str("Kesit (mm²)", () => cbl.CrossSection, v => cbl.CrossSection = v));
                Out.Add(new BoolRow("Ekranlı (CY)", () => cbl.Shielded, v => Set("Ekranlı", () => cbl.Shielded, x => cbl.Shielded = x, v)));
                Out.Add(new ChoiceRow("Damar adları", ["Renkli (BN BK GY…)", "Numaralı (1 2 3…)"],
                    () => cbl.CoreScheme == CableCoreScheme.Colors ? "Renkli (BN BK GY…)" : "Numaralı (1 2 3…)",
                    v => Set("Damar adları", () => cbl.CoreScheme, x => cbl.CoreScheme = x, v.StartsWith("Renkli", StringComparison.Ordinal) ? CableCoreScheme.Colors : CableCoreScheme.Numbers)));
                Out.Add(Str("Uzunluk (m)", () => cbl.Length, v => cbl.Length = v));
                Out.Add(Str("Nereden", () => cbl.FromText, v => cbl.FromText = v));
                Out.Add(Str("Nereye", () => cbl.ToText, v => cbl.ToText = v));
                Out.Add(Str("Açıklama", () => cbl.Description, v => cbl.Description = v));
                var page = s.Document.Pages.FirstOrDefault(p => p.Objects.Contains(cbl)) ?? s.ActivePage;
                var cores = Core.Network.CableCores.Of(s.Document, s.Network, page, cbl);
                Out.Add(new SectionRow($"Damarlar ({cbl.Specification}: {cores.Count(c => !c.IsSpare)} kullanılan, {cores.Count(c => c.IsSpare)} yedek)"));
                foreach (var core in cores)
                {
                    var target = core.Wire is null ? "yedek" : $"{Core.Reports.ProjectReports.EndName(s.Document, core.Wire.From)} → {Core.Reports.ProjectReports.EndName(s.Document, core.Wire.To)}";
                    Out.Add(new TextRow(core.Name, () => target, null));
                }
                Out.Add(Num("X1", () => cbl.X1, v => cbl.X1 = v));
                Out.Add(Num("Y1", () => cbl.Y1, v => cbl.Y1 = v));
                Out.Add(Num("X2", () => cbl.X2, v => cbl.X2 = v));
                Out.Add(Num("Y2", () => cbl.Y2, v => cbl.Y2 = v));
                break;
            }

            case RectangleObject r:
                Header = "Dikdörtgen";
                Out.Add(Num("X", () => r.X, v => r.X = v));
                Out.Add(Num("Y", () => r.Y, v => r.Y = v));
                Out.Add(Num("Genişlik", () => r.Width, v => r.Width = Math.Max(0, v)));
                Out.Add(Num("Yükseklik", () => r.Height, v => r.Height = Math.Max(0, v)));
                Out.Add(Num("Kalınlık", () => r.Thickness, v => r.Thickness = Math.Max(0.05, v)));
                Out.Add(new BoolRow("Kesikli (cihaz kutusu)", () => r.Dashed, v => Set("Kesikli", () => r.Dashed, x => r.Dashed = x, v)));
                if (r.IsDeviceBox)
                {
                    Header = "Cihaz kutusu (tasarım)";
                    Out.Add(new SectionRow("Cihaz kutusu"));
                    Out.Add(new TextRow("Cihaz tanımı", () => r.DeviceReference,
                        v => Set("Kutu tanımı", () => r.DeviceReference, x => r.DeviceReference = x, EditorSession.NormalizeReference(v))));
                    Out.Add(new TextRow("Açıklama", () => r.DeviceDescription, v => Set("Kutu açıklaması", () => r.DeviceDescription, x => r.DeviceDescription = x, v.Trim())));
                    Out.Add(new TextRow("İpucu", () => "Köşedeki yazılara çift tıklayıp yerinde de yazabilirsiniz. Pinleri ekleyip hepsini seçin → Seçimden cihaz oluştur: cihaz bu tanım ve açıklamayı alır.", null));
                }
                break;

            case TextObject t:
                Header = "Metin";
                Out.Add(new TextRow("Metin", () => t.Text, v => Set("Metin", () => t.Text, x => t.Text = x, v)));
                Out.Add(Num("X", () => t.X, v => t.X = v));
                Out.Add(Num("Y", () => t.Y, v => t.Y = v));
                Out.Add(Num("Yükseklik", () => t.Height, v => t.Height = Math.Max(0.5, v)));
                Out.Add(new ChoiceRow("Hizalama", AlignNames.Values.ToList(), () => AlignNames[t.Align],
                    v => Set("Hizalama", () => t.Align, x => t.Align = x, AlignNames.First(k => k.Value == v).Key)));
                Out.Add(new BoolRow("Kalın", () => t.Bold, v => Set("Kalın", () => t.Bold, x => t.Bold = x, v)));
                Out.Add(new ChoiceRow("Yön", RotationNames, () => RotationName(t.Rotation),
                    v => Set("Yazı yönü", () => t.Rotation, x => t.Rotation = x, RotationOf(v))));
                Out.Add(new TextRow("İpucu", () => "Boyut: seçim çerçevesinin sağ alt tutamacını sürükleyin. Yön: R tuşu da döndürür.", null));
                break;

            case FieldObject f:
                Header = "Bilgi alanı";
                var fieldLabels = TitleBlockFields.Placeable.Select(x => x.Label).ToList();
                Out.Add(new ChoiceRow("Alan", fieldLabels, () => TitleBlockFields.LabelOf(f.Field),
                    v => Set("Bilgi alanı", () => f.Field, x => f.Field = x, TitleBlockFields.Placeable.First(x => x.Label == v).Key)));
                Out.Add(new TextRow("Değer", () => f.IsLogo ? s.Document.Project.LogoPath : TitleBlockFields.ResolveField(s.Document, s.ActivePage, f.Field), null));
                Out.Add(new BoolRow("Görünür", () => f.Visible, v => Set("Görünür", () => f.Visible, x => f.Visible = x, v)));
                if (!f.IsLogo)
                {
                    Out.Add(new BoolRow("Etiketi yaz", () => f.ShowLabel, v => Set("Etiketi yaz", () => f.ShowLabel, x => f.ShowLabel = x, v)));
                    Out.Add(new TextRow("Etiket", () => f.Label, v => Set("Etiket", () => f.Label, x => f.Label = x, v.Trim())));
                    Out.Add(new BoolRow("Kalın", () => f.Bold, v => Set("Kalın", () => f.Bold, x => f.Bold = x, v)));
                }
                Out.Add(Num(f.IsLogo ? "Logo boyu" : "Yazı boyu", () => f.Height, v => f.Height = Math.Clamp(v, 0.5, 200)));
                Out.Add(new ChoiceRow("Hizalama", AlignNames.Values.ToList(), () => AlignNames[f.Align],
                    v => Set("Hizalama", () => f.Align, x => f.Align = x, AlignNames.First(k => k.Value == v).Key)));
                Out.Add(Num("X", () => f.X, v => f.X = v));
                Out.Add(Num("Y", () => f.Y, v => f.Y = v));
                Out.Add(new TextRow("İpucu", () => "Değer proje bilgisinden gelir (boş sayfa seçiliyken sağ panel). Boyut: sağ alt tutamaç.", null));
                break;

            case ImageObject img:
                Header = "Resim";
                var source = s.Document.FindResource(img.SourceResourceId);
                Out.Add(new TextRow("Kaynak", () => source?.FileName ?? "(bulunamadı)", null));
                Out.Add(Num("X", () => img.X, v => img.X = v));
                Out.Add(Num("Y", () => img.Y, v => img.Y = v));
                Out.Add(Num("Genişlik", () => img.Width, v => img.Width = Math.Max(1, v)));
                Out.Add(Num("Yükseklik", () => img.Height, v => img.Height = Math.Max(1, v)));
                Out.Add(new TextRow("Saydamlık", () => img.TransparencyEnabled
                    ? string.Create(CultureInfo.CurrentCulture, $"#{img.TransparentColor & 0xFFFFFF:X6} · hassasiyet {img.Tolerance:0}")
                    : "Kapalı", null));
                Out.Add(new ButtonRow("Resim ayarları…", () => editImage(img)));
                break;

            case JunctionObject j:
                Header = ShapeNames[j.Shape];
                Out.Add(new ChoiceRow("Şekil", ShapeNames.Values.ToList(), () => ShapeNames[j.Shape],
                    v => Set("Şekil", () => j.Shape, x => j.Shape = x, ShapeNames.First(k => k.Value == v).Key)));
                Out.Add(new ChoiceRow("Yön (°)", Rotations, () => j.Rotation.ToString(CultureInfo.InvariantCulture),
                    v => Set("Yön", () => j.Rotation, x => j.Rotation = x, double.Parse(v, CultureInfo.InvariantCulture))));
                Out.Add(new TextRow("Bağlantılar", () => DescribeDirections(j), null));
                Out.Add(Num("X", () => j.X, v => j.X = v));
                Out.Add(Num("Y", () => j.Y, v => j.Y = v));
                Out.Add(Num("Boyut", () => j.Size, v => j.Size = Math.Max(0.2, v)));
                Out.Add(new BoolRow("Görünür", () => j.Visible, v => Set("Görünür", () => j.Visible, x => j.Visible = x, v)));
                break;
        }
    }

    private static readonly Dictionary<LabelPlacement, string> PlacementNames = new()
    {
        [LabelPlacement.Auto] = "Otomatik",
        [LabelPlacement.Right] = "Sağ",
        [LabelPlacement.Left] = "Sol",
        [LabelPlacement.Top] = "Üst",
        [LabelPlacement.Bottom] = "Alt",
        [LabelPlacement.Corner] = "Köşe (kutu içi)",
        [LabelPlacement.Hidden] = "Gizli",
    };

    private static readonly IReadOnlyList<string> RotationNames = ["Yatay (0°)", "Dikey ↓ (90°)", "Ters (180°)", "Dikey ↑ (270°)"];

    private static string RotationName(double degrees) =>
        RotationNames[(int)(Math.Round(Core.Rendering.TextRotation.Normalize(degrees) / 90) % 4)];

    private static double RotationOf(string name) => Math.Max(0, RotationNames.ToList().IndexOf(name)) * 90.0;

    /// <summary>Tasarım pininin ad ve açıklama yazı boyları; son ayar sonraki pinlere de geçer.</summary>
    private void AddPinTextRows(DevicePinObject pin)
    {
        var s = _session!;
        var layout = s.Annotations;
        void Change(Func<PinTextStyle, PinTextStyle> change) => s.SetPinTextStyle(pin, pin.TextStyle, change(pin.TextStyle));
        Out.Add(new SectionRow("Pin yazıları"));
        Out.Add(new NumberRow("Ad yazı boyu (mm)", () => layout.DesignPinName(pin).Height,
            v => Change(t => t with { NameHeight = TextSettings.Clamp(v) })));
        Out.Add(new NumberRow("Açıklama yazı boyu (mm)", () => pin.DescriptionHeight ?? s.Document.Settings.Text.DescriptionHeight,
            v => Change(t => t with { DescriptionHeight = TextSettings.Clamp(v) })));
        Out.Add(new ChoiceRow("Ad yönü", RotationNames, () => RotationName(pin.NameRotation),
            v => Change(t => t with { NameRotation = RotationOf(v) })));
        Out.Add(new ChoiceRow("Açıklama yönü", RotationNames, () => RotationName(pin.DescriptionRotation),
            v => Change(t => t with { DescriptionRotation = RotationOf(v) })));
        Out.Add(new ButtonRow("Yazı yerlerini varsayılana al", () => Change(t => t with { NameX = null, NameY = null, DescriptionX = null, DescriptionY = null })));
        Out.Add(new TextRow("İpucu", () => "Adı ve açıklamayı fareyle tutup taşıyın; yazının üstündeyken Ctrl+R döndürür. Son ayar, aynı yöndeki sonraki pinlere de uygulanır.", null));
    }

    /// <summary>Klemens: blok içi numara ve köprüler.</summary>
    private void AddTerminalRows(DeviceObject d)
    {
        var s = _session!;
        Out.Add(new SectionRow($"Klemens {Core.Devices.TerminalStrips.Designation(d)}"));
        Out.Add(new TextRow("Klemens no", () => d.TerminalNumber,
            v => s.SetProperty(d, "Klemens no", () => d.TerminalNumber, x => d.TerminalNumber = x, v.Trim())));
        Out.Add(new TextRow("Köprülü", () =>
            string.Join(" ", Core.Devices.TerminalStrips.BridgedWith(s.ActivePage, d).Select(Core.Devices.TerminalStrips.Designation)) is { Length: > 0 } t ? t : "Yok", null));
        Out.Add(new ButtonRow("Köprüleri kaldır", () => s.RemoveSelectedBridges()));
        Out.Add(new TextRow("İpucu", () => "Blok: Tanım alanı (-X1). Köprü: klemensleri seçip sağ tık → Klemensleri köprüle.", null));
    }

    /// <summary>Etiket bloğu ve pin numaralarının yerleşimi.</summary>
    private void AddLabelRows(DeviceObject d)
    {
        var s = _session!;
        Out.Add(new SectionRow("Etiket ve pin numaraları"));
        Out.Add(new ChoiceRow("Etiket konumu", PlacementNames.Values.ToList(), () => PlacementNames[d.LabelPlacement],
            v => s.SetLabelPlacement(d, PlacementNames.First(k => k.Value == v).Key)));
        Out.Add(new BoolRow("Marka / model / sipariş no yaz", () => d.LabelPartInfo ?? s.Annotations.EffectivePlacement(d) == LabelPlacement.Corner,
            v => s.SetProperty(d, "Etikette marka/model", () => d.LabelPartInfo, x => d.LabelPartInfo = x, (bool?)v)));
        Out.Add(new BoolRow("Elle konumlu (otomatik düzen dokunmaz)", () => d.LabelManual,
            v => s.SetProperty(d, "Etiket elle konumlu", () => d.LabelManual, x => d.LabelManual = x, v)));
        Out.Add(new BoolRow("Pin numaralarını göster", () => d.PinLabelsVisible,
            v => s.SetProperty(d, "Pin numaraları", () => d.PinLabelsVisible, x => d.PinLabelsVisible = x, v)));
        Out.Add(new BoolRow("Pin numaraları öbür yanda", () => d.PinLabelsFlipped,
            v => s.SetProperty(d, "Pin numarası yanı", () => d.PinLabelsFlipped, x => d.PinLabelsFlipped = x, v)));
        Out.Add(new TextRow("İpucu", () => "Etiketi fareyle tutup sürükleyin · Shift+R: sıradaki konum (köşe dahil) · Proje → Etiketleri düzenle", null));
    }

    private static readonly Dictionary<PageLinkTextSide, string> LinkTextSideNames = new()
    {
        [PageLinkTextSide.Auto] = "Otomatik (kablonun karşısı)",
        [PageLinkTextSide.Right] = "Sağ",
        [PageLinkTextSide.Left] = "Sol",
        [PageLinkTextSide.Above] = "Üst",
        [PageLinkTextSide.Below] = "Alt",
    };

    private static readonly Dictionary<PotentialKind, string> PotentialKindNames = new()
    {
        [PotentialKind.Other] = "Diğer",
        [PotentialKind.L1] = "L1 (faz)",
        [PotentialKind.L2] = "L2 (faz)",
        [PotentialKind.L3] = "L3 (faz)",
        [PotentialKind.N] = "N (nötr)",
        [PotentialKind.PE] = "PE (koruma toprağı)",
        [PotentialKind.DcPositive] = "DC +",
        [PotentialKind.DcNegative] = "DC − / 0V",
        [PotentialKind.Signal] = "Sinyal",
        [PotentialKind.Communication] = "Haberleşme",
    };

    /// <summary>Ad değişince tür "Diğer" ise addan tahmin edilir (tek geri alma adımında iki değişiklik olmasın diye yalnız ad).</summary>
    private void SetPotentialName(PotentialObject pot, string name)
    {
        var s = _session!;
        s.SetProperty(pot, "Potansiyel adı", () => pot.Name, x => pot.Name = x, name);
        if (pot.PotentialKind == PotentialKind.Other && PotentialObject.GuessKind(name) is var kind && kind != PotentialKind.Other)
        {
            s.SetProperty(pot, "Potansiyel türü", () => pot.PotentialKind, x => pot.PotentialKind = x, kind);
        }
        Header = $"Potansiyel {pot.Name}";
    }

    private void AddConnectorTransformRows(SinglePinObject c, Func<string, Func<double>, Action<double>, NumberRow> num)
    {
        Out.Add(new ChoiceRow("Yön (°)", Rotations, () => c.Rotation.ToString(CultureInfo.InvariantCulture),
            v => _session!.SetProperty(c, "Yön", () => c.Rotation, x => c.Rotation = x, double.Parse(v, CultureInfo.InvariantCulture))));
        Out.Add(num("X", () => c.X, v => c.X = v));
        Out.Add(num("Y", () => c.Y, v => c.Y = v));
    }

    private string DescribeLinkTargets(PageLinkObject link)
    {
        var targets = _session!.Network.LinkTargets(link);
        return targets.Count == 0 ? "Yok — diğer sayfaya aynı adla bir bağlantı koyun" : string.Join("  ", targets);
    }

    private static string DescribePotential(Core.Network.PotentialInfo? p) =>
        p is null ? "Tanımsız" : string.IsNullOrEmpty(p.Voltage) ? $"{p.Name} ({PotentialKindNames[p.Kind]})" : $"{p.Name} ({PotentialKindNames[p.Kind]}, {p.Voltage})";

    /// <summary>Proje cihaz kaydı (etikete bağlı, bütün parçalar için ortak) ve parçaların konumları.</summary>
    private void AddDeviceRecordRows(DeviceObject d)
    {
        var s = _session!;
        if (string.IsNullOrWhiteSpace(d.Reference))
        {
            return;
        }
        Out.Add(new SectionRow($"Cihaz {d.Reference}"));
        TextRow Field(string label, Func<Core.Devices.DeviceRecord, string> get, Action<Core.Devices.DeviceRecord, string> set) =>
            new(label,
                () => Core.Devices.DeviceRegistry.Find(s.Document, d.Reference) is { } rec ? get(rec) : string.Empty,
                v =>
                {
                    if (Core.Devices.DeviceRegistry.Find(s.Document, d.Reference) is { } rec)
                    {
                        s.SetDocumentProperty(label, () => get(rec), x => set(rec, x), v.Trim());
                    }
                });
        Out.Add(Field("Açıklama", r => r.Description, (r, v) => r.Description = v));
        Out.Add(Field("Üretici", r => r.Manufacturer, (r, v) => r.Manufacturer = v));
        Out.Add(Field("Model", r => r.Model, (r, v) => r.Model = v));
        Out.Add(Field("Sipariş no", r => r.OrderNumber, (r, v) => r.OrderNumber = v));
        Out.Add(Field("Yer", r => r.Location, (r, v) => r.Location = v));
        Out.Add(new TextRow("Parçalar", () => DescribeParts(d.Reference), null));
    }

    private string DescribeParts(string reference)
    {
        var s = _session!;
        var parts = Core.Devices.DeviceRegistry.Placements(s.Document, reference)
            .Select(x =>
            {
                var name = s.Catalog.Find(x.Placement.SymbolId)?.Name ?? x.Placement.SymbolId;
                return $"{s.Network.LocationOf(x.Page, x.Placement.X)} {name}";
            });
        return string.Join("  ·  ", parts);
    }

    // ---------- Kablo ----------

    private void BuildWireRows()
    {
        var s = _session!;
        Header = "Kablo";
        Core.AutoWire.WireConnection? Wire() => s.SelectedWire;
        Core.Devices.WireData Data() => Wire() is { } w && s.ActivePage.FindWireData(w.From, w.To) is { } d ? d : new Core.Devices.WireData();
        void Update(Action<Core.Devices.WireData> change)
        {
            if (Wire() is { } w)
            {
                var copy = Data().Clone();
                change(copy);
                s.SetWireData(w, copy);
            }
        }
        Out.Add(new TextRow("Kaynak", () => Wire() is { } w ? DescribeEnd(w.From) : "", null));
        Out.Add(new TextRow("Hedef", () => Wire() is { } w ? DescribeEnd(w.To) : "", null));
        Out.Add(new TextRow("Potansiyel", () => Wire() is { } w ? DescribePotential(s.Network.PotentialOf(w)) : "", null));
        Out.Add(new SectionRow("Kablo bilgisi"));
        Out.Add(new TextRow("Numara", () => Data().Number, v => Update(d => d.Number = v.Trim())));
        Out.Add(new BoolRow("Numara kilitli", () => Data().NumberLocked, v => Update(d => d.NumberLocked = v)));
        Out.Add(new TextRow("Damar rengi", () => Data().Color, v => Update(d => { d.Color = v.Trim(); d.ColorHidden = d.Color.Length == 0; })));
        // Elle renk varken seçim boş görünür; böylece "Otomatik" seçilebilir.
        Out.Add(new ChoiceRow("Renk yazısı", ["Otomatik", "Yazma"],
            () => Data().ColorHidden ? "Yazma" : Data().Color.Length == 0 ? "Otomatik" : "",
            v => Update(d => { d.Color = string.Empty; d.ColorHidden = v == "Yazma"; })));
        if (Wire() is { } selected && s.Network.AutoWireColor(selected) is { Length: > 0 } auto)
        {
            var side = s.Network.PlcSignalOf(selected) == Core.Model.PinFunction.Input ? "PLC girişi" : "PLC çıkışı";
            Out.Add(new TextRow("Otomatik renk", () => $"{auto} ({side})", null));
        }
        Out.Add(new TextRow("Kesit", () => Data().CrossSection, v => Update(d => d.CrossSection = v.Trim())));
        Out.Add(new TextRow("Kablo tipi", () => Data().CableType, v => Update(d => d.CableType = v.Trim())));
        Out.Add(new TextRow("Açıklama", () => Data().Description, v => Update(d => d.Description = v.Trim())));
        Out.Add(new SectionRow("Numara yeri"));
        Out.Add(new NumberRow("Konum (% A ucundan)", () => Data().NumberAt * 100,
            v => Update(d => { d.NumberAt = Math.Clamp(v / 100, 0.05, 0.95); d.NumberPlacementManual = true; }), "0"));
        Out.Add(new BoolRow("Kablonun öbür yanında", () => Data().NumberFlipped,
            v => Update(d => { d.NumberFlipped = v; d.NumberPlacementManual = true; })));
        Out.Add(new BoolRow("Elle konumlu (otomatik düzen dokunmaz)", () => Data().NumberPlacementManual, v => Update(d => d.NumberPlacementManual = v)));
        Out.Add(new TextRow("Not", () => "Numarayı fareyle tutup kablo boyunca sürükleyin; karşı yana geçirince öbür yana yazılır. "
            + "Numara kilitliyse otomatik numaralandırma değiştirmez.", null));
    }

    private string DescribeEnd(PinRef pin)
    {
        var obj = _session!.ActivePage.Find(pin.OwnerId);
        return obj switch
        {
            DeviceObject d => $"{(string.IsNullOrEmpty(d.Reference) ? "(etiketsiz)" : d.Reference)} : {d.PinLabel(pin.PinId)}",
            PotentialObject p => $"Potansiyel {p.Name}",
            PageLinkObject l => $"Sayfa bağlantısı {l.Name}",
            JunctionObject => "Bağlantı noktası",
            _ => pin.PinId,
        };
    }

    private void AddSymbolTransformRows(SymbolObject sym, Func<string, Func<double>, Action<double>, NumberRow> num)
    {
        Out.Add(num("X", () => sym.X, v => sym.X = v));
        Out.Add(num("Y", () => sym.Y, v => sym.Y = v));
        Out.Add(new ChoiceRow("Dönüş (°)", Rotations,
            () => sym.Rotation.ToString(CultureInfo.InvariantCulture),
            v => _session!.SetProperty(sym, "Dönüş", () => sym.Rotation, x => sym.Rotation = x, double.Parse(v, CultureInfo.InvariantCulture))));
        Out.Add(num("Ölçek", () => sym.Scale, v => sym.Scale = Math.Clamp(v, 0.1, 10)));
    }

    private static readonly Dictionary<JunctionShape, string> ShapeNames = new()
    {
        [JunctionShape.Angle] = "Dirsek",
        [JunctionShape.Tee] = "T bağlantı",
        [JunctionShape.Cross] = "Çapraz düğüm",
    };

    private static string DescribeDirections(JunctionObject j) => string.Join(" ", j.ActiveDirections.Select(d => d switch
    {
        PinDirection.Up => "↑",
        PinDirection.Down => "↓",
        PinDirection.Left => "←",
        _ => "→",
    }));

    private static string DescribePin(DeviceObject d, ConnectionPoint p)
    {
        var g = d.GetGlobalPins().First(x => x.PinId == p.Id);
        var dir = g.Direction switch
        {
            PinDirection.Up => "↑",
            PinDirection.Down => "↓",
            PinDirection.Left => "←",
            _ => "→",
        };
        return string.Create(CultureInfo.CurrentCulture, $"{dir}  X {g.Position.X:0.##}  Y {g.Position.Y:0.##}");
    }

    // ---------- Sayfa ----------

    private void BuildPageRows(Page page)
    {
        var s = _session!;
        Out.Add(new SectionRow("Sayfa"));
        Out.Add(new TextRow("Sayfa adı", () => page.Name,
            v => s.SetDocumentProperty("Sayfa adı", () => page.Name, x => page.Name = x, v.Trim(), page)));
        Out.Add(new ChoiceRow("Tür", PageTypeNames.Values.ToList(), () => PageTypeNames[page.Type],
            v => s.SetDocumentProperty("Sayfa türü", () => page.Type, x => page.Type = x, PageTypeNames.First(k => k.Value == v).Key, page)));
        Out.Add(new ChoiceRow("Format (yalnız bu sayfa)", Formats, () => page.Format.ToString(),
            v => s.SetDocumentProperty("Sayfa formatı", () => page.Format, x => page.SetFormat(x, page.Orientation), Enum.Parse<PageFormat>(v), page)));
        Out.Add(new ChoiceRow("Yönelim", OrientationNames.Values.ToList(), () => OrientationNames[page.Orientation],
            v => s.SetDocumentProperty("Sayfa yönelimi", () => page.Orientation, x => page.SetFormat(page.Format, x), OrientationNames.First(k => k.Value == v).Key, page)));
        Out.Add(new TextRow("Boyut (mm)", () => string.Create(CultureInfo.CurrentCulture, $"{page.Width:0} × {page.Height:0}"), null));
    }

    // ---------- Kapak tasarımı ----------

    /// <summary>Kapaktaki bilgi alanlarını aç/kapat (gizlenen alanın yeri korunur), şablonlar.</summary>
    private void BuildCoverRows(Page page)
    {
        Out.Add(new SectionRow("Kapak tasarımı"));
        Out.Add(new ButtonRow("Kapak şablonları… (kaydet, uygula, varsayılan)", openCoverTemplates));
        Out.Add(new TextRow("İpucu", () => "Alanları sürükleyerek taşıyın, sağ alt tutamaçla boyutlandırın. Ekle → Bilgi alanı ile yenisini koyun.", null));
        foreach (var (key, label) in TitleBlockFields.Placeable.Where(f => f.Key != TitleBlockFields.PageTitle))
        {
            var k = key;
            Out.Add(new BoolRow(label,
                () => page.Objects.OfType<FieldObject>().Any(f => f.Field == k && f.Visible),
                v => SetCoverFieldVisible(page, k, v)));
        }
    }

    private void SetCoverFieldVisible(Page page, string key, bool visible)
    {
        var s = _session!;
        var fields = page.Objects.OfType<FieldObject>().Where(f => f.Field == key).ToList();
        if (fields.Count == 0)
        {
            if (visible)
            {
                // Kapakta hiç yoksa sol üstte yeni alan; kullanıcı istediği yere taşır
                var frame = Core.Rendering.PageLayout.Frame(page, s.Document.Settings.Frame);
                var stacked = page.Objects.OfType<FieldObject>().Count(f => f.X == frame.Left + 15);
                var field = new FieldObject
                {
                    X = frame.Left + 15, Y = frame.Top + 15 + 8 * stacked, Field = key, Label = TitleBlockFields.LabelOf(key), ShowLabel = key != TitleBlockFields.Logo,
                    Height = key == TitleBlockFields.Logo ? 30 : FieldObject.DefaultHeightMm,
                };
                s.AddObject(field);
            }
            return;
        }
        foreach (var f in fields)
        {
            s.SetProperty(f, visible ? "Alanı göster" : "Alanı gizle", () => f.Visible, x => f.Visible = x, visible);
        }
    }

    // ---------- Proje / kapak / antet ----------

    private void BuildProjectRows(ProjectInfo info)
    {
        var s = _session!;
        TextRow Field(string label, Func<string> get, Action<string> set) =>
            new(label, get, v => s.SetDocumentProperty(label, get, set, v.Trim()));

        Out.Add(new SectionRow("Kağıt"));
        Out.Add(new ChoiceRow("Kağıt türü (tüm proje)", Formats, () => s.Document.Settings.PaperFormat.ToString(),
            v =>
            {
                var format = Enum.Parse<PageFormat>(v);
                if (setProjectPaper is null)
                {
                    s.SetProjectPaper(format);
                }
                else
                {
                    setProjectPaper(format);
                }
            }));

        Out.Add(new SectionRow("Proje · Kapak · Antet"));
        Out.Add(Field("Proje adı", () => info.Name, v => info.Name = v));
        Out.Add(Field("Proje açıklaması", () => info.Description, v => info.Description = v));
        Out.Add(Field("Makine adı", () => info.MachineName, v => info.MachineName = v));
        Out.Add(Field("Proje no", () => info.ProjectNumber, v => info.ProjectNumber = v));
        Out.Add(Field("Müşteri", () => info.Customer, v => info.Customer = v));
        Out.Add(Field("Marka", () => info.Brand, v => info.Brand = v));
        Out.Add(Field("Kurulum yeri", () => info.InstallationSite, v => info.InstallationSite = v));
        Out.Add(Field("Proje sorumlusu", () => info.ProjectManager, v => info.ProjectManager = v));
        Out.Add(Field("Düzenleyen", () => info.PreparedBy, v => info.PreparedBy = v));
        Out.Add(Field("Kontrol eden", () => info.CheckedBy, v => info.CheckedBy = v));
        Out.Add(Field("Orijin", () => info.Origin, v => info.Origin = v));
        Out.Add(Field("Tarih", () => info.Date, v => info.Date = v));
        Out.Add(Field("Oluşturuldu", () => info.CreatedDate, v => info.CreatedDate = v));
        Out.Add(Field("Düzenlenme tarihi", () => info.ModifiedDate, v => info.ModifiedDate = v));
        Out.Add(Field("Revizyon", () => info.Revision, v => info.Revision = v));
        Out.Add(Field("Kısaltma", () => info.Abbreviation, v => info.Abbreviation = v));
        Out.Add(Field("Belge no", () => info.DocumentNumber, v => info.DocumentNumber = v));
        Out.Add(Field("= Tesis", () => info.Plant, v => info.Plant = v));
        Out.Add(Field("+ Yer", () => info.Location, v => info.Location = v));

        Out.Add(new SectionRow("Revizyon tablosu (antette son 3)"));
        for (var i = 0; i < 3; i++)
        {
            var n = i;
            Out.Add(new TextRow($"Rev. {n + 1}", () => RevisionText(info, n), v => SetRevision(info, n, v)));
        }
        Out.Add(new TextRow("İpucu", () => "Değişiklik; tarih; isim — ör. \"Klemens eklendi; 25.09.2026; MYG\"", null));

        Out.Add(new SectionRow("Firma"));
        Out.Add(Field("Firma", () => info.Company, v => info.Company = v));
        Out.Add(new TextRow("Adres", () => info.CompanyAddress.Replace("\n", " | ", StringComparison.Ordinal),
            v => s.SetDocumentProperty("Firma adresi", () => info.CompanyAddress, x => info.CompanyAddress = x,
                string.Join("\n", v.Split('|').Select(l => l.Trim()).Where(l => l.Length > 0)))));
        Out.Add(Field("Telefon", () => info.CompanyPhone, v => info.CompanyPhone = v));
        Out.Add(new TextRow("Adres satırı", () => "Satırları \" | \" ile ayırın (kapakta alt alta yazılır)", null));
        Out.Add(new FileRow("Logo", () => info.LogoPath,
            v =>
            {
                s.SetDocumentProperty("Logo", () => info.LogoPath, x => info.LogoPath = x, v);
                fileImagesChanged();
            },
            dialogs.OpenImageFile));

        var settings = s.Document.Settings;
        Out.Add(new SectionRow("Numaralandırma (IEC 81346)"));
        Out.Add(new TextRow("Etiket şablonu", () => settings.ReferenceFormat,
            v => s.SetDocumentProperty("Etiket şablonu", () => settings.ReferenceFormat, x => settings.ReferenceFormat = x,
                string.IsNullOrWhiteSpace(v) ? ProjectSettings.DefaultReferenceFormat : v.Trim())));
        Out.Add(new TextRow("Kablo no şablonu", () => settings.WireNumberFormat,
            v => s.SetDocumentProperty("Kablo numarası şablonu", () => settings.WireNumberFormat, x => settings.WireNumberFormat = x,
                string.IsNullOrWhiteSpace(v) ? ProjectSettings.DefaultWireNumberFormat : v.Trim())));
        Out.Add(new ChoiceRow("Kablo adı", ["Sinyal adı (R, X10, M1-U1)", "Sıra numarası"],
            () => settings.WireNaming == WireNamingMode.Signal ? "Sinyal adı (R, X10, M1-U1)" : "Sıra numarası",
            v => s.SetDocumentProperty("Kablo adı biçimi", () => settings.WireNaming, x => settings.WireNaming = x,
                v.StartsWith("Sinyal", StringComparison.Ordinal) ? WireNamingMode.Signal : WireNamingMode.Sequential)));
        Out.Add(new TextRow("Yer tutucular", () => "{prefix} sınıf harfi (K, F, Q...), {n} sıra, {page} sayfa, {column} kolon (kablo)", null));
        BuildTextRows(settings.Text);
        BuildDisplayRows(settings.Display);
    }

    private static string RevisionText(ProjectInfo info, int i) =>
        i < info.Revisions.Count ? string.Join("; ", info.Revisions[i].Change, info.Revisions[i].Date, info.Revisions[i].Name) : string.Empty;

    /// <summary>"değişiklik; tarih; isim" yazısını revizyon satırına işler (boş yazı satırı siler).</summary>
    private void SetRevision(ProjectInfo info, int i, string text)
    {
        var s = _session!;
        var before = info.Revisions.Select(r => new RevisionEntry { Change = r.Change, Date = r.Date, Name = r.Name }).ToList();
        var after = before.Select(r => new RevisionEntry { Change = r.Change, Date = r.Date, Name = r.Name }).ToList();
        var parts = text.Split(';').Select(p => p.Trim()).ToArray();
        var entry = new RevisionEntry
        {
            Change = parts.ElementAtOrDefault(0) ?? string.Empty,
            Date = parts.ElementAtOrDefault(1) ?? string.Empty,
            Name = parts.ElementAtOrDefault(2) ?? string.Empty,
        };
        var empty = entry.Change.Length == 0 && entry.Date.Length == 0 && entry.Name.Length == 0;
        if (i < after.Count)
        {
            if (empty)
            {
                after.RemoveAt(i);
            }
            else
            {
                after[i] = entry;
            }
        }
        else if (!empty)
        {
            after.Add(entry);
        }
        s.SetDocumentProperty("Revizyon tablosu", () => before, v => info.Revisions = v.ToList(), after);
    }

    /// <summary>Çizim biçimi: EPLAN görünümünün parçaları ayrı ayrı.</summary>
    private void BuildDisplayRows(DisplaySettings display)
    {
        var s = _session!;
        Out.Add(new SectionRow("Görünüm (EPLAN)"));
        var settings = s.Document.Settings;
        Out.Add(new ChoiceRow("Çerçeve ve antet", ["EPLAN", "Klasik"], () => settings.Frame == FrameStyle.Eplan ? "EPLAN" : "Klasik",
            v => s.SetDocumentProperty("Çerçeve ve antet", () => settings.Frame, x => settings.Frame = x, v == "EPLAN" ? FrameStyle.Eplan : FrameStyle.Classic)));
        var drill = settings.PlateDrill;
        NumberRow Drill(string label, Func<double> get, Action<double> set) =>
            new(label, get, v => s.SetDocumentProperty(label, get, set, Math.Max(0.5, v)));
        Out.Add(new SectionRow("Plaka delik planı (ray / kanal vidaları)"));
        Out.Add(Drill("Ray vida aralığı en çok (mm)", () => drill.RailPitchMm, v => drill.RailPitchMm = v));
        Out.Add(Drill("Ray ucundan ilk vida (mm)", () => drill.RailEndMm, v => drill.RailEndMm = v));
        Out.Add(Drill("Kanal vida aralığı en çok (mm)", () => drill.DuctPitchMm, v => drill.DuctPitchMm = v));
        Out.Add(Drill("Kanal ucundan ilk vida (mm)", () => drill.DuctEndMm, v => drill.DuctEndMm = v));
        Out.Add(Drill("Vida deliği Ø (mm)", () => drill.HoleMm, v => drill.HoleMm = v));
        Out.Add(new ChoiceRow("Çıktı dili (antet, raporlar, PDF)", ["Türkçe", "English"], () => settings.OutputLanguage == OutputLanguage.English ? "English" : "Türkçe",
            v =>
            {
                s.SetDocumentProperty("Çıktı dili", () => settings.OutputLanguage, x => settings.OutputLanguage = x, v == "English" ? OutputLanguage.English : OutputLanguage.Turkish);
                s.NotifyPageChanged();
            }));
        BoolRow Flag(string label, Func<bool> get, Action<bool> set) =>
            new(label, get, v => s.SetDocumentProperty(label, get, set, v));
        Out.Add(Flag("Kablo no eğik çentikle", () => display.WireNumberTick, v => display.WireNumberTick = v));
        Out.Add(new ChoiceRow("Kablo eki görünümü (bütün proje)", ["Dolu nokta", "Y bağlantı"], () => display.EplanJunctions ? "Y bağlantı" : "Dolu nokta",
            v => s.SetDocumentProperty("Kablo eki görünümü", () => display.EplanJunctions, x => display.EplanJunctions = x, v == "Y bağlantı")));
        Out.Add(Flag("Sayfa bağlantısı dolu ok", () => display.EplanPageLinks, v => display.EplanPageLinks = v));
        Out.Add(Flag("Kontak aynası resimli (bobin altında)", () => display.GraphicContactMirror, v => display.GraphicContactMirror = v));
        Out.Add(Flag("Etiket EPLAN gibi (solda; üretici, model ayrı satır)", () => display.EplanLabels, v => display.EplanLabels = v));
        Out.Add(Flag("Kablo rengini yaz (KAHVE, BEYAZ...)", () => display.ShowWireColor, v => display.ShowWireColor = v));
        Out.Add(new TextRow("PLC giriş kablosu rengi", () => settings.PlcInputWireColor,
            v => s.SetDocumentProperty("PLC giriş kablosu rengi", () => settings.PlcInputWireColor, x => settings.PlcInputWireColor = x, v.Trim().ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")))));
        Out.Add(new TextRow("PLC çıkış kablosu rengi", () => settings.PlcOutputWireColor,
            v => s.SetDocumentProperty("PLC çıkış kablosu rengi", () => settings.PlcOutputWireColor, x => settings.PlcOutputWireColor = x, v.Trim().ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")))));
        Out.Add(new ButtonRow("Hepsini aç / kapat", () =>
        {
            var on = !display.IsEplan;
            s.SetDocumentProperty("EPLAN görünümü", () => display.Clone(), v =>
            {
                display.WireNumberTick = v.WireNumberTick;
                display.EplanJunctions = v.EplanJunctions;
                display.EplanPageLinks = v.EplanPageLinks;
                display.GraphicContactMirror = v.GraphicContactMirror;
                display.EplanLabels = v.EplanLabels;
                display.ShowWireColor = v.ShowWireColor;
            }, Enabled(on));
            foreach (var row in Rows)
            {
                row.Refresh();
            }
        }));
        Out.Add(new TextRow("Renkler", () => "Araçlar → Renk ayarları → EPLAN renkleri (mavi sembol, kırmızı kablo, yeşil referans)", null));
    }

    private static DisplaySettings Enabled(bool on)
    {
        var d = new DisplaySettings();
        d.SetEplan(on);
        return d;
    }

    /// <summary>Proje geneli yazı tipi ve tanımlayıcı metin boyları (ekran ve PDF).</summary>
    private void BuildTextRows(TextSettings text)
    {
        var s = _session!;
        Out.Add(new SectionRow("Yazılar (tüm proje)"));
        var fonts = TextSettings.AvailableFonts.Contains(text.FontFamily, StringComparer.OrdinalIgnoreCase)
            ? TextSettings.AvailableFonts
            : [text.FontFamily, .. TextSettings.AvailableFonts];
        Out.Add(new ChoiceRow("Yazı tipi", fonts, () => text.FontFamily,
            v => s.SetDocumentProperty("Yazı tipi", () => text.FontFamily, x => text.FontFamily = x, v)));
        NumberRow Height(string label, Func<double> get, Action<double> set) =>
            new(label, get, v => s.SetDocumentProperty(label, get, set, TextSettings.Clamp(v)));
        Out.Add(Height("Cihaz etiketi (mm)", () => text.ReferenceHeight, v => text.ReferenceHeight = v));
        Out.Add(Height("İşlev metni (mm)", () => text.DescriptionHeight, v => text.DescriptionHeight = v));
        Out.Add(Height("Çapraz referans (mm)", () => text.CrossReferenceHeight, v => text.CrossReferenceHeight = v));
        Out.Add(Height("Pin numarası (mm)", () => text.PinHeight, v => text.PinHeight = v));
        Out.Add(Height("Kablo numarası (mm)", () => text.WireNumberHeight, v => text.WireNumberHeight = v));
        Out.Add(Height("Potansiyel adı (mm)", () => text.PotentialNameHeight, v => text.PotentialNameHeight = v));
        Out.Add(Height("Sayfa bağlantısı (mm)", () => text.LinkHeight, v => text.LinkHeight = v));
        Out.Add(Height("Pin işlev yazısı (mm)", () => text.PinFunctionHeight, v => text.PinFunctionHeight = v));
        Out.Add(new ButtonRow("EPLAN ölçüleri (Tahoma; tanım 2,5 · alt satır 1,8 · kablo 1,4)", () =>
        {
            var eplan = text.Clone();
            eplan.SetEplan();
            s.SetDocumentProperty("EPLAN yazı ölçüleri", () => text.Clone(), v =>
            {
                text.FontFamily = v.FontFamily;
                text.ReferenceHeight = v.ReferenceHeight;
                text.DescriptionHeight = v.DescriptionHeight;
                text.CrossReferenceHeight = v.CrossReferenceHeight;
                text.PinHeight = v.PinHeight;
                text.WireNumberHeight = v.WireNumberHeight;
                text.PotentialNameHeight = v.PotentialNameHeight;
                text.LinkHeight = v.LinkHeight;
                text.PinFunctionHeight = v.PinFunctionHeight;
            }, eplan);
            foreach (var row in Rows)
            {
                row.Refresh();
            }
        }));
        Out.Add(new TextRow("İpucu", () => "Boylar değişince Proje → Etiketleri düzenle ile çakışmaları giderin.", null));
    }
}
