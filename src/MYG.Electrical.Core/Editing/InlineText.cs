using MYG.Electrical.Core.AutoWire;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Core.Rendering;

namespace MYG.Electrical.Core.Editing;

/// <summary>Yerinde düzenlenebilen yazının türü.</summary>
public enum InlineTextKind
{
    DeviceReference,
    DeviceDescription,
    PinName,
    PinDescription,
    TerminalNumber,
    WireNumber,
    PotentialName,
    PageLinkName,
    Text,
    Field,
}

/// <summary>
/// Çift tıkla yerinde düzenlenecek yazı: türü, sahibi, şu anki metni ve ekrandaki yeri (düzenleme kutusu oraya,
/// aynı boy ve hizada açılır).
/// </summary>
public sealed record InlineTextTarget(InlineTextKind Kind, DrawingObject? Owner, string Text, PlacedText Placement, bool Multiline,
    WireConnection? Wire = null)
{
    /// <summary>Kullanıcıya gösterilen ad (durum çubuğu, geri alma).</summary>
    public string Title => Kind switch
    {
        InlineTextKind.DeviceReference => "Cihaz etiketi",
        InlineTextKind.DeviceDescription => "İşlev metni",
        InlineTextKind.PinName => "Pin adı",
        InlineTextKind.PinDescription => "Pin açıklaması",
        InlineTextKind.TerminalNumber => "Klemens no",
        InlineTextKind.WireNumber => "Kablo no",
        InlineTextKind.PotentialName => "Potansiyel adı",
        InlineTextKind.PageLinkName => "Bağlantı adı",
        InlineTextKind.Field => "Bilgi alanı",
        _ => "Metin",
    };
}

