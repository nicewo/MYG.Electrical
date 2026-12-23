using MYG.Electrical.Core.Devices;

namespace MYG.Electrical.Core.Editing;

public sealed partial class EditorSession
{
    /// <summary>Pin işlev yazısını değiştirir (boş metin siler). Geri alınabilir.</summary>
    public void SetPinText(Model.DeviceObject d, string pinId, string text)
    {
        text = text.Trim();
        if (d.PinText(pinId) == text)
        {
            return;
        }
        var before = new Dictionary<string, string>(d.PinTexts);
        var after = new Dictionary<string, string>(d.PinTexts);
        if (text.Length == 0)
        {
            after.Remove(pinId);
        }
        else
        {
            after[pinId] = text;
        }
        var page = Document.Pages.FirstOrDefault(p => p.Objects.Contains(d)) ?? ActivePage;
        Execute(new SetPropertyCommand<Dictionary<string, string>>($"Pin işlevi {d.PinLabel(pinId)}", v => d.PinTexts = v, before, after, d, page), [d.Id]);
    }

    /// <summary>
    /// Kanal tablosundan toplu pin işlev yazısı: cihaz başına tek komut, hepsi tek geri alma adımı.
    /// Değişen kanal sayısını döndürür.
    /// </summary>
    public int SetPinTexts(IEnumerable<(Model.DeviceObject Device, string PinId, string Text)> changes)
    {
        var groups = changes
            .Select(c => (c.Device, c.PinId, Text: c.Text.Trim()))
            .Where(c => c.Device.PinText(c.PinId) != c.Text)
            .GroupBy(c => c.Device)
            .ToList();
        if (groups.Count == 0)
        {
            return 0;
        }
        var count = 0;
        using (BeginBatch("Kanal işlevleri"))
        {
            foreach (var g in groups)
            {
                var d = g.Key;
                var before = new Dictionary<string, string>(d.PinTexts);
                var after = new Dictionary<string, string>(d.PinTexts);
                foreach (var (_, pinId, text) in g)
                {
                    if (text.Length == 0)
                    {
                        after.Remove(pinId);
                    }
                    else
                    {
                        after[pinId] = text;
                    }
                    count++;
                }
                var page = Document.Pages.FirstOrDefault(p => p.Objects.Contains(d)) ?? ActivePage;
                Execute(new SetPropertyCommand<Dictionary<string, string>>($"Kanal işlevleri {d.Reference}", v => d.PinTexts = v, before, after, d, page), [d.Id]);
            }
        }
        return count;
    }

    /// <summary>
    /// Kütüphanede düzenlenen cihazın ticari bilgilerini projede o şablondan konmuş cihazlara uygular
    /// (üretici, model, sipariş no, kategori, katalog). Açıklama yalnızca projede değiştirilmediyse güncellenir.
    /// Kimlik değiştiyse (yerleşik cihazın kullanıcı kopyası) cihazlar yeni şablona bağlanır.
    /// Tek geri alma adımı. Güncellenen cihaz sayısını döndürür.
    /// </summary>
    public int ApplyDeviceTemplate(DeviceTemplate old, DeviceTemplate updated)
    {
        var records = Document.Devices.Where(r => r.TemplateId == old.Id).ToList();
        if (records.Count == 0)
        {
            return 0;
        }
        var oldDescription = old.Description.Length > 0 ? old.Description : old.Name;
        var newDescription = updated.Description.Length > 0 ? updated.Description : updated.Name;
        var count = 0;
        using (BeginBatch($"Kütüphaneden güncelle: {updated.Name}"))
        {
            foreach (var r in records)
            {
                var before = (r.Manufacturer, r.Model, r.OrderNumber, r.Category, r.Datasheet, r.Description, r.TemplateId);
                SetDocumentProperty("Cihaz şablonu", () => r.TemplateId, v => r.TemplateId = v, updated.Id);
                SetDocumentProperty("Üretici", () => r.Manufacturer, v => r.Manufacturer = v, updated.Manufacturer);
                SetDocumentProperty("Model", () => r.Model, v => r.Model = v, updated.Model);
                SetDocumentProperty("Sipariş no", () => r.OrderNumber, v => r.OrderNumber = v, updated.OrderNumber);
                SetDocumentProperty("Kategori", () => r.Category, v => r.Category = v, updated.Category);
                SetDocumentProperty("Katalog", () => r.Datasheet, v => r.Datasheet = v, updated.Datasheet);
                var footprintChanged = false;
                if (!Footprint.Same(r.Footprint, updated.Footprint) && (r.Footprint is null || Footprint.Same(r.Footprint, old.Footprint)))
                {
                    SetDocumentProperty("Ölçüler", () => r.Footprint, v => r.Footprint = v, updated.Footprint?.Clone());
                    footprintChanged = true;
                }
                if (r.Description == oldDescription)
                {
                    SetDocumentProperty("Açıklama", () => r.Description, v => r.Description = v, newDescription);
                }
                if (ContactSlot.Format(r.Contacts) == ContactSlot.Format(old.Contacts) && ContactSlot.Format(updated.Contacts) != ContactSlot.Format(r.Contacts))
                {
                    var contacts = updated.Contacts.Select(c => c.Clone()).ToList();
                    SetDocumentProperty("Kontaklar", () => r.Contacts, v => r.Contacts = v, contacts);
                    count++;
                    continue;
                }
                if (footprintChanged || before != (r.Manufacturer, r.Model, r.OrderNumber, r.Category, r.Datasheet, r.Description, r.TemplateId))
                {
                    count++;
                }
            }
        }
        if (count > 0)
        {
            NotifyPageChanged();
        }
        return count;
    }
}
