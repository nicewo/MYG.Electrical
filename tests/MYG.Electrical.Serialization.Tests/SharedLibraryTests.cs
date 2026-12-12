using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Infrastructure.Library;
using MYG.Electrical.Symbols;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Paylaşılan (bulut) kütüphane klasörü: cihaz başına dosya, düzenleme, silme, iki bilgisayar senaryosu.</summary>
public class SharedLibraryTests
{
    private static DeviceBuildResult BuildPlc(string name)
    {
        var objects = new List<DrawingObject> { new RectangleObject { X = 100, Y = 100, Width = 60, Height = 20 } };
        var n = "X0";
        for (var i = 0; i < 3; i++)
        {
            objects.Add(new DevicePinObject { X = 105 + i * 10, Y = 95, Name = n, Function = PinFunction.Input });
            n = PinNaming.Next(n);
        }
        return DeviceBuilder.Build(objects, new DeviceBuildOptions { Name = name, Manufacturer = "Delta" }, _ => false);
    }

    private static string TempDir() => Directory.CreateTempSubdirectory("myg-shared-").FullName;

    private static (Core.Symbols.SymbolCatalog Catalog, DeviceLibrary Devices) Load(string root)
    {
        var catalog = BuiltInSymbolLibrary.CreateCatalog(Path.Combine(root, "Symbols"));
        return (catalog, BuiltInDeviceLibrary.Create(catalog, Path.Combine(root, "Devices")));
    }

