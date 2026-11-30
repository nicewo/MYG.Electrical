using System.Collections.ObjectModel;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Etiket şeridindeki bir parça (değişken ya da sabit metin).</summary>
public sealed class WireLabelPartViewModel : ObservableObject
{
    private readonly Action _changed;
    private string _text;
    private Choice<EmptyValuePolicy> _empty;

    public WireLabelPartViewModel(WireLabelPart part, Action changed)
    {
        _changed = changed;
        Token = part.Token;
        _text = part.Text;
        _empty = EmptyChoices.First(c => c.Value == part.Empty);
    }

    public static IReadOnlyList<Choice<EmptyValuePolicy>> EmptyChoices { get; } =
    [
        new("boşsa ayraçla gizle", EmptyValuePolicy.HideWithSeparator),
        new("boşsa gizle", EmptyValuePolicy.Hide),
        new("boşsa ? yaz", EmptyValuePolicy.Question),
    ];

    public string? Token { get; }

    public bool IsToken => Token is not null;

    /// <summary>Değişkenin Türkçe adı (tanınmıyorsa anahtarı, kırmızı gösterilir).</summary>
    public string Name => Token is null ? "Metin" : WireLabelTokens.Find(Token)?.Name ?? $"? {Token}";

    public bool IsUnknown => Token is not null && WireLabelTokens.Find(Token) is null;

    /// <summary>Sabit metin (boşluk görünür olsun diye düzenleme kutusunda olduğu gibi).</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (SetField(ref _text, value))
            {
                _changed();
            }
        }
    }

    public Choice<EmptyValuePolicy> Empty
    {
        get => _empty;
        set
        {
            if (SetField(ref _empty, value))
            {
                _changed();
            }
        }
    }

    public IReadOnlyList<Choice<EmptyValuePolicy>> Policies => EmptyChoices;

    public WireLabelPart ToPart() => Token is null ? WireLabelPart.Literal(_text) : WireLabelPart.Of(Token, _empty.Value);
}

/// <summary>Hazır ya da kayıtlı format kartı: ad ve projeden örnek.</summary>
public sealed record WireLabelPresetCard(string Name, WireLabelTemplate Template, string Example, bool IsUser);

/// <summary>Önizleme satırı: etiket, hangi kablo, eksik bilgi notu.</summary>
public sealed record WireLabelPreviewRow(string Label, string Wire, string Note)
{
    public bool HasNote => Note.Length > 0;
}

/// <summary>Değişken grubu (Kablo, Kaynak, Hedef, Ağ, Yer) ve değişkenleri.</summary>
public sealed record WireLabelTokenGroup(string Name, IReadOnlyList<WireLabelToken> Tokens);

/// <summary>
/// Kablo etiketi tasarımı: hazır format kartları, parça şeridi (değişken + ayraç + sabit metin), projedeki gerçek
/// kablolardan canlı önizleme, metin olarak düzenleme, şemada gösterim ve şablon kaydetme.
/// </summary>
public sealed class WireLabelDesignerViewModel : ObservableObject
{
    private readonly List<WireLabelContext> _samples;
    private readonly List<WireLabelTemplate> _userTemplates;
    private string _preset;
    private bool _showOnSchematic;
    private bool _advanced;
    private string _advancedText = string.Empty;
    private string _templateName = string.Empty;
    private string _problem = string.Empty;
    private bool _syncing;

    public WireLabelDesignerViewModel(ProjectDocument doc, ProjectNetwork network)
    {
        var settings = doc.Settings.WireLabel;
        _preset = settings.Preset;
        _showOnSchematic = settings.ShowOnSchematic;
        _userTemplates = settings.UserTemplates.Select(t => t.Clone()).ToList();
        // Önizleme için projeden kablolar: önce numaralı, sonra cihaz uçlu olanlar
        _samples = doc.Pages
            .SelectMany(p => network.Wires.TryGetValue(p, out var ws) ? ws.Select(w => WireLabelContext.Create(doc, network, p, w)) : [])
            .OrderByDescending(c => c.Data is { Number.Length: > 0 })
            .ThenByDescending(c => (c.From.Device is not null ? 1 : 0) + (c.To.Device is not null ? 1 : 0))
            .Take(6)
            .ToList();
        TokenGroups = WireLabelTokens.All.GroupBy(t => t.Group).Select(g => new WireLabelTokenGroup(g.Key, g.ToList())).ToList();
        foreach (var part in settings.Parts)
        {
            Parts.Add(new WireLabelPartViewModel(part, OnPartsChanged));
        }
        Parts.CollectionChanged += (_, _) => OnPartsChanged();
        AddTokenCommand = new RelayCommand(p => Add(WireLabelPart.Of((string)p!)));
        AddSeparatorCommand = new RelayCommand(p => Add(WireLabelPart.Literal((string)p!)));
        AddTextCommand = new RelayCommand(() => Add(WireLabelPart.Literal("metin")));
        RemoveCommand = new RelayCommand(p => Parts.Remove((WireLabelPartViewModel)p!));
        MoveLeftCommand = new RelayCommand(p => Move((WireLabelPartViewModel)p!, -1));
        MoveRightCommand = new RelayCommand(p => Move((WireLabelPartViewModel)p!, 1));
        ClearCommand = new RelayCommand(() => Parts.Clear());
        ApplyPresetCommand = new RelayCommand(p => ApplyPreset((WireLabelPresetCard)p!));
        DeleteTemplateCommand = new RelayCommand(p => DeleteTemplate((WireLabelPresetCard)p!));
        SaveTemplateCommand = new RelayCommand(SaveTemplate, () => TemplateName.Trim().Length > 0 && Parts.Count > 0);
        RefreshPresets();
        OnPartsChanged();
    }