public sealed partial class EditorSession
{
    /// <summary>
    /// Fare noktasındaki düzenlenebilir yazı. Öncelik: pin yazıları, cihaz etiketi ve işlev metni, klemens numarası,
    /// kablo numarası, potansiyel / sayfa bağlantısı adı, metin ve bilgi alanı. Açıklaması boş tasarım pinine
    /// tıklanırsa açıklama varsayılan yerinde açılır. Yoksa null.
    /// </summary>
    public InlineTextTarget? FindInlineText(Point2D world, double toleranceMm)
    {
        var layout = Annotations;
        bool Hit(Rect2D r) => r.Inflate(toleranceMm).Contains(world);
        var objects = _activePage.Objects;
        for (var i = objects.Count - 1; i >= 0; i--)
        {
            switch (objects[i])
            {
                case DevicePinObject p:
                    if (layout.DesignPinDescription(p) is { } desc && Hit(desc.Bounds))
                    {
                        return new(InlineTextKind.PinDescription, p, p.Description, desc, Multiline: true);
                    }
                    var name = layout.DesignPinName(p);
                    if (Hit(name.Bounds))
                    {
                        return new(InlineTextKind.PinName, p, p.Name, name, Multiline: false);
                    }
                    break;
                case DeviceObject d:
                    if (layout.DeviceLabel(d) is { } label)
                    {
                        if (Hit(label.Lines[0].Bounds))
                        {
                            return new(InlineTextKind.DeviceReference, d, d.Reference, label.Lines[0], Multiline: false);
                        }
                        if (!TerminalStrips.IsTerminal(d) && !string.IsNullOrWhiteSpace(d.Description) && label.Lines.Count > 1 && Hit(label.Lines[1].Bounds))
                        {
                            return new(InlineTextKind.DeviceDescription, d, d.Description, label.Lines[1], Multiline: false);
                        }
                    }
                    if (TerminalStrips.IsTerminal(d) && layout.PinLabels(d).FirstOrDefault() is { } number && Hit(number.Bounds))
                    {
                        return new(InlineTextKind.TerminalNumber, d, d.TerminalNumber, number, Multiline: false);
                    }
                    break;
            }
        }
        foreach (var w in _wires)
        {
            // Şemada tam etiket gösteriliyorsa da düzenlenen kablo numarasıdır (etiketin geri kalanı hesaplanır)
            if (_activePage.FindWireData(w.From, w.To) is { } data && layout.WireText(_activePage, w, data) is { Length: > 0 } shown
                && layout.WireNumber(w, data, text: shown) is var t && Hit(t.Bounds))
            {
                return new(InlineTextKind.WireNumber, null, data.Number, t with { Text = data.Number }, Multiline: false, w);
            }
        }
        for (var i = objects.Count - 1; i >= 0; i--)
        {
            var o = objects[i];
            switch (o)
            {
                case PotentialObject pot when Hit(ObjectBounds.ConnectorBounds(pot)):
                    var h = Document.Settings.Text.PotentialNameHeight;
                    var at = pot.LocalToGlobal(new(0, -ConnectorGeometry.PotentialHeight - h * 0.8));
                    return new(InlineTextKind.PotentialName, pot, pot.Name, new PlacedText(pot.Name, at, h, TextAlign.Center, true), false);
                case PageLinkObject link when Hit(ObjectBounds.ConnectorBounds(link)):
                    var lh = Document.Settings.Text.LinkHeight;
                    var pos = link.LocalToGlobal(new(ConnectorGeometry.LinkArrowLength + 1.5, 0));
                    var align = link.Direction == PinDirection.Right ? TextAlign.Right : TextAlign.Left;
                    return new(InlineTextKind.PageLinkName, link, link.Name, new PlacedText(link.Name, pos, lh, align, false), false);
                case TextObject text when Hit(ObjectBounds.TextBounds(text)):
                    return new(InlineTextKind.Text, text, text.Text, new PlacedText(text.Text, text.Anchor, text.Height, text.Align, text.Bold), Multiline: true);
                case FieldObject f when !f.IsLogo && Hit(ObjectBounds.FieldBounds(f, Document))
                                        && TitleBlockFields.TryAssign(new ProjectInfo(), new Page(), f.Field, string.Empty):
                    var value = TitleBlockFields.ResolveField(Document, _activePage, f.Field);
                    return new(InlineTextKind.Field, f, value, new PlacedText(value, f.Anchor, f.Height, f.Align, f.Bold), Multiline: false);
                case DevicePinObject p when string.IsNullOrWhiteSpace(p.Description) && Hit(ObjectBounds.Get(p, Catalog)):
                    // Açıklaması olmayan pin: açıklama varsayılan yerinde yazılır
                    var probe = (DevicePinObject)p.CloneWithNewId();
                    probe.Description = "M";
                    var place = layout.DesignPinDescription(probe)!.Value with { Text = string.Empty };
                    return new(InlineTextKind.PinDescription, p, string.Empty, place, Multiline: true);
            }
        }
        return null;
    }

    /// <summary>Cihaz etiketi başka yerleşimlerde (kontak, PLC kanalı...) de kullanılıyor mu.</summary>
    public bool ReferenceIsShared(DeviceObject d) =>
        DeviceRegistry.Placements(Document, d.Reference).Any(x => !ReferenceEquals(x.Placement, d));

