using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using MYG.Electrical.App.Localization;
using MYG.Electrical.App.Services;
using MYG.Electrical.App.ViewModels;
using MYG.Electrical.App.Views;
using MYG.Electrical.Infrastructure.Logging;
using MYG.Electrical.Infrastructure.Pdf;
using MYG.Electrical.Infrastructure.Serialization;
using MYG.Electrical.Symbols;
using Serilog;

namespace MYG.Electrical.App;

public partial class App : Application
{
    private ILogger _log = Serilog.Core.Logger.None;

    public App()
    {
        // Windows 11 Fluent koyu tema; kaynaklar (App.xaml) yüklenmeden önce ayarlanmalı.
#pragma warning disable WPF0001 // Fluent tema .NET 10'da deneysel olarak işaretli
        ThemeMode = ThemeMode.Dark;
#pragma warning restore WPF0001
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _log = LogSetup.CreateLogger();
        Log.Logger = _log;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            _log.Fatal(args.ExceptionObject as Exception, "İşlenmeyen hata");
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _log.Error(args.Exception, "Gözlemlenmeyen görev hatası");
            args.SetObserved();
        };
        _log.Information("MYG Electrical başlatıldı ({Version})", typeof(App).Assembly.GetName().Version);

        var settings = new AppSettingsService(_log);
        ApplyLanguage(settings.Settings.Language);
        // Kütüphane klasörü (ayarlardan; bulut klasörü olabilir). Erişilemiyorsa uyarıp yine de açılır.
        var libraryRoot = settings.LibraryRoot;
        _log.Information("Kütüphane klasörü: {Folder}", libraryRoot);
        if (settings.LibraryUnavailable)
        {
            _log.Warning("Kütüphane klasörüne erişilemiyor: {Folder}", libraryRoot);
            MessageBox.Show($"Kütüphane klasörüne erişilemiyor:\n{libraryRoot}\n\nBulut sürücüsü bağlı değil ya da klasör taşınmış olabilir. " +
                            "Kullanıcı sembolleri ve cihazları bu açılışta yüklenmeyecek.\nAraçlar → Kütüphane klasörü… ile değiştirebilirsiniz.",
                "MYG Electrical", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        // Yerleşik IEC kütüphanesi + kullanıcı sembolleri (<kütüphane>\Symbols\*.json)
        var catalog = BuiltInSymbolLibrary.CreateCatalog(Path.Combine(libraryRoot, "Symbols"));
        _log.Information("Sembol kütüphanesi: {Count} sembol", catalog.All.Count);
        foreach (var warning in catalog.Warnings)
        {
            _log.Warning("Sembol kütüphanesi: {Warning}", warning);
        }
        var devices = BuiltInDeviceLibrary.Create(catalog, Path.Combine(libraryRoot, "Devices"));
        _log.Information("Cihaz kütüphanesi: {Count} cihaz", devices.All.Count);
        foreach (var warning in devices.Warnings)
        {
            _log.Warning("Cihaz kütüphanesi: {Warning}", warning);
        }
        var dialogs = new DialogService(settings, _log);
        var updates = new UpdateService(_log);
        EnsureFileAssociation(updates.IsInstalled);
        var shell = new ShellService(_log, dialogs);
        var vm = new MainViewModel(dialogs, new ProjectFileService(_log), new PdfExporter(catalog, _log), _log, catalog, updates, shell, devices, settings);
        var window = new MainWindow(vm);
        MainWindow = window;
        window.Show();

        // İnternet varsa GitHub'daki son sürümü arka planda denetle ve indir
        window.ContentRendered += async (_, _) =>
        {
            await vm.OfferRecoveryAsync(); // çökme / elektrik kesintisinden kalan kaydedilmemiş çalışma
            vm.AskLibraryFolderOnFirstRun();
            _ = vm.CheckForUpdatesAsync(manual: false);
        };

        var fileArg = e.Args.FirstOrDefault(a => a.EndsWith(Core.Pages.ProjectDocument.FileExtension, StringComparison.OrdinalIgnoreCase));
        if (fileArg is not null)
        {
            _ = vm.OpenProjectAsync(fileArg);
        }
    }

    /// <summary>
    /// Kurulu sürümde .myge ilişkilendirmesini denetler: eski kurulumlarda (kanca çalışmadan önce kurulmuş) ya da
    /// kayıt bozulduysa yeniden yazar. Geliştirme derlemesinde (kurulu değil) kayda dokunmaz.
    /// </summary>
    private void EnsureFileAssociation(bool installed)
    {
        if (!installed || Environment.ProcessPath is not { } exe)
        {
            return;
        }
        try
        {
            if (FileAssociation.Register(exe))
            {
                _log.Information(".myge dosya ilişkilendirmesi kaydedildi: {Exe}", exe);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            _log.Warning(ex, ".myge dosya ilişkilendirmesi yazılamadı");
        }
    }

    /// <summary>Arayüz dilini uygular: .NET/WPF kültürü (sayı, tarih, standart iletişim kutuları) + panel menüleri.</summary>
    private void ApplyLanguage(string language)
    {
        var culture = CultureInfo.GetCultureInfo(language == "en" ? "en-US" : "tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
        if (language != "en" && !DockingLocalization.Apply(language))
        {
            _log.Warning("Panel menüleri çevrilemedi (AvalonDock iç yapısı değişmiş olabilir)");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _log.Information("MYG Electrical kapatıldı");
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _log.Error(e.Exception, "Arayüzde beklenmeyen hata");
        MessageBox.Show($"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}\n\nAyrıntılar log dosyasına yazıldı:\n{LogSetup.LogDirectory}",
            "MYG Electrical", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