    public ObservableCollection<WireLabelPartViewModel> Parts { get; } = [];
    public ObservableCollection<WireLabelPresetCard> Presets { get; } = [];
    public ObservableCollection<WireLabelPreviewRow> Preview { get; } = [];
    public IReadOnlyList<WireLabelTokenGroup> TokenGroups { get; }

    /// <summary>Tek tıkla eklenen ayraçlar (boşluklar görünür olsun diye etiketleriyle).</summary>
    public IReadOnlyList<Choice<string>> Separators { get; } =
    [
        new(" | ", " | "), new(" → ", " → "), new(":", ":"), new(" - ", " - "), new("/", "/"), new("boşluk", " "),
        new("(", " ("), new(")", ")"), new(",", ", "), new(".", "."),
    ];

    public RelayCommand AddTokenCommand { get; }
    public RelayCommand AddSeparatorCommand { get; }
    public RelayCommand AddTextCommand { get; }
    public RelayCommand RemoveCommand { get; }
    public RelayCommand MoveLeftCommand { get; }
    public RelayCommand MoveRightCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand ApplyPresetCommand { get; }
    public RelayCommand DeleteTemplateCommand { get; }
    public RelayCommand SaveTemplateCommand { get; }

    /// <summary>Önizleme projeden değil örnek veriden üretiliyorsa (projede kablo yok) true.</summary>
    public bool UsesSampleData => _samples.Count == 0;

    public bool ShowOnSchematic
    {
        get => _showOnSchematic;
        set
        {
            if (SetField(ref _showOnSchematic, value))
            {
                OnPropertyChanged(nameof(NumberOnSchematic));
            }
        }
    }

    public bool NumberOnSchematic
    {
        get => !_showOnSchematic;
        set => ShowOnSchematic = !value;
    }

    /// <summary>Metin olarak düzenleme ({WireNumber} | {Potential}).</summary>
    public bool Advanced
    {
        get => _advanced;
        set => SetField(ref _advanced, value);
    }

    public string AdvancedText
    {
        get => _advancedText;
        set
        {
            if (!SetField(ref _advancedText, value) || _syncing)
            {
                return;
            }
            _syncing = true;
            Parts.Clear();
            foreach (var p in WireLabelFormatter.Parse(value))
            {
                Parts.Add(new WireLabelPartViewModel(p, OnPartsChanged));
            }
            _syncing = false;
            OnPartsChanged();
        }
    }

    public string TemplateName
    {
        get => _templateName;
        set => SetField(ref _templateName, value);
    }

    /// <summary>Tanınmayan değişken uyarısı (kaydetmeyi engeller).</summary>
    public string Problem
    {
        get => _problem;
        private set
        {
            if (SetField(ref _problem, value))
            {
                OnPropertyChanged(nameof(HasProblem));
            }
        }
    }

    public bool HasProblem => _problem.Length > 0;

    /// <summary>Etiketin şu anki örneği (şeridin altında büyük).</summary>
    public string Example => Preview.FirstOrDefault()?.Label ?? string.Empty;

    public string PresetName => _preset.Length > 0 ? _preset : "Özel format";

    private List<WireLabelPart> CurrentParts() => Parts.Select(p => p.ToPart()).ToList();

    private void Add(WireLabelPart part) => Parts.Add(new WireLabelPartViewModel(part, OnPartsChanged));

    private void Move(WireLabelPartViewModel part, int step)
    {
        var i = Parts.IndexOf(part);
        var j = i + step;
        if (i >= 0 && j >= 0 && j < Parts.Count)
        {
            Parts.Move(i, j);
        }
    }

    /// <summary>Sürükle-bırak: parçayı hedefin yerine taşır.</summary>
    public void MoveTo(WireLabelPartViewModel part, WireLabelPartViewModel target)
    {
        var i = Parts.IndexOf(part);
        var j = Parts.IndexOf(target);
        if (i >= 0 && j >= 0 && i != j)
        {
            Parts.Move(i, j);
        }
    }

    private void OnPartsChanged()
    {
        if (_syncing)
        {
            return;
        }
        var parts = CurrentParts();
        _syncing = true;
        AdvancedText = WireLabelFormatter.ToText(parts);
        _syncing = false;
        if (!_presetApplying)
        {
            _preset = WireLabelPresets.All.Concat(_userTemplates).FirstOrDefault(t => SameParts(t.Parts, parts))?.Name ?? string.Empty;
            OnPropertyChanged(nameof(PresetName));
        }
        var unknown = WireLabelFormatter.UnknownTokens(parts);
        Problem = unknown.Count > 0 ? $"Tanınmayan değişken: {string.Join(", ", unknown)} (çıkarın ya da listeden ekleyin)" : string.Empty;
        RefreshPreview(parts);
    }