    /// <summary>
    /// Yerinde yazılan değeri uygular (tek geri alma adımı). Cihaz etiketinde <paramref name="allParts"/> ise aynı
    /// etiketli bütün parçalar ve cihaz kaydı yeniden adlandırılır. Uygulanamazsa nedeni döner, başarıda null.
    /// </summary>
    public string? ApplyInlineText(InlineTextTarget target, string value, bool allParts = false)
    {
        var text = target.Multiline ? value.Replace("\r", string.Empty, StringComparison.Ordinal).Trim() : value.Trim();
        if (text == target.Text)
        {
            return null;
        }
        switch (target.Kind, target.Owner)
        {
            case (InlineTextKind.DeviceReference, DeviceObject d):
                if (text.Length == 0)
                {
                    return "Etiket boş olamaz.";
                }
                if (allParts)
                {
                    return RenameDevice(d.Reference, text);
                }
                RenameReference(d, text);
                return null;
            case (InlineTextKind.DeviceDescription, DeviceObject d):
                SetProperty(d, "İşlev metni", () => d.Description, x => d.Description = x, text);
                return null;
            case (InlineTextKind.PinName, DevicePinObject p):
                if (text.Length == 0)
                {
                    return "Pin adı boş olamaz.";
                }
                SetProperty(p, "Pin adı", () => p.Name, x => p.Name = x, text);
                return null;
            case (InlineTextKind.PinDescription, DevicePinObject p):
                SetProperty(p, "Pin açıklaması", () => p.Description, x => p.Description = x, text);
                return null;
            case (InlineTextKind.TerminalNumber, DeviceObject d):
                SetProperty(d, "Klemens no", () => d.TerminalNumber, x => d.TerminalNumber = x, text);
                return null;
            case (InlineTextKind.WireNumber, _) when target.Wire is { } w && _activePage.FindWireData(w.From, w.To) is { } data:
                var copy = data.Clone();
                copy.Number = text;
                copy.NumberLocked = text.Length > 0; // elle yazılan numarayı otomatik numaralandırma değiştirmesin
                SetWireData(w, copy);
                return null;
            case (InlineTextKind.PotentialName, PotentialObject pot):
                if (text.Length == 0)
                {
                    return "Potansiyel adı boş olamaz.";
                }
                SetProperty(pot, "Potansiyel adı", () => pot.Name, x => pot.Name = x, text);
                return null;
            case (InlineTextKind.PageLinkName, PageLinkObject link):
                if (text.Length == 0)
                {
                    return "Bağlantı adı boş olamaz.";
                }
                SetProperty(link, "Bağlantı adı", () => link.Name, x => link.Name = x, text);
                return null;
            case (InlineTextKind.Text, TextObject t):
                if (text.Length == 0)
                {
                    return "Metin boş olamaz (silmek için Del).";
                }
                SetProperty(t, "Metin", () => t.Text, x => t.Text = x, text);
                return null;
            case (InlineTextKind.Field, FieldObject f):
                var info = Document.Project;
                var page = _activePage;
                SetDocumentProperty(TitleBlockFields.LabelOf(f.Field), () => TitleBlockFields.Raw(info, page, f.Field),
                    v => TitleBlockFields.TryAssign(info, page, f.Field, v), text, f.Field == TitleBlockFields.PageTitle ? page : null);
                return null;
        }
        return "Bu yazı burada düzenlenemiyor.";
    }

    /// <summary>
    /// Cihazı bütün parçalarıyla yeniden adlandırır (bobin, kontaklar, PLC kanalları ve cihaz kaydı). Yeni etiket
    /// başka bir cihazda kullanılıyorsa yapılmaz.
    /// </summary>
    public string? RenameDevice(string oldReference, string newReference)
    {
        if (DeviceRegistry.Find(Document, newReference) is not null
            || DeviceRegistry.Placements(Document, newReference).Any())
        {
            return $"{newReference} başka bir cihazda kullanılıyor.";
        }
        var commands = new List<IEditCommand>();
        foreach (var (page, placement) in DeviceRegistry.Placements(Document, oldReference).Select(x => (x.Page, x.Placement)).ToList())
        {
            var p = placement;
            commands.Add(new SetPropertyCommand<string>("Tanım", v => p.Reference = v, p.Reference, newReference, p, page));
        }
        if (DeviceRegistry.Find(Document, oldReference) is { } record)
        {
            commands.Add(new SetPropertyCommand<string>("Cihaz etiketi", v => record.Reference = v, record.Reference, newReference));
        }
        if (commands.Count > 0)
        {
            Execute(new CompositeCommand($"{oldReference} → {newReference}", commands), null);
        }
        return null;
    }
}
