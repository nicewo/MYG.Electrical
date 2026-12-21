using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Devices;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Editing;

/// <summary>Pano yerleşimi işlemleri (sayfa, ray, kanal, ölçü, cihaz yerleştirme, ölçek, denetim).</summary>
public sealed partial class EditorSession
{
    /// <summary>
    /// Yakalama aralığı (kağıt mm). Pano yerleşim sayfasında gerçek 5 mm'nin kağıttaki karşılığıdır, diğer sayfalarda
    /// editör ayarındaki ızgara.
    /// </summary>
    public double GridSpacing => PanelGeometry.IsPanelPage(_activePage) && _activePage.PanelScale > 0
        ? PanelGeometry.GridPaper(_activePage)
        : Settings.GridSpacing;

    /// <summary>Etkin sayfa pano yerleşim sayfası mı.</summary>
    public bool IsPanelPage => PanelGeometry.IsPanelPage(_activePage);

    /// <summary>Kablo kanalı aracının ölçüsü ve ray aracının profili (araçlarla çizilen yeni nesneler için).</summary>
    public DuctSize PanelDuct { get; set; } = PanelGeometry.DefaultDuct;
    public RailProfile PanelRail { get; set; } = RailProfile.Ts35x75;

    /// <summary>Yeni pano yerleşim sayfası ekler (pano ölçüleri mm); ölçek ve kağıt boyu panoya göre seçilir.</summary>
    public Page AddPanelPage(double widthMm, double heightMm, double depthMm, string? name = null)
    {
        var n = Document.Pages.Count(PanelGeometry.IsPanelPage) + 1;
        var page = PanelGeometry.CreatePage(name ?? (n == 1 ? "Pano yerleşimi" : $"Pano yerleşimi {n}"), widthMm, heightMm, depthMm, Document.Settings.Frame);
        var index = Document.Pages.IndexOf(_activePage) + 1;
        ExecutePageCommand(new AddPageCommand(Document, page, index));
        ActivePage = page;
        return page;
    }

    /// <summary>Etkin pano sayfasının ölçeğini değiştirir. Pano seçilen ölçekte sayfaya sığmıyorsa false.</summary>
    public bool SetPanelScale(double scale)
    {
        if (!IsPanelPage || !PanelGeometry.Scales.Contains(scale) || scale == _activePage.PanelScale)
        {
            return false;
        }
        if (!PanelGeometry.Fits(_activePage, scale, Document.Settings.Frame))
        {
            return false;
        }
        Execute(new PanelRescaleCommand(_activePage, PanelGeometry.Scale(_activePage), scale));
        return true;
    }

    public PanelRailObject? AddPanelRail(Point2D a, Point2D b)
    {
        if (!IsPanelPage || PanelGeometry.CreateRail(_activePage, a, b, PanelRail) is not { } rail)
        {
            return null;
        }
        AddObject(rail);
        return rail;
    }

    public PanelDuctObject? AddPanelDuct(Point2D a, Point2D b)
    {
        if (!IsPanelPage || PanelGeometry.CreateDuct(_activePage, a, b, PanelDuct) is not { } duct)
        {
            return null;
        }
        AddObject(duct);
        return duct;
    }

    public PanelDimensionObject? AddPanelDimension(Point2D a, Point2D b)
    {
        if (!IsPanelPage || PanelGeometry.CreateDimension(_activePage, a, b) is not { } dim)
        {
            return null;
        }
        AddObject(dim);
        return dim;
    }

    /// <summary>Cihazı hedef noktaya yerleştirir (raya oturur ya da serbest). Cihaz ölçüsü yoksa null.</summary>
    public PanelDeviceObject? PlacePanelDevice(DeviceRecord record, Point2D target)
    {
        if (!IsPanelPage || PanelPlacement.CreateDevice(_activePage, Document, record) is not { } device)
        {
            return null;
        }
        PanelPlacement.PlaceNear(_activePage, device, target);
        AddObject(device);
        return device;
    }

    /// <summary>"Cihaz yerleştir" aracının sırası: tıklamayla sırayla yerleştirilecek cihazlar.</summary>
    public Queue<DeviceRecord> PanelPlaceQueue { get; } = new();

    /// <summary>Sıradaki cihazın hayalet çizimi (araç imlecinde): ray/plaka yakalaması uygulanmış, sayfaya eklenmemiş.</summary>
    public PanelDeviceObject? PanelDeviceGhost(Point2D target)
    {
        if (!IsPanelPage || !PanelPlaceQueue.TryPeek(out var record) || PanelPlacement.CreateDevice(_activePage, Document, record) is not { } device)
        {
            return null;
        }
        PanelPlacement.PlaceNear(_activePage, device, target);
        return device;
    }

    /// <summary>Sıradaki cihazı yerleştirir ve sıradan çıkarır. Ölçüsüz cihaz atlanır. Sırada cihaz kalmadıysa false.</summary>
    public bool PlaceNextPanelDevice(Point2D target)
    {
        while (PanelPlaceQueue.TryDequeue(out var record))
        {
            if (PlacePanelDevice(record, target) is not null)
            {
                break;
            }
        }
        return PanelPlaceQueue.Count > 0;
    }

