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
    DevicePart,
    DeviceOrderNumber,
    DeviceManufacturer,
    DeviceModel,
    BoxReference,
    BoxDescription,
    DevicePinText,
}

/// <summary>
/// Çift tıkla yerinde düzenlenecek yazı: türü, sahibi, şu anki metni ve ekrandaki yeri (düzenleme kutusu oraya,
/// aynı boy ve hizada açılır).
/// </summary>
public sealed record InlineTextTarget(InlineTextKind Kind, DrawingObject? Owner, string Text, PlacedText Placement, bool Multiline,
    WireConnection? Wire = null, string? PinId = null)
{
    /// <summary>Kullanıcıya gösterilen ad (durum çubuğu, geri alma).</summary>
    public string Title => Kind switch
    {
        InlineTextKind.DeviceReference => "Cihaz etiketi",
        InlineTextKind.DeviceDescription => "İşlev metni",
        InlineTextKind.PinName => "Pin adı",
        InlineTextKind.PinDescription => "Pin açıklaması",
        InlineTextKind.TerminalNumber => "Klemens no",
        InlineTextKind.DevicePart => "Marka / model",
        InlineTextKind.DeviceOrderNumber => "Sipariş no",
        InlineTextKind.DeviceManufacturer => "Üretici",
        InlineTextKind.DeviceModel => "Model",
        InlineTextKind.BoxReference => "Kutu tanımı",
        InlineTextKind.BoxDescription => "Kutu açıklaması",
        InlineTextKind.DevicePinText => "Pin işlevi",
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
                case RectangleObject box when box.IsDeviceBox:
                    var boxLines = layout.DesignBoxLabel(box);
                    if (Hit(boxLines[0].Bounds) && (box.Dashed || box.DeviceReference.Length > 0))
                    {
                        return new(InlineTextKind.BoxReference, box, box.DeviceReference, boxLines[0], Multiline: false);
                    }
                    if (Hit(boxLines[1].Bounds) && (box.Dashed || box.DeviceDescription.Length > 0))
                    {
                        return new(InlineTextKind.BoxDescription, box, box.DeviceDescription, boxLines[1], Multiline: true);
                    }
                    break;
                case DeviceObject d:
                    if (layout.DeviceLabel(d) is { } label)
                    {
                        if (Hit(label.Lines[0].Bounds))
                        {
                            return new(InlineTextKind.DeviceReference, d, d.Reference, label.Lines[0], Multiline: false);
                        }
                        // İşlev metni satırı: tanımdan sonra (EPLAN'da çapraz referans satırlarından sonra) metni aynı olan ilk satır
                        var descLine = TerminalStrips.IsTerminal(d) || string.IsNullOrWhiteSpace(d.Description)
                            ? null
                            : label.Lines.Skip(1).Cast<PlacedText?>().FirstOrDefault(l => l!.Value.Text == d.Description);
                        if (descLine is { } dl && Hit(dl.Bounds))
                        {
                            return new(InlineTextKind.DeviceDescription, d, d.Description, dl, Multiline: false);
                        }
                        // Marka/model ve sipariş no satırları cihaz kaydını düzenler
                        if (!TerminalStrips.IsTerminal(d) && DeviceRegistry.Find(Document, d.Reference) is { } rec)
                        {
                            var parts = layout.PartInfoLines(d).ToList();
                            foreach (var line in label.Lines.Skip(1).Where(l => Hit(l.Bounds)))
                            {
                                if (layout.Display.EplanLabels)
                                {
                                    var kind = line.Text == rec.Manufacturer.Trim() ? InlineTextKind.DeviceManufacturer
                                        : line.Text == rec.Model.Trim() ? InlineTextKind.DeviceModel
                                        : line.Text == rec.OrderNumber.Trim() ? InlineTextKind.DeviceOrderNumber
                                        : (InlineTextKind?)null;
                                    if (kind is { } k && parts.Contains(line.Text))
                                    {
                                        return new(k, d, line.Text, line, Multiline: false);
                                    }
                                    continue;
                                }
                                if (parts.Count > 0 && line.Text == parts[0] && (rec.Manufacturer.Length > 0 || rec.Model.Length > 0))
                                {
                                    return new(InlineTextKind.DevicePart, d, line.Text, line, Multiline: false);
                                }
                                if (rec.OrderNumber.Length > 0 && line.Text == rec.OrderNumber.Trim())
                                {
                                    return new(InlineTextKind.DeviceOrderNumber, d, line.Text, line, Multiline: false);
                                }
                            }
                        }
                    }
                    if (FindPinText(d, layout, Hit) is { } pinText)
                    {
                        return pinText;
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
                    // Çizimle aynı hesap; kutu yalnız adı kapsar
                    var drawn = PageLinkLayout.Texts(link, [.. Network.LinkDisplayTargets(link).Select(t => t.ToString()!)],
                        Document.Settings.Text, layout.Display.EplanPageLinks)[0];
                    var nameOnly = drawn with { Text = link.Name };
                    if (drawn.Align == TextAlign.Right)
                    {
                        var shift = drawn.Bounds.Width - nameOnly.Bounds.Width;
                        nameOnly = nameOnly with { Position = new(drawn.Position.X - shift, drawn.Position.Y) };
                    }
                    return new(InlineTextKind.PageLinkName, link, link.Name, nameOnly, false);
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

    /// <summary>
    /// Pin işlev yazısı: yazılı olanın üstüne ya da (giriş/çıkış pinlerinde) yazının geleceği yere çift tık.
    /// Düzenleme kutusu ilk satırın yerinde, çok satırlı açılır.
    /// </summary>
    private static InlineTextTarget? FindPinText(DeviceObject d, AnnotationLayout layout, Func<Rect2D, bool> hit)
    {
        foreach (var cp in d.ConnectionPoints)
        {
            var text = d.PinText(cp.Id);
            var editable = text.Length > 0 || cp.Function is PinFunction.Input or PinFunction.Output;
            if (!editable)
            {
                continue;
            }
            // Yazının (yoksa örnek yazının) satırları bu pin için hesaplanır
            var probe = (DeviceObject)d.CloneWithNewId();
            probe.PinTexts = new Dictionary<string, string> { [cp.Id] = text.Length > 0 ? text : "XXXXXX" };
            var lines = layout.PinFunctionTexts(probe).ToList();
            if (lines.Count == 0 || !lines.Any(l => hit(l.Bounds)))
            {
                continue;
            }
            var first = lines[0] with { Text = text };
            return new(InlineTextKind.DevicePinText, d, text, first, Multiline: true, PinId: cp.Id);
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
            case (InlineTextKind.DevicePinText, DeviceObject d) when target.PinId is { } pinId:
                SetPinText(d, pinId, text);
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
            case (InlineTextKind.BoxReference, RectangleObject box):
                SetProperty(box, "Kutu tanımı", () => box.DeviceReference, x => box.DeviceReference = x, NormalizeReference(text));
                return null;
            case (InlineTextKind.BoxDescription, RectangleObject box):
                SetProperty(box, "Kutu açıklaması", () => box.DeviceDescription, x => box.DeviceDescription = x, text);
                return null;
            case (InlineTextKind.DevicePart, DeviceObject d) when DeviceRegistry.Find(Document, d.Reference) is { } rec:
                var (maker, model) = SplitPart(rec.Manufacturer, text);
                using (BeginBatch("Marka / model"))
                {
                    SetDocumentProperty("Üretici", () => rec.Manufacturer, v => rec.Manufacturer = v, maker);
                    SetDocumentProperty("Model", () => rec.Model, v => rec.Model = v, model);
                }
                return null;
            case (InlineTextKind.DeviceManufacturer, DeviceObject d) when DeviceRegistry.Find(Document, d.Reference) is { } rec:
                SetDocumentProperty("Üretici", () => rec.Manufacturer, v => rec.Manufacturer = v, text);
                return null;
            case (InlineTextKind.DeviceModel, DeviceObject d) when DeviceRegistry.Find(Document, d.Reference) is { } rec:
                SetDocumentProperty("Model", () => rec.Model, v => rec.Model = v, text);
                return null;
            case (InlineTextKind.DeviceOrderNumber, DeviceObject d) when DeviceRegistry.Find(Document, d.Reference) is { } rec:
                SetDocumentProperty("Sipariş no", () => rec.OrderNumber, v => rec.OrderNumber = v, text);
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

    /// <summary>Cihaz tanımı yazımı: baştaki "-" yoksa eklenir ("A5" → "-A5"); boş kalabilir.</summary>
    public static string NormalizeReference(string text)
    {
        var t = text.Trim();
        return t.Length == 0 || t[0] is '-' or '=' or '+' ? t : "-" + t;
    }

    /// <summary>
    /// "Marka model" satırını ayırır: mevcut marka ile başlıyorsa geri kalanı model; değilse ilk kelime marka,
    /// tek kelimeyse yalnız model (marka korunur).
    /// </summary>
    public static (string Manufacturer, string Model) SplitPart(string currentManufacturer, string text)
    {
        var t = text.Trim();
        var m = currentManufacturer.Trim();
        if (m.Length > 0 && (t == m || t.StartsWith(m + " ", StringComparison.CurrentCultureIgnoreCase)))
        {
            return (m, t[m.Length..].Trim());
        }
        var space = t.IndexOf(' ', StringComparison.Ordinal);
        return space < 0 ? (m, t) : (t[..space], t[(space + 1)..].Trim());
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