    private bool _presetApplying;

    private void RefreshPreview(List<WireLabelPart> parts)
    {
        Preview.Clear();
        if (_samples.Count == 0)
        {
            var sample = WireLabelFormatter.Format(parts, SampleValue);
            Preview.Add(new WireLabelPreviewRow(sample.Text, "Örnek veri (projede kablo yok)", Missing(sample)));
        }
        foreach (var context in _samples)
        {
            var result = WireLabelFormatter.Format(parts, context);
            var wire = $"{(context.Data?.Number is { Length: > 0 } n ? n + "  " : "")}{End(context.From)} – {End(context.To)}  {context.Location}";
            Preview.Add(new WireLabelPreviewRow(result.Text.Length > 0 ? result.Text : "(boş)", wire, Missing(result)));
        }
        OnPropertyChanged(nameof(Example));
    }

    private static string End(WireEnd e) => e.Name.Length > 0 ? e.Name : "düğüm";

    private static string Missing(WireLabelResult r) =>
        r.EmptyTokens.Count == 0 ? string.Empty
            : "Bu kabloda yok: " + string.Join(", ", r.EmptyTokens.Distinct().Select(t => WireLabelTokens.Find(t)?.Name ?? t));

    /// <summary>Projede kablo yoksa önizleme değerleri (açıkça "örnek veri" diye belirtilir).</summary>
    private static string? SampleValue(string key) => WireLabelTokens.Find(key) is null ? null : key switch
    {
        "WireNumber" => "101",
        "FromDevice" => "-Q1",
        "FromTerminal" => "2",
        "FromPin" => "2",
        "ToDevice" => "-T1",
        "ToTerminal" => "L1",
        "ToPin" => "L1",
        "Potential" or "FromPotential" or "ToPotential" => "L1",
        "Voltage" => "400 V",
        "PotentialKind" => "Faz",
        "CrossSection" => "2,5 mm²",
        "Color" => "BK",
        "CableType" => "H07V-K",
        "Page" or "FromPage" or "ToPage" => "3",
        "Column" => "4",
        "FromDeviceDescription" => "Motor koruma",
        "ToDeviceDescription" => "Sürücü",
        _ => string.Empty,
    };

    private void RefreshPresets()
    {
        Presets.Clear();
        foreach (var t in WireLabelPresets.All)
        {
            Presets.Add(new WireLabelPresetCard(t.Name, t, ExampleOf(t.Parts), false));
        }
        foreach (var t in _userTemplates)
        {
            Presets.Add(new WireLabelPresetCard(t.Name, t, ExampleOf(t.Parts), true));
        }
    }

    private string ExampleOf(IReadOnlyList<WireLabelPart> parts) => _samples.Count > 0
        ? WireLabelFormatter.Format(parts, _samples[0]).Text is { Length: > 0 } t ? t : "(boş)"
        : WireLabelFormatter.Format(parts, SampleValue).Text;

    private void ApplyPreset(WireLabelPresetCard card)
    {
        _presetApplying = true;
        _syncing = true;
        Parts.Clear();
        foreach (var p in card.Template.Parts)
        {
            Parts.Add(new WireLabelPartViewModel(p.Clone(), OnPartsChanged));
        }
        _syncing = false;
        _preset = card.Name;
        OnPartsChanged();
        _presetApplying = false;
        OnPropertyChanged(nameof(PresetName));
    }

    private void SaveTemplate()
    {
        var name = TemplateName.Trim();
        _userTemplates.RemoveAll(t => string.Equals(t.Name, name, StringComparison.CurrentCultureIgnoreCase));
        _userTemplates.Add(new WireLabelTemplate { Name = name, Parts = CurrentParts() });
        _preset = name;
        TemplateName = string.Empty;
        RefreshPresets();
        OnPropertyChanged(nameof(PresetName));
    }

    private void DeleteTemplate(WireLabelPresetCard card)
    {
        if (card.IsUser)
        {
            _userTemplates.RemoveAll(t => t.Name == card.Name);
            RefreshPresets();
        }
    }

    private static bool SameParts(IReadOnlyList<WireLabelPart> a, IReadOnlyList<WireLabelPart> b) =>
        a.Count == b.Count && a.Zip(b).All(x => x.First.Token == x.Second.Token && (x.First.IsToken || x.First.Text == x.Second.Text));

    /// <summary>Kaydetmeden önce: boş ya da tanınmayan değişkenli format kabul edilmez.</summary>
    public string? Validate() =>
        Parts.Count == 0 ? "Etikete en az bir parça ekleyin."
        : HasProblem ? Problem
        : null;

    public WireLabelSettings ToSettings() => new()
    {
        Parts = CurrentParts(),
        Preset = _preset,
        ShowOnSchematic = _showOnSchematic,
        UserTemplates = _userTemplates.Select(t => t.Clone()).ToList(),
    };
}
