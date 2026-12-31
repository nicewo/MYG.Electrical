using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using AvalonDock;
using AvalonDock.Layout;
using MYG.Electrical.App.ViewModels;
using MYG.Electrical.App.Views;
using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;
using MYG.Electrical.Core.Pages;

namespace MYG.Screenshots;

/// <summary>Kullanım kılavuzu resimleri (docs/images/kilavuz). Panolar yalnız bellekte kurulur; samples değişmez.</summary>
internal static class Guide
{
    public static int Run(MainViewModel vm, Window host, string samples, string work, string outDir)
    {
        var docking = FindDocking((DependencyObject)host.Content)
            ?? throw new InvalidOperationException("DockingManager bulunamadı");
        var failed = 0;

        void Shoot(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"ATLANDI {name}: {ex.Message}");
            }
        }

        string Out(string name) => Path.Combine(outDir, name + ".png");

        // Panel / çizim alanı tek başına
        void Crop(string contentId, string name)
        {
            var item = docking.Layout.Descendents().OfType<LayoutContent>().First(c => c.ContentId == contentId);
            item.IsSelected = true;
            item.IsActive = true;
            Shot.Pump(600);
            Shot.SaveElement(host, (FrameworkElement)item.Content, Out(name));
        }

        void Load(string sample)
        {
            Program.Open(vm, Path.Combine(samples, sample + ".myge"), work);
            vm.Session.Select(null);
        }

        void Page(Func<PageItemViewModel, bool> pick)
        {
            Program.SelectPage(vm, host, pick);
            vm.Session.Select(null);
            Shot.Pump(200);
        }

        void Fit()
        {
            vm.Session.Select(null);
            Shot.Pump(500);
            vm.ZoomFitCommand.Execute(null);
            Shot.Pump(500);
        }

        bool HasDevices(PageItemViewModel p) => p.Page.Objects.OfType<DeviceObject>().Count() >= 4;

        // Önce yalnız okunan örnek: KamaraFirin bellekte değişir, sonrasında proje açmak "kaydet?" sorar ve araç takılır
        Load("PompaIstasyonu");
        Shoot("06-sayfa-baglantisi", () =>
        {
            Page(p => p.Page.Objects.OfType<PageLinkObject>().Any());
            vm.Session.Select(vm.SelectedPage!.Page.Objects.OfType<PageLinkObject>().First());
            Crop("canvas", "06-sayfa-baglantisi");
        });
        Shoot("08-plc-sayfasi", () =>
        {
            Page(p => p.Display.Contains("PLC girişleri"));
            Crop("canvas", "08-plc-sayfasi");
        });

        Load("KamaraFirin");
        Shoot("01-ekran-duzeni", () =>
        {
            Page(p => p.Display.Contains("Motor Sürücüler"));
            Shot.SaveElement(host, (FrameworkElement)host.Content, Out("01-ekran-duzeni"));
        });
        Shoot("02-kagit-turu", () =>
        {
            Page(HasDevices);
            Crop("properties", "02-kagit-turu");
        });
        Shoot("05-hizala-secim", () =>
        {
            Page(HasDevices);
            vm.Session.SelectMany(vm.SelectedPage!.Page.Objects.OfType<DeviceObject>().Take(4));
            Crop("canvas", "05-hizala-secim");
        });
        Shoot("06-kablo-ozellikleri", () =>
        {
            // Örneklerde kablo tanımı yok: en çok teli kesen yatay konuma bellekte bir kablo çizilir
            Page(p => p.Display.Contains("Motor Sürücüler"));
            if (!vm.Session.Network.Wires.TryGetValue(vm.SelectedPage!.Page, out var wires))
            {
                throw new InvalidOperationException("sayfada tel yok");
            }
            var best = Enumerable.Range(6, 50)
                .Select(i => new CableObject { X1 = 20, Y1 = i * 5 + 1, X2 = 140, Y2 = i * 5 + 1 })
                .MaxBy(c => Math.Min(5, CableCores.Crossed(c, wires).Count))!;
            var cable = vm.Session.AddCable(new Point2D(best.X1, best.Y1), new Point2D(best.X2, best.Y2))!;
            vm.Session.Select(cable);
            Crop("properties", "06-kablo-ozellikleri");
        });
        Shoot("07-kutuphane", () =>
        {
            Page(HasDevices);
            vm.IsTabDevices = true;
            Crop("library", "07-kutuphane");
            vm.IsTabSymbols = true;
        });
        Shoot("12-drc", () =>
        {
            vm.RunDrcCommand.Execute(null);
            Crop("drc", "12-drc");
        });
        Shoot("09-kablo-etiketi", () =>
            SaveDialog(new WireLabelDesignerWindow(new WireLabelDesignerViewModel(vm.Session.Document, vm.Session.Network)), Out("09-kablo-etiketi")));
        Shoot("13-revizyon", () =>
        {
            var doc = vm.Session.Document;
            var details = doc.Pages.Take(3).Select((p, i) => $"Değişti: {i + 1}. {p.Name}").ToList();
            var revision = new RevisionViewModel("B", false, $"{details.Count} sayfa değişti", details, "Demo Kullanıcı",
                DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
            SaveDialog(new RevisionWindow(revision), Out("13-revizyon"));
        });
        Shoot("03-kapak", () =>
        {
            if (vm.Pages.All(p => p.Page.Type != PageType.Cover))
            {
                vm.AddCoverPageCommand.Execute(null);
                Shot.Pump(400);
            }
            Page(p => p.Page.Type == PageType.Cover);
            Crop("canvas", "03-kapak");
        });
        Shoot("11-pano-yerlesimi", () =>
        {
            var page = vm.Session.AddPanelPage(800, 1000, 300);
            Shot.Pump(300);
            BuildPlate(vm, page);
            Fit();
            Crop("canvas", "11-pano-yerlesimi");
        });
        Shoot("11-kapak-yerlesimi", () =>
        {
            vm.Session.AddPanelPage(800, 1000, 300, front: true);
            Shot.Pump(300);
            var result = vm.Session.AutoPlacePanel();
            if (result.PlacedCount == 0)
            {
                throw new InvalidOperationException("kapağa yerleşecek cihaz yok");
            }
            Fit();
            Crop("canvas", "11-kapak-yerlesimi");
        });

        return failed;
    }

    /// <summary>Plakaya yan ve yatay kanallar, sıra aralarına ray koyar ve cihazları otomatik yerleştirir.</summary>
    private static void BuildPlate(MainViewModel vm, Page page)
    {
        const int rows = 4;
        var plate = PanelGeometry.Enclosure(page)!.PlateBounds;
        var face = PanelGeometry.ToPaper(page, 40);
        var left = plate.X + face / 2;
        var right = plate.X + plate.Width - face / 2;
        var top = plate.Y + face / 2;
        var bottom = plate.Y + plate.Height - face / 2;
        var step = (bottom - top) / rows;

        vm.Session.AddPanelDuct(new Point2D(left, plate.Y), new Point2D(left, plate.Y + plate.Height));
        vm.Session.AddPanelDuct(new Point2D(right, plate.Y), new Point2D(right, plate.Y + plate.Height));
        for (var i = 0; i <= rows; i++)
        {
            var y = top + i * step;
            vm.Session.AddPanelDuct(new Point2D(left + face / 2, y), new Point2D(right - face / 2, y));
            if (i < rows)
            {
                vm.Session.AddPanelRail(new Point2D(left + face, y + step / 2), new Point2D(right - face, y + step / 2));
            }
        }
        if (vm.Session.AutoPlacePanel().PlacedCount == 0)
        {
            throw new InvalidOperationException("panoya yerleşecek cihaz yok");
        }
    }

    private static void SaveDialog(Window window, string path)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -32000;
        window.Top = -32000;
        window.ShowInTaskbar = false;
        window.ShowActivated = false;
        window.Show();
        Shot.SaveElement(window, (FrameworkElement)VisualTreeHelper.GetChild(window, 0), path);
        window.Close();
    }

    private static DockingManager? FindDocking(DependencyObject root)
    {
        if (root is DockingManager manager)
        {
            return manager;
        }
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (FindDocking(child) is { } found)
            {
                return found;
            }
        }
        return null;
    }
}
