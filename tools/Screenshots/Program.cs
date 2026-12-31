using System.IO;
using System.Reflection;
using System.Windows;
using Serilog;
using MYG.Electrical.App;
using MYG.Electrical.App.Localization;
using MYG.Electrical.App.Services;
using MYG.Electrical.App.ViewModels;
using MYG.Electrical.App.Views;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;

namespace MYG.Screenshots;

/// <summary>
/// MYG Electrical ekran görüntüleri. Kullanım: MYG.Electrical.Screenshots.exe &lt;çıktı klasörü&gt; [list]
/// Gerçek ayar, kütüphane klasörü, log ve son açılanlar kullanılmaz; her şey %TEMP%/myg-screenshots altında kurulur.
/// Demo veri: samples/*.myge örnek projeleri (salt okunur açılır, kaydedilmez).
/// </summary>
internal static class Program
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [STAThread]
    private static int Main(string[] args)
    {
        var outDir = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine("docs", "screenshots"));
        var listOnly = args.Contains("list");
        var work = Path.Combine(Path.GetTempPath(), "myg-screenshots", "Electrical-demo-veri");
        try
        {
            var guide = args.Contains("kilavuz");
            Shot.Watchdog(guide ? 180 : 90);
            Shot.UseResourcesOf(typeof(App).Assembly);
            var app = new App();
            app.InitializeComponent();
            Shot.SkipAppStartup();

            // Boş kütüphane klasörü + geçici ayar dosyası: gerçek kullanıcı verisine dokunulmaz
            if (Directory.Exists(work))
            {
                Directory.Delete(work, true);
            }
            Directory.CreateDirectory(work);
            var libraryRoot = Path.Combine(work, "Kutuphane");
            Directory.CreateDirectory(libraryRoot);
            var log = Serilog.Core.Logger.None;
            var settings = new AppSettingsService(log, Path.Combine(work, "settings.json"));
            settings.Settings.LibraryFolder = libraryRoot;
            settings.Settings.Language = "tr";

            var catalog = BuiltInSymbolLibrary.CreateCatalog(Path.Combine(libraryRoot, "Symbols"));
            var devices = BuiltInDeviceLibrary.Create(catalog, Path.Combine(libraryRoot, "Devices"));
            var dialogs = new DialogService(settings, log);
            var vm = new MainViewModel(dialogs, new ProjectFileService(log), new PdfExporter(catalog, log), log, catalog,
                MakeUpdateService(log), new ShellService(log, dialogs), devices, settings);
            var window = new MainWindow(vm);
            var host = Shot.Adopt(window, guide ? 1400 : 1600, guide ? 900 : 1000);
            // Gerçek pencerenin Loaded kodu çalışmadığı için panel/araç çubuğu kurulumu elle yapılır;
            // kullanıcının kayıtlı panel düzeni (layout.xml) yerine varsayılan düzen kullanılır
            Call(window, "InitializeDocking");
            Call(window, "InitializeToolbars");
            Call(window, "OnResetLayout", window, new RoutedEventArgs());
            Shot.Pump(600);

            var samples = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "samples");
            if (!Directory.Exists(samples))
            {
                samples = FindSamples();
            }

            if (listOnly)
            {
                foreach (var name in new[] { "KamaraFirin", "PompaIstasyonu", "DuzHatSirlama", "Demo" })
                {
                    Open(vm, Path.Combine(samples, name + ".myge"), work);
                    Console.WriteLine($"== {name}");
                    foreach (var p in vm.Pages)
                    {
                        Console.WriteLine($"  sayfa: {p.Display} [{p.Page.Type}] nesne={p.Page.Objects.Count}");
                        foreach (var d in p.Page.Objects.OfType<DeviceObject>().Take(12))
                        {
                            Console.WriteLine($"     {d.Reference} {d.Description}");
                        }
                    }
                }
                Environment.Exit(0);
            }

            if (guide)
            {
                var code = Guide.Run(vm, host, samples, work, outDir) == 0 ? 0 : 1;
                Environment.Exit(code);
                return code;
            }

            // 1) Şema editörü
            Open(vm, Path.Combine(samples, "KamaraFirin.myge"), work);
            SelectPage(vm, host, p => p.Display.Contains("Motor Sürücüler"));
            Save(host, Path.Combine(outDir, "01-sema-editoru.png"));

            // 2) Cihaz seçili: özellikler paneli dolu
            var page = vm.SelectedPage!.Page;
            var device = page.Objects.OfType<DeviceObject>().FirstOrDefault(d => d.Reference.StartsWith("-S", StringComparison.Ordinal))
                ?? page.Objects.OfType<DeviceObject>().First();
            vm.Session.Select(device);
            Save(host, Path.Combine(outDir, "02-cihaz-ozellikleri.png"));

            // 3) Pompa istasyonu
            Open(vm, Path.Combine(samples, "PompaIstasyonu.myge"), work);
            SelectPage(vm, host, p => p.Display.Contains("PLC girişleri"));
            Save(host, Path.Combine(outDir, "03-pompa-istasyonu.png"));

            Environment.Exit(0);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            Environment.Exit(1);
            return 1;
        }
    }

    /// <summary>Velopack kurulu değilken UpdateService kurucusu patlar; sahte (test) locator ile kurulur, ağ çağrısı yapılmaz.</summary>
    private static UpdateService MakeUpdateService(Serilog.ILogger log)
    {
        var svc = (UpdateService)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(UpdateService));
        var locator = new Velopack.Locators.TestVelopackLocator("MYGElectrical", "1.0.0", Path.Combine(Path.GetTempPath(), "myg-screenshots", "velopack"));
        var manager = new Velopack.UpdateManager(new Velopack.Sources.GithubSource(UpdateService.RepositoryUrl, null, false), null, locator);
        typeof(UpdateService).GetField("_manager", Private)!.SetValue(svc, manager);
        return svc;
    }

    private static string FindSamples()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "samples");
            if (File.Exists(Path.Combine(candidate, "KamaraFirin.myge")))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        // %TEMP% altına çıkış: depo kökünden çalıştırma
        return Path.GetFullPath("samples");
    }

    /// <summary>Örnek projeyi %TEMP% kopyasından açar (özgün dosyaya dokunulmaz).</summary>
    internal static void Open(MainViewModel vm, string source, string work)
    {
        var copy = Path.Combine(work, Path.GetFileName(source));
        File.Copy(source, copy, true);
        var task = vm.OpenProjectAsync(copy);
        while (!task.IsCompleted)
        {
            Shot.Pump(50); // await sonrası devam arayüz iş parçacığında; bloklamadan bekle
        }
        task.GetAwaiter().GetResult();
        // Örnek dosyadaki gerçek olabilecek kişi/müşteri adları görüntüye girmesin (yalnız bellekteki kopya değişir)
        var info = vm.Session.Document.Project;
        info.PreparedBy = "Demo Kullanıcı";
        if (!string.IsNullOrEmpty(info.Customer))
        {
            info.Customer = "Örnek Müşteri A.Ş.";
        }
        if (!string.IsNullOrEmpty(info.Company) && info.Company != "MYG TECH")
        {
            info.Company = "Örnek Otomasyon Ltd.";
        }
        info.MachineName = info.MachineName.Replace("Tübitak", "", StringComparison.OrdinalIgnoreCase).Trim();
        if (!string.IsNullOrEmpty(info.ProjectManager))
        {
            info.ProjectManager = "Demo Kullanıcı";
        }
        Shot.Pump(300);
    }

    internal static void SelectPage(MainViewModel vm, Window host, Func<PageItemViewModel, bool> pick)
    {
        var item = vm.Pages.First(pick);
        vm.SelectedPage = item;
        Shot.Pump(500);
        vm.ZoomFitCommand.Execute(null);
        Shot.Pump(500);
    }

    private static void Save(Window host, string path)
    {
        Shot.Save(host, path);
    }

    private static void Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Private)!.Invoke(target, args.Length == 0 ? null : args);
}