    /// <summary>Yerleştirilmemiş cihazları otomatik yerleştirir (tek geri alma adımı).</summary>
    public AutoPlaceResult AutoPlacePanel()
    {
        if (!IsPanelPage)
        {
            return new AutoPlaceResult([], 0, []);
        }
        var result = PanelPlacement.AutoPlace(_activePage, Document);
        if (result.Objects.Count > 0)
        {
            Execute(new AddObjectsCommand(_activePage, result.Objects), result.Objects.Select(o => o.Id).ToList());
        }
        return result;
    }

    /// <summary>Etkin sayfadaki cihaz ölçülerini ve açıklamalarını cihaz kayıtlarından yeniler (tek adım). Değişen cihaz sayısı.</summary>
    public int RefreshPanelDevices()
    {
        if (!IsPanelPage)
        {
            return 0;
        }
        var count = 0;
        using (BeginBatch("Pano cihaz ölçülerini yenile"))
        {
            foreach (var device in _activePage.Objects.OfType<PanelDeviceObject>().ToList())
            {
                if (DeviceRegistry.Find(Document, device.Reference) is not { } record || PanelPlacement.CreateDevice(_activePage, Document, record) is not { } fresh)
                {
                    continue;
                }
                fresh.Face(device.Turned);
                var changed = Math.Abs(fresh.Width - device.Width) > 1e-6 || Math.Abs(fresh.Height - device.Height) > 1e-6
                    || fresh.Caption != device.Caption || fresh.DepthMm != device.DepthMm;
                if (!changed)
                {
                    continue;
                }
                var (oldW, oldH, oldC, oldD) = (device.Width, device.Height, device.Caption, device.DepthMm);
                Execute(new PageCompositeCommand("Pano cihazı yenile", _activePage,
                [
                    new SetPropertyCommand<double>("Genişlik", v => device.Width = v, oldW, fresh.Width, device, _activePage),
                    new SetPropertyCommand<double>("Yükseklik", v => device.Height = v, oldH, fresh.Height, device, _activePage),
                    new SetPropertyCommand<string>("Başlık", v => device.Caption = v, oldC, fresh.Caption, device, _activePage),
                    new SetPropertyCommand<double>("Derinlik", v => device.DepthMm = v, oldD, fresh.DepthMm, device, _activePage),
                ]), [device.Id]);
                count++;
            }
        }
        return count;
    }

    /// <summary>Pano denetimi (bütün pano sayfaları) + kanal doluluğu uyarıları.</summary>
    public IReadOnlyList<PanelIssue> CheckPanels()
    {
        var issues = PanelChecks.Run(Document).ToList();
        foreach (var f in PanelWiring.Estimate(Document, Network).Fill.Where(f => f.Ratio > PanelWiring.MaxFill))
        {
            issues.Add(new PanelIssue(f.Ratio > 1 ? PanelIssueSeverity.Error : PanelIssueSeverity.Warning,
                $"{f.Duct.SizeText} kanal tahminen %{Math.Round(f.Ratio * 100)} dolu ({f.Wires} kablo); en çok %{PanelWiring.MaxFill * 100:0} önerilir.", f.Page.Name, f.Duct.Id));
        }
        return issues;
    }

    /// <summary>
    /// Şemadaki bağlantıları etkin pano sayfasında cihazlar arası çizgi olarak gösterir (önceki bağlantı çizgileri
    /// yenilenir). Üretilen çizgi sayısını döndürür.
    /// </summary>
    public int ShowPanelLinks()
    {
        if (!IsPanelPage)
        {
            return 0;
        }
        var fresh = PanelWiring.BuildLinks(Document, Network, _activePage).Cast<DrawingObject>().ToList();
        return ReplacePanelLinks(fresh, "Pano bağlantılarını göster");
    }

    /// <summary>Etkin pano sayfasındaki bağlantı çizgilerini siler.</summary>
    public int ClearPanelLinks() => IsPanelPage ? ReplacePanelLinks([], "Pano bağlantılarını temizle") : 0;

    private int ReplacePanelLinks(IReadOnlyList<DrawingObject> fresh, string description)
    {
        var old = _activePage.Objects.OfType<PanelLinkObject>().Cast<DrawingObject>().ToList();
        var commands = new List<IEditCommand>();
        if (old.Count > 0)
        {
            commands.Add(new RemoveObjectsCommand(_activePage, old));
        }
        if (fresh.Count > 0)
        {
            commands.Add(new AddObjectsCommand(_activePage, fresh));
        }
        if (commands.Count > 0)
        {
            Execute(new PageCompositeCommand(description, _activePage, commands), fresh.Select(o => o.Id).ToList());
        }
        return fresh.Count;
    }

    /// <summary>Şemadan yerleştirilmemiş, ölçüsü olan cihazlar.</summary>
    public IReadOnlyList<DeviceRecord> UnplacedPanelDevices() => PanelPlacement.Unplaced(Document);
}