    [Fact]
    public void Each_device_and_symbol_gets_its_own_file()
    {
        var dir = TempDir();
        try
        {
            var store = new UserLibraryStore(dir);
            var r = BuildPlc("Delta AS228T");
            store.Save(r.Symbol, r.Template);
            Assert.True(File.Exists(Path.Combine(dir, "Devices", "userdev.delta-as228t.json")));
            Assert.True(File.Exists(Path.Combine(dir, "Symbols", "user.delta-as228t.json")));
            Assert.False(File.Exists(Path.Combine(dir, "Devices", UserLibraryStore.LegacyFileName)));
            Assert.Equal("a_b_c.json", UserLibraryStore.FileNameOf("a:b/c"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Old_single_file_still_loads_and_items_move_out_when_saved_or_deleted()
    {
        var dir = TempDir();
        try
        {
            var a = BuildPlc("Eski A");
            var b = BuildPlc("Eski B");
            // Eski sürümün tek dosyası
            Directory.CreateDirectory(Path.Combine(dir, "Devices"));
            Directory.CreateDirectory(Path.Combine(dir, "Symbols"));
            File.WriteAllText(Path.Combine(dir, "Devices", UserLibraryStore.LegacyFileName),
                System.Text.Json.JsonSerializer.Serialize(new { formatVersion = 1, devices = new[] { a.Template, b.Template } }, Core.Symbols.SymbolLibraryLoader.JsonOptions));
            File.WriteAllText(Path.Combine(dir, "Symbols", UserLibraryStore.LegacyFileName),
                System.Text.Json.JsonSerializer.Serialize(new { formatVersion = 1, symbols = new[] { a.Symbol, b.Symbol } }, Core.Symbols.SymbolLibraryLoader.JsonOptions));
            var (_, devices) = Load(dir);
            Assert.Empty(devices.Warnings);
            Assert.NotNull(devices.Find(a.Template.Id));

            var store = new UserLibraryStore(dir);
            store.SaveDevice(a.Template.WithInfo(a.Template.Info with { OrderNumber = "AS228T-A" }));
            store.DeleteDevice(b.Template.Id);

            var (_, again) = Load(dir);
            Assert.Empty(again.Warnings); // kimlik çakışması yok: eski dosyadan çıkarıldı
            Assert.Equal("AS228T-A", again.Find(a.Template.Id)!.OrderNumber);
            Assert.Null(again.Find(b.Template.Id));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Edited_device_keeps_symbol_and_builtin_edit_becomes_a_user_copy()
    {
        var (_, devices) = Load(TempDirNoCreate());
        var builtIn = devices.All.First(d => !d.IsUserDefined && d.Manufacturer.Length > 0);
        var info = builtIn.Info with { OrderNumber = "ÖZEL-1", Keywords = [" stok ", "stok", ""], Properties = new Dictionary<string, string> { [" Güç "] = " 1,5 kW " } };
        Assert.False(devices.AddOrReplace(builtIn.WithInfo(info))); // yerleşik ezilemez
        var copy = builtIn.WithInfo(info, "userdev.kopya");
        Assert.True(copy.IsUserDefined);
        Assert.Equal((builtIn.Symbol, "ÖZEL-1"), (copy.Symbol, copy.OrderNumber));
        Assert.Equal(["stok"], copy.Keywords);
        Assert.Equal("1,5 kW", copy.Properties["Güç"]);
        Assert.True(devices.AddOrReplace(copy));
        Assert.True(devices.Remove("userdev.kopya"));
        Assert.False(devices.Remove(builtIn.Id));
    }

    private static string TempDirNoCreate() => Path.Combine(Path.GetTempPath(), "myg-none-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Contact_list_text_round_trips_and_reports_errors()
    {
        Assert.True(ContactSlot.TryParseList("NO 13-14; nc 21-22\nCO 11-12-14; Güç 1-2", out var slots, out _));
        Assert.Equal("NO 13-14; NC 21-22; CO 11-12-14; Güç 1-2", ContactSlot.Format(slots));
        Assert.True(ContactSlot.TryParseList("", out var empty, out _));
        Assert.Empty(empty);
        Assert.False(ContactSlot.TryParseList("CO 11-12", out _, out var e1));
        Assert.Contains("3 pin", e1);
        Assert.False(ContactSlot.TryParseList("XX 1-2", out _, out _));
    }

    [Fact]
    public void Two_computers_on_the_same_folder_see_each_others_devices()
    {
        var dir = TempDir();
        try
        {
            var pc1 = new UserLibraryStore(dir);
            var pc2 = new UserLibraryStore(dir);
            var r = BuildPlc("Ortak PLC");
            pc1.Save(r.Symbol, r.Template);

            var (catalog2, devices2) = Load(dir);
            Assert.NotNull(devices2.Find(r.Template.Id));

            // PC2 düzenler, PC1 yeniden okur
            pc2.SaveDevice(devices2.Find(r.Template.Id)!.WithInfo(r.Template.Info with { Model = "AS228T-A" }));
            var (catalog1, devices1) = Load(dir); // ilk açılış
            var extra = BuildPlc("PC2 cihazı");
            pc2.Save(extra.Symbol, extra.Template);
            pc2.DeleteDevice(r.Template.Id);
            var fresh = Core.Devices.DeviceLibraryLoader.ReadDirectory(Path.Combine(dir, "Devices"), new List<string>(),
                BuiltInSymbolLibrary.CreateCatalog(Path.Combine(dir, "Symbols")));
            Assert.True(devices1.ReloadUser(fresh));
            Assert.Null(devices1.Find(r.Template.Id));
            Assert.NotNull(devices1.Find(extra.Template.Id));
            Assert.False(devices1.ReloadUser(fresh)); // aynı içerik: değişiklik yok
            Assert.Contains(devices1.All, d => !d.IsUserDefined); // yerleşikler yerinde
            _ = catalog1;
            _ = catalog2;
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Copy_library_merges_old_single_files_of_two_computers()
    {
        var pcA = TempDir();
        var pcB = TempDir();
        var cloud = TempDir();
        try
        {
            void Legacy(string root, DeviceBuildResult r)
            {
                Directory.CreateDirectory(Path.Combine(root, "Devices"));
                Directory.CreateDirectory(Path.Combine(root, "Symbols"));
                File.WriteAllText(Path.Combine(root, "Devices", UserLibraryStore.LegacyFileName),
                    System.Text.Json.JsonSerializer.Serialize(new { formatVersion = 1, devices = new[] { r.Template } }, Core.Symbols.SymbolLibraryLoader.JsonOptions));
                File.WriteAllText(Path.Combine(root, "Symbols", UserLibraryStore.LegacyFileName),
                    System.Text.Json.JsonSerializer.Serialize(new { formatVersion = 1, symbols = new[] { r.Symbol } }, Core.Symbols.SymbolLibraryLoader.JsonOptions));
            }
            var a = BuildPlc("A cihazı");
            var b = BuildPlc("B cihazı");
            Legacy(pcA, a);
            Legacy(pcB, b);
            Directory.CreateDirectory(Path.Combine(pcA, "Templates", "Cover"));
            File.WriteAllText(Path.Combine(pcA, "Templates", "Cover", "Firma.json"), "{}");

            Assert.False(UserLibraryStore.HasContent(cloud));
            Assert.Equal(3, UserLibraryStore.CopyLibrary(pcA, cloud)); // cihaz + sembol (eski dosyadan ayrılır) + kapak şablonu
            Assert.True(UserLibraryStore.HasContent(cloud));
            Assert.Equal(2, UserLibraryStore.CopyLibrary(pcB, cloud));
            Assert.Equal(0, UserLibraryStore.CopyLibrary(pcB, cloud)); // ikinci kez: var olanlara dokunmaz

            var (_, devices) = Load(cloud);
            Assert.Empty(devices.Warnings);
            Assert.NotNull(devices.Find(a.Template.Id));
            Assert.NotNull(devices.Find(b.Template.Id));
        }
        finally
        {
            Directory.Delete(pcA, true);
            Directory.Delete(pcB, true);
            Directory.Delete(cloud, true);
        }
    }

    [Fact]
    public void Editing_a_library_device_updates_project_devices_in_one_undo_step()
    {
        var catalog = BuiltInSymbolLibrary.CreateCatalog(null);
        var devices = BuiltInDeviceLibrary.Load(catalog);
        var template = devices.All.First(d => d.Manufacturer.Length > 0 && d.Description.Length == 0);
        var doc = ProjectDocument.CreateNew("Test");
        var session = new EditorSession(doc, catalog);
        var rec = template.CreateRecord("-K1", catalog.Find(template.Symbol));
        var custom = template.CreateRecord("-K2", catalog.Find(template.Symbol));
        custom.Description = "Projede değiştirilmiş";
        doc.Devices.Add(rec);
        doc.Devices.Add(custom);

        var updated = template.WithInfo(template.Info with { Manufacturer = "Yeni", OrderNumber = "X-1", Name = "Yeni ad" }, "userdev.yeni");
        Assert.Equal(2, session.ApplyDeviceTemplate(template, updated));
        Assert.Equal(("Yeni", "X-1", "userdev.yeni", "Yeni ad"), (rec.Manufacturer, rec.OrderNumber, rec.TemplateId, rec.Description));
        Assert.Equal("Projede değiştirilmiş", custom.Description);
        session.Undo();
        Assert.Equal((template.Manufacturer, template.Id, template.Name), (rec.Manufacturer, rec.TemplateId, rec.Description));
        Assert.Equal(template.Manufacturer, custom.Manufacturer);
    }

    [Fact]
    public async Task Watcher_reports_changes_made_by_another_computer()
    {
        var dir = TempDir();
        try
        {
            LibraryWatcher.Delay = TimeSpan.FromMilliseconds(200);
            using var watcher = new LibraryWatcher(dir);
            var signal = new TaskCompletionSource();
            watcher.Changed += (_, _) => signal.TrySetResult();
            var r = BuildPlc("İzlenen");
            new UserLibraryStore(dir).Save(r.Symbol, r.Template);
            var done = await Task.WhenAny(signal.Task, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
            Assert.Same(signal.Task, done);
        }
        finally
        {
            LibraryWatcher.Delay = TimeSpan.FromSeconds(1.5);
            Directory.Delete(dir, true);
        }
    }
}
