using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.App.Services;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Symbols;
using MYG.Electrical.Infrastructure.Library;

namespace MYG.Electrical.App.ViewModels;

/// <summary>
/// Kullanıcı kütüphanesi: klasör seçimi (bulut klasörü → birden fazla bilgisayar), klasör izleme ve canlı
/// yeniden yükleme, cihaz düzenleme ve silme.
/// </summary>
public sealed partial class MainViewModel
{
    private LibraryWatcher? _libraryWatcher;

    public RelayCommand LibraryFolderCommand { get; }
    public RelayCommand OpenLibraryFolderCommand { get; }

    /// <summary>Kullanılan kütüphane klasörü (durum çubuğu ve menü ipucu).</summary>
    public string LibraryFolderText => Settings.LibraryRoot;

    private void StartLibraryWatcher()
    {
        _libraryWatcher?.Dispose();
        _libraryWatcher = null;
        var root = Settings.LibraryRoot;
        try
        {
            if (!Settings.LibraryUnavailable)
            {
                Directory.CreateDirectory(root);
            }
            _libraryWatcher = new LibraryWatcher(root);
            _libraryWatcher.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() => ReloadUserLibrary(announce: true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _log.Warning(ex, "Kütüphane klasörü izlenemiyor: {Folder}", root);
        }
    }

    /// <summary>
    /// Kütüphane klasöründeki kullanıcı sembol ve cihazlarını yeniden okur (başka bilgisayarda eklenen, değişen,
    /// silinen). Okunamayan dosya varsa (eşitleme sürerken yarım dosya) silme yapılmaz, sonraki değişiklikte tamamlanır.
    /// </summary>
    private void ReloadUserLibrary(bool announce)
    {
        var root = Settings.LibraryRoot;
        var warnings = new List<string>();
        var symbols = SymbolLibraryLoader.ReadDirectory(Path.Combine(root, "Symbols"), warnings);
        var symbolChanges = 0;
        if (_catalog is SymbolCatalog catalog)
        {
            foreach (var s in symbols)
            {
                var current = catalog.Find(s.Id);
                if (current is { IsUserDefined: false } || (current is not null && SameJson(current, s)))
                {
                    continue;
                }
                if (catalog.AddOrReplace(s))
                {
                    symbolChanges++;
                }
            }
        }
        var readFailed = warnings.Count > 0;
        var templates = DeviceLibraryLoader.ReadDirectory(Path.Combine(root, "Devices"), warnings, _catalog);
        bool deviceChanged;
        if (readFailed || warnings.Count > 0)
        {
            // Yarım dosya: yalnız ekle/değiştir, silme
            deviceChanged = false;
            foreach (var t in templates)
            {
                if (Devices.Find(t.Id) is not { } cur || (cur.IsUserDefined && !SameJson(cur, t)))
                {
                    deviceChanged |= Devices.AddOrReplace(t);
                }
            }
            foreach (var w in warnings)
            {
                _log.Warning("Kütüphane yeniden yükleme: {Warning}", w);
            }
        }
        else
        {
            deviceChanged = Devices.ReloadUser(templates);
        }
        if (symbolChanges == 0 && !deviceChanged)
        {
            return;
        }
        Library.Sync();
        if (symbolChanges > 0)
        {
            Canvas?.RefreshAll();
        }
        _log.Information("Kütüphane yeniden yüklendi: {Symbols} sembol değişti, cihazlar {Devices}", symbolChanges, deviceChanged ? "değişti" : "aynı");
        if (announce)
        {
            StatusMessage = "Kütüphane güncellendi (kütüphane klasöründe değişiklik: başka bilgisayar veya eşitleme).";
        }
    }

    private static bool SameJson<T>(T a, T b) =>
        JsonSerializer.Serialize(a, SymbolLibraryLoader.JsonOptions) == JsonSerializer.Serialize(b, SymbolLibraryLoader.JsonOptions);

    private List<string> LibraryCategories() =>
        Devices.All.Select(d => d.Category).Concat(_catalog.All.Select(c => c.Category))
            .Concat(CreateDeviceViewModel.AllKinds.Select(k => k.Value.Category))
            .Distinct().Order(StringComparer.CurrentCulture).ToList();

    /// <summary>Kütüphanedeki cihazı düzenler; yerleşik cihazda kullanıcı kopyası oluşturur.</summary>
    private void EditLibraryDevice(LibraryItemViewModel item)
    {
        if (item.Template is not { } template)
        {
            return;
        }
        var used = Session.Document.Devices.Count(r => r.TemplateId == template.Id);
        var vm = new EditDeviceViewModel(template, LibraryCategories(), used, Settings.LibraryRoot);
        if (!_dialogs.ShowEditDevice(vm))
        {
            return;
        }
        var info = vm.ToInfo();
        var updated = template.IsUserDefined
            ? template.WithInfo(info)
            : template.WithInfo(info, DeviceBuilder.Unique(DeviceBuilder.UserDevicePrefix + DeviceBuilder.Slug(info.Name),
                id => Devices.Find(id) is not null || File.Exists(_userLibrary.DeviceFileOf(id))));
        try
        {
            _userLibrary.SaveDevice(updated);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Cihaz kaydedilemedi: {Id}", updated.Id);
            _dialogs.ShowError($"Cihaz kütüphaneye kaydedilemedi:\n{ex.Message}");
            return;
        }
        Devices.AddOrReplace(updated);
        Library.Sync(updated.Id);
        var applied = vm.UpdateProject ? Session.ApplyDeviceTemplate(template, updated) : 0;
        StatusMessage = (template.IsUserDefined ? $"'{updated.Name}' güncellendi." : $"'{updated.Name}' kullanıcı kütüphanesine kopya olarak kaydedildi.")
            + (applied > 0 ? $" Projede {applied} cihaz güncellendi (geri alınabilir)." : "");
        _log.Information("Kütüphane cihazı düzenlendi: {Id} → {File}", updated.Id, _userLibrary.DeviceFileOf(updated.Id));
    }

    /// <summary>Kullanıcı cihazını kütüphaneden siler. Projelerdeki cihazlar etkilenmez (sembol projeye gömülü).</summary>
    private void DeleteLibraryDevice(LibraryItemViewModel item)
    {
        if (item.Template is not { IsUserDefined: true } template)
        {
            return;
        }
        var used = Session.Document.Devices.Count(r => r.TemplateId == template.Id);
        if (!_dialogs.Confirm($"'{template.Name}' kütüphaneden silinsin mi?\n\n" +
                              (used > 0 ? $"Açık projede bu cihazdan {used} adet var; onlar projede kalır. " : "") +
                              "Kütüphane klasörü paylaşılıyorsa diğer bilgisayarlardan da kalkar."))
        {
            return;
        }
        // Cihazın kendi sembolü (çizimden oluşturulmuş) başka cihaz kullanmıyorsa o da silinir
        var symbol = _catalog.Find(template.Symbol);
        var removeSymbol = symbol is { IsUserDefined: true } && symbol.Id.StartsWith(DeviceBuilder.UserSymbolPrefix, StringComparison.Ordinal)
                           && !Devices.All.Any(d => d.Id != template.Id && (d.Symbol == symbol.Id || d.Parts.Contains(symbol.Id)));
        try
        {
            _userLibrary.DeleteDevice(template.Id);
            if (removeSymbol)
            {
                _userLibrary.DeleteSymbol(symbol!.Id);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Cihaz silinemedi: {Id}", template.Id);
            _dialogs.ShowError($"Cihaz silinemedi:\n{ex.Message}");
            return;
        }
        Devices.Remove(template.Id);
        // Açık projede kullanılan sembol katalogda kalır (çizim bozulmasın); yeniden açılışta projeden gelir
        if (removeSymbol && _catalog is SymbolCatalog catalog && !UsesSymbol(symbol!.Id))
        {
            catalog.Remove(symbol.Id);
        }
        Library.Sync();
        StatusMessage = $"'{template.Name}' kütüphaneden silindi.";
        _log.Information("Kütüphane cihazı silindi: {Id}", template.Id);
    }

    private bool UsesSymbol(string symbolId) =>
        Session.Document.Pages.SelectMany(p => p.Objects).OfType<SymbolObject>().Any(o => o.SymbolId == symbolId);

    /// <summary>
    /// Kütüphane klasörünü değiştirir (bulut klasörü seçilirse diğer bilgisayarlar da aynı klasörü seçer).
    /// Boş klasöre geçerken mevcut kütüphane kopyalanabilir; dolu klasöre geçerken bu bilgisayardakiler eklenebilir.
    /// </summary>
    private void ChooseLibraryFolder() => PickLibraryFolder();

    /// <summary>
    /// İlk açılışta (veya güncellemeden sonra) kütüphane klasörü hiç onaylanmadıysa sorar: varsayılanı kullan ya da
    /// klasör seç (bulut). Seçim yapılınca bir daha sorulmaz; pencere kapatılırsa sonraki açılışta yine sorulur.
    /// </summary>
    public void AskLibraryFolderOnFirstRun()
    {
        if (Settings.Settings.LibraryFolderConfirmed)
        {
            return;
        }
        if (!string.IsNullOrWhiteSpace(Settings.Settings.LibraryFolder))
        {
            ConfirmLibraryFolder(); // eski sürümde elle ayarlanmış
            return;
        }
        var answer = _dialogs.AskYesNoCancel(
            "Kütüphane klasörü henüz seçilmedi.\n\n" +
            "Semboller, cihazlar ve kapak şablonları bu klasörde tutulur. Bulut klasörü (OneDrive, Google Drive, Dropbox) " +
            "seçerseniz diğer bilgisayarlarınız da aynı kütüphaneyi kullanır.\n\n" +
            $"Evet: klasör seç\nHayır: varsayılanı kullan ({AppSettingsService.AppDataFolder})\nİptal: sonra sor",
            "Kütüphane klasörü");
        if (answer is null)
        {
            return;
        }
        if (answer == true)
        {
            PickLibraryFolder(); // klasör penceresi iptal edilirse sonraki açılışta yine sorulur
            return;
        }
        ConfirmLibraryFolder();
        StatusMessage = $"Kütüphane klasörü: {Settings.LibraryRoot} (Araçlar → Kütüphane klasörü… ile değiştirilebilir).";
    }

    private void ConfirmLibraryFolder()
    {
        Settings.Settings.LibraryFolderConfirmed = true;
        Settings.Save();
    }

    /// <summary>Klasör seçtirir ve geçer. Klasör seçildiyse (aynı klasör dahil) true.</summary>
    private bool PickLibraryFolder()
    {
        var current = Settings.LibraryRoot;
        var picked = _dialogs.PickFolder("Kütüphane klasörü (semboller, cihazlar, kapak şablonları) — bulut klasörü seçebilirsiniz", current);
        if (picked is null)
        {
            return false;
        }
        picked = Path.GetFullPath(picked);
        if (string.Equals(picked.TrimEnd('\\', '/'), current.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
        {
            ConfirmLibraryFolder();
            return true;
        }
        var copied = 0;
        var currentHas = !Settings.LibraryUnavailable && UserLibraryStore.HasContent(current);
        if (currentHas)
        {
            var targetHas = UserLibraryStore.HasContent(picked);
            var answer = _dialogs.AskYesNoCancel(targetHas
                    ? $"Seçilen klasörde zaten kütüphane var:\n{picked}\n\nBu bilgisayardaki kütüphanede olup orada olmayan sembol, cihaz ve şablonlar da oraya eklensin mi?\n(Aynı adlı dosyalara dokunulmaz.)"
                    : $"Seçilen klasör boş:\n{picked}\n\nBu bilgisayardaki kütüphane (sembol, cihaz, kapak şablonları) oraya kopyalansın mı?",
                "Kütüphane klasörü");
            if (answer is null)
            {
                return false;
            }
            if (answer == true)
            {
                try
                {
                    copied = UserLibraryStore.CopyLibrary(current, picked);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _log.Error(ex, "Kütüphane kopyalanamadı: {From} → {To}", current, picked);
                    _dialogs.ShowError($"Kütüphane kopyalanamadı:\n{ex.Message}");
                    return false;
                }
            }
        }
        Settings.Settings.LibraryFolder = string.Equals(picked.TrimEnd('\\', '/'), AppSettingsService.AppDataFolder.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : picked;
        Settings.Settings.LibraryFolderConfirmed = true;
        Settings.Save();
        SwitchLibrary();
        StatusMessage = $"Kütüphane klasörü: {Settings.LibraryRoot}" + (copied > 0 ? $" ({copied} öğe kopyalandı)" : "")
            + $" · {Devices.All.Count(d => d.IsUserDefined)} kullanıcı cihazı.";
        _log.Information("Kütüphane klasörü değişti: {Folder} ({Copied} öğe kopyalandı)", Settings.LibraryRoot, copied);
        return true;
    }

    private void SwitchLibrary()
    {
        var root = Settings.LibraryRoot;
        _userLibrary = new UserLibraryStore(root);
        _coverTemplates = new CoverTemplateStore(root);
        StartLibraryWatcher();
        ReloadUserLibrary(announce: false);
        Library.Sync();
        OnPropertyChanged(nameof(LibraryFolderText));
    }

    private void OpenLibraryFolder()
    {
        var root = Settings.LibraryRoot;
        try
        {
            Directory.CreateDirectory(root);
            Process.Start(new ProcessStartInfo(root) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _dialogs.ShowError($"Klasör açılamadı:\n{root}\n{ex.Message}");
        }
    }
    // ---------- Kanal tablosu ----------

    private RelayCommand? _channelTableCommand;

    /// <summary>Proje → Kanal tablosu: seçili PLC/sürücü varsa ona süzülü açılır.</summary>
    public RelayCommand ChannelTableCommand => _channelTableCommand ??= new RelayCommand(() =>
        OpenChannelTable(Session.SelectedObjects.OfType<DeviceObject>().FirstOrDefault(Core.Plc.PlcChannels.HasChannels)));

    /// <summary>PLC / modül / sürücü kanal işlevlerini tablo hâlinde düzenler; Uygula → tek geri alma adımı.</summary>
    public void OpenChannelTable(DeviceObject? device)
    {
        var channels = Core.Plc.PlcChannels.All(Session.Document);
        if (channels.Count == 0)
        {
            _dialogs.ShowInfo("Projede kanal tablosu olan cihaz yok.\n\nPLC, G/Ç modülü ya da sürücü kutusu yerleştirin " +
                              "(kütüphane: PLC ve Otomasyon, Motor ve Sürücü).");
            return;
        }
        var network = Session.Network;
        var rows = channels.Select(c =>
        {
            return new ChannelRowViewModel(c, Core.Plc.PlcChannels.ConnectedTo(Session.Document, network, c), Core.Plc.PlcChannels.LocationOf(network, c));
        });
        var vm = new ChannelTableViewModel(rows, device?.Reference, _dialogs, Session.Document.Project.Name) { ExportTest = ExportIoTest };
        if (!_dialogs.ShowChannelTable(vm))
        {
            return;
        }
        var count = Session.SetPinTexts(vm.Changes());
        StatusMessage = count == 0 ? "Kanal tablosu: değişiklik yok." : $"Kanal tablosu: {count} kanal güncellendi (geri almak için Ctrl+Z).";
    }

    private RelayCommand? _ioTestCommand;

    /// <summary>Raporlar → Devreye alma G/Ç test listesi (PDF / Excel).</summary>
    public RelayCommand IoTestCommand => _ioTestCommand ??= new RelayCommand(() => ExportIoTest(null));

    /// <summary>
    /// Devreye alma test listesi: işlevi yazılı her kanal bir satır (işaret kutusu, test yöntemi, not alanı), sonda
    /// yedekler ve imza. PDF sahada basılıp elle doldurulur; Excel tablette işaretlenir.
    /// </summary>
    public void ExportIoTest(IReadOnlyList<Core.Plc.PlcChannel>? channels)
    {
        var doc = Session.Document;
        var table = Core.Plc.PlcChannels.CommissioningList(doc, Session.Network, out var spares, channels);
        if (table.Rows.Count == 0)
        {
            _dialogs.ShowInfo("Test listesine girecek kanal yok: önce kanal işlevlerini yazın (Proje → Kanal tablosu, Ctrl+Shift+K).");
            return;
        }
        var path = _dialogs.SaveFile($"{doc.Project.Name} GÇ test listesi", "PDF — basılıp elle doldurulur (*.pdf)|*.pdf|Excel (*.xlsx)|*.xlsx", "Devreye alma G/Ç test listesi");
        if (path is null)
        {
            return;
        }
        try
        {
            if (Path.GetExtension(path).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                Infrastructure.Reports.XlsxReportWriter.Write([Core.Pages.OutputText.Translate(table, doc)], path);
            }
            else
            {
                using var stream = File.Create(path);
                Infrastructure.Pdf.ChecklistPdf.Write(table, doc.Project, "Devreye alma G/Ç test listesi", spares, stream, Core.Pages.OutputText.Of(doc));
            }
            StatusMessage = $"G/Ç test listesi: {table.Rows.Count} kanal, {spares.Sum(s => s.Addresses.Split(',').Length)} yedek → {Path.GetFileName(path)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Test listesi yazılamadı: {Path}", path);
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}\n\nDosya açıksa kapatıp tekrar deneyin.");
        }
    }

    private RelayCommand? _orderListCommand;

    /// <summary>Raporlar → Sipariş listesi (MyG Sipariş Form için .mygsip).</summary>
    public RelayCommand OrderListCommand => _orderListCommand ??= new RelayCommand(ExportOrderList);

    /// <summary>
    /// Malzeme listesini MyG Sipariş Form'un okuyacağı dosyaya yazar. Üretici/model bilgisi eksik cihazlar varsa önce
    /// sorar (siparişte "Bilgisi eksik" kategorisinde etiketleriyle görünürler).
    /// </summary>
    private void ExportOrderList()
    {
        var doc = Session.Document;
        var items = Core.Reports.ProjectReports.OrderItems(doc);
        if (items.Count == 0)
        {
            _dialogs.ShowInfo("Projede sipariş listesine girecek cihaz ya da kablo yok.");
            return;
        }
        var missing = items.Where(i => i.Category == Core.Reports.OrderItem.MissingCategory).SelectMany(i => i.References).ToList();
        if (missing.Count > 0 && !_dialogs.Confirm(
                $"{missing.Count} cihazın üretici / model / sipariş numarası girilmemiş:\n{string.Join(", ", missing.Take(30))}{(missing.Count > 30 ? " …" : "")}\n\n" +
                "Listede \"Bilgisi eksik\" kategorisinde etiketleriyle yer alacaklar. Yine de devam edilsin mi?\n" +
                "(Bilgileri girmek için: cihaza çift tıklayın ya da kütüphaneden ürün seçin.)"))
        {
            return;
        }
        var path = _dialogs.SaveFile($"{doc.Project.Name} siparis{Infrastructure.Reports.OrderListWriter.Extension}",
            $"MyG Sipariş Form listesi (*{Infrastructure.Reports.OrderListWriter.Extension})|*{Infrastructure.Reports.OrderListWriter.Extension}", "Sipariş listesi");
        if (path is null)
        {
            return;
        }
        try
        {
            Infrastructure.Reports.OrderListWriter.Write(doc, items, path);
            StatusMessage = $"Sipariş listesi: {items.Count} kalem → {Path.GetFileName(path)} (Sipariş Form → Projeden malzeme listesi)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Sipariş listesi yazılamadı: {Path}", path);
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}");
        }
    }

    private RelayCommand? _smartScriptCommand;

    /// <summary>Pano → Kablo etiketleri — WAGO Smart Script (Excel): her kablo ucu bir satır.</summary>
    public RelayCommand SmartScriptCommand => _smartScriptCommand ??= new RelayCommand(ExportSmartScript);

    private void ExportSmartScript()
    {
        var doc = Session.Document;
        var table = Core.Cabinet.WiringList.SmartScriptMarkers(doc, Session.Network);
        if (table.Rows.Count == 0)
        {
            _dialogs.ShowInfo("Etiketlenecek kablo yok: şemada cihazdan cihaza kablo çizilmemiş.");
            return;
        }
        var path = _dialogs.SaveFile($"{doc.Project.Name} kablo etiketleri", "Excel (*.xlsx)|*.xlsx", "WAGO Smart Script kablo etiketleri");
        if (path is null)
        {
            return;
        }
        try
        {
            Infrastructure.Reports.XlsxReportWriter.Write([table], path);
            StatusMessage = $"Smart Script: {table.Rows.Count} kablo ucu etiketi → {Path.GetFileName(path)} (Smart Script'te Veri içe aktar → bu dosya → \"Etiket\" sütunu)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "Smart Script dosyası yazılamadı: {Path}", path);
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}\n\nDosya açıksa kapatıp tekrar deneyin.");
        }
    }

    private RelayCommand? _doorDxfCommand;

    /// <summary>Pano → Kapak delik planı (DXF): kapak sayfalarındaki delik/kesimler gerçek mm ölçüde.</summary>
    public RelayCommand DoorDxfCommand => _doorDxfCommand ??= new RelayCommand(ExportDoorDxf);

    private void ExportDoorDxf()
    {
        var doc = Session.Document;
        var cutouts = Core.Cabinet.DoorCutouts.All(doc, out var missing);
        if (cutouts.Count == 0)
        {
            _dialogs.ShowInfo(missing.Count > 0
                ? $"Kapaktaki {missing.Count} cihazın kesim ölçüsü bilinmiyor ({string.Join(", ", missing.Take(10).Select(m => m.Device.Reference))}).\nCihaz ölçüsünde kesim şekli ve ölçüsünü girin."
                : "Kapak (ön yüz) sayfasında kapağa monte cihaz yok. Pano → Yeni pano yerleşimi sayfası ile kapak sayfası ekleyin.");
            return;
        }
        if (missing.Count > 0 && !_dialogs.Confirm(
                $"{missing.Count} kapak cihazının kesim ölçüsü bilinmiyor ve DXF'e girmeyecek: {string.Join(", ", missing.Take(15).Select(m => m.Device.Reference))}\n\nYine de devam edilsin mi?"))
        {
            return;
        }
        var path = _dialogs.SaveFile($"{doc.Project.Name} kapak delik plani.dxf", "DXF (*.dxf)|*.dxf", "Kapak delik planı (DXF)");
        if (path is null)
        {
            return;
        }
        try
        {
            var n = Infrastructure.Reports.DoorDxfWriter.Write(doc, path);
            var standard = cutouts.Count(c => c.Standard);
            StatusMessage = $"Kapak delik planı: {n} kesim → {Path.GetFileName(path)}" + (standard > 0 ? $" ({standard} standart ölçü, katalogdan doğrulayın)" : "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "DXF yazılamadı: {Path}", path);
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}");
        }
    }

    private RelayCommand? _plateDxfCommand;
    private RelayCommand? _arrangeDoorCommand;

    /// <summary>Pano → Plaka delik planı (DXF): ray/kanal vida delikleri ve plaka cihazı bağlantı delikleri.</summary>
    public RelayCommand PlateDxfCommand => _plateDxfCommand ??= new RelayCommand(ExportPlateDxf);

    /// <summary>Pano → Kapağı diz: kapak sayfasındaki cihazları düzenli satırlara dizer (tek geri alma).</summary>
    public RelayCommand ArrangeDoorCommand => _arrangeDoorCommand ??= new RelayCommand(() =>
    {
        if (!Session.IsPanelPage || !Session.ActivePage.PanelFront)
        {
            _dialogs.ShowInfo("Önce kapak (ön yüz) sayfasını açın.");
            return;
        }
        var n = Session.ArrangeDoor();
        StatusMessage = n == 0 ? "Kapak zaten düzenli." : $"Kapak dizildi: {n} cihaz taşındı (geri almak için Ctrl+Z).";
    });

    private void ExportPlateDxf()
    {
        var doc = Session.Document;
        var holes = Core.Cabinet.PlateDrilling.All(doc, out var missing);
        if (holes.Count == 0)
        {
            _dialogs.ShowInfo("Montaj plakası sayfasında ray, kanal ya da delik aralığı girilmiş plaka cihazı yok.");
            return;
        }
        if (missing.Count > 0 && !_dialogs.Confirm(
                $"{missing.Count} plaka cihazının bağlantı delikleri girilmemiş ve DXF'e girmeyecek: {string.Join(", ", missing.Take(15).Select(m => m.Device.Reference))}\n\nYine de devam edilsin mi?"))
        {
            return;
        }
        var path = _dialogs.SaveFile($"{doc.Project.Name} plaka delik plani.dxf", "DXF (*.dxf)|*.dxf", "Plaka delik planı (DXF)");
        if (path is null)
        {
            return;
        }
        try
        {
            var n = Infrastructure.Reports.PlateDxfWriter.Write(doc, path);
            StatusMessage = $"Plaka delik planı: {n} delik → {Path.GetFileName(path)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(ex, "DXF yazılamadı: {Path}", path);
            _dialogs.ShowError($"Dosya yazılamadı:\n{ex.Message}");
        }
    }
}
