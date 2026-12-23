using System.Globalization;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Cabinet;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;
using MYG.Electrical.Drawing;

namespace MYG.Electrical.App.ViewModels;

/// <summary>Pano yerleşimi menü komutları.</summary>
public sealed partial class MainViewModel
{
    private double _panelW = 800, _panelH = 600, _panelD = 250;

    public RelayCommand AddPanelPageCommand { get; private set; } = null!;
    public RelayCommand PanelScaleCommand { get; private set; } = null!;
    public RelayCommand PanelFitCommand { get; private set; } = null!;
    public RelayCommand PanelDuctCommand { get; private set; } = null!;
    public RelayCommand PanelRailCommand { get; private set; } = null!;
    public RelayCommand PanelPlaceDevicesCommand { get; private set; } = null!;
    public RelayCommand PanelAutoPlaceCommand { get; private set; } = null!;
    public RelayCommand PanelCheckCommand { get; private set; } = null!;
    public RelayCommand PanelRefreshCommand { get; private set; } = null!;
    public RelayCommand PanelShowLinksCommand { get; private set; } = null!;
    public RelayCommand PanelClearLinksCommand { get; private set; } = null!;
    public RelayCommand AddPanelFrontPageCommand { get; private set; } = null!;
    public RelayCommand PanelClearMarksCommand { get; private set; } = null!;
    public RelayCommand ShowInPanelCommand { get; private set; } = null!;
    public RelayCommand ShowInSchematicCommand { get; private set; } = null!;

    private void InitPanelCommands()
    {
        AddPanelPageCommand = new RelayCommand(() =>
        {
            if (!_dialogs.ShowPanelPage(ref _panelW, ref _panelH, ref _panelD))
            {
                return;
            }
            var page = Session.AddPanelPage(_panelW, _panelH, _panelD);
            StatusMessage = $"Pano yerleşimi eklendi — ölçek {PanelGeometry.ScaleText(PanelGeometry.Scale(page))}, {page.Format}. Ray ve kanal çizin, sonra cihazları yerleştirin.";
        });
        AddPanelFrontPageCommand = new RelayCommand(() =>
        {
            var size = Session.FirstEnclosureSize();
            if (size is not { } s)
            {
                s = (_panelW, _panelH, _panelD);
                if (!_dialogs.ShowPanelPage(ref _panelW, ref _panelH, ref _panelD))
                {
                    return;
                }
                s = (_panelW, _panelH, _panelD);
            }
            var page = Session.AddPanelPage(s.Width, s.Height, s.Depth, front: true);
            StatusMessage = $"Kapak (ön yüz) yerleşimi eklendi — ölçek {PanelGeometry.ScaleText(PanelGeometry.Scale(page))}. Butonlar, lambalar ve HMI'yı Pano sekmesinden sürükleyin ya da 'Otomatik yerleştir' deyin.";
        });
        PanelClearMarksCommand = new RelayCommand(() => StatusMessage = $"{Session.ClearPanelMarks()} denetim işareti kaldırıldı.");
        ShowInPanelCommand = new RelayCommand(p => GoToDevice(p, toPanel: true));
        ShowInSchematicCommand = new RelayCommand(p => GoToDevice(p, toPanel: false));
        PanelScaleCommand = new RelayCommand(p =>
        {
            if (!RequirePanel() || !double.TryParse(p?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var scale))
            {
                return;
            }
            StatusMessage = Session.SetPanelScale(scale)
                ? $"Pano ölçeği {PanelGeometry.ScaleText(PanelGeometry.Scale(Session.ActivePage))} yapıldı."
                : $"Pano 1:{scale:0.#} ölçekte sayfaya sığmıyor (ya da zaten bu ölçekte).";
        });
        PanelFitCommand = new RelayCommand(_ =>
        {
            if (!RequirePanel())
            {
                return;
            }
            var page = Session.ActivePage;
            StatusMessage = Session.FitPanelToPaper()
                ? $"Kağıda sığdırıldı — {page.Format} {(page.Orientation == PageOrientation.Portrait ? "dikey" : "yatay")}, ölçek {PanelGeometry.ScaleText(PanelGeometry.Scale(page))}."
                : "Pano zaten kağıdı en iyi dolduran ölçekte.";
        });
        PanelDuctCommand = new RelayCommand(p =>
        {
            if (!RequirePanel())
            {
                return;
            }
            if (DuctSize.TryParse(p?.ToString() ?? string.Empty, out var size))
            {
                Session.PanelDuct = size;
            }
            ActiveTool = EditorTool.PanelDuct;
        });
        PanelRailCommand = new RelayCommand(p =>
        {
            if (!RequirePanel())
            {
                return;
            }
            Session.PanelRail = p?.ToString() == "15" ? RailProfile.Ts35x15 : RailProfile.Ts35x75;
            ActiveTool = EditorTool.PanelRail;
        });
        PanelPlaceDevicesCommand = new RelayCommand(() =>
        {
            if (!RequirePanel())
            {
                return;
            }
            var unplaced = Session.UnplacedPanelDevices();
            Session.PanelPlaceQueue.Clear();
            foreach (var d in unplaced)
            {
                Session.PanelPlaceQueue.Enqueue(d);
            }
            if (unplaced.Count == 0)
            {
                _dialogs.ShowInfo("Yerleştirilecek cihaz yok: şemadaki cihazların hepsi yerleşti ya da pano ölçüsü (Cihaz düzenle → Pano ölçüsü) girilmemiş.");
                return;
            }
            ActiveTool = EditorTool.PanelDevice;
            StatusMessage = $"{unplaced.Count} cihaz sırada — tıklayarak yerleştirin (ray üstünde yanyana dizilir).";
        });
        PanelAutoPlaceCommand = new RelayCommand(() =>
        {
            if (!RequirePanel())
            {
                return;
            }
            var r = Session.AutoPlacePanel();
            StatusMessage = $"{r.PlacedCount} cihaz yerleştirildi.";
            if (r.NotPlaced.Count > 0)
            {
                _dialogs.ShowText("Otomatik yerleştirme", string.Join(Environment.NewLine, r.NotPlaced));
            }
        });
        PanelCheckCommand = new RelayCommand(() =>
        {
            var issues = Session.CheckPanels();
            StatusMessage = Session.Document.PanelMarks.Count > 0 ? $"{Session.Document.PanelMarks.Count} nesne sayfada işaretlendi (Pano → Denetim işaretlerini kaldır)." : StatusMessage;
            _dialogs.ShowText("Pano denetimi", issues.Count == 0
                ? "Sorun bulunamadı."
                : string.Join(Environment.NewLine, issues.Select(i => $"[{i.Severity}] {i.Message}")));
        });
        PanelShowLinksCommand = new RelayCommand(() =>
        {
            if (RequirePanel())
            {
                var n = Session.ShowPanelLinks();
                StatusMessage = n == 0 ? "Gösterilecek bağlantı yok (bağlı cihazların ikisi de yerleştirilmiş olmalı)." : $"{n} bağlantı çizgisi çizildi (sayı = kablo adedi).";
            }
        });
        PanelClearLinksCommand = new RelayCommand(() =>
        {
            if (RequirePanel())
            {
                StatusMessage = $"{Session.ClearPanelLinks()} bağlantı çizgisi kaldırıldı.";
            }
        });
        PanelRefreshCommand = new RelayCommand(() =>
        {
            if (RequirePanel())
            {
                StatusMessage = $"{Session.RefreshPanelDevices()} cihazın ölçüsü yenilendi.";
            }
        });
    }

    private bool RequirePanel()
    {
        if (Session.IsPanelPage)
        {
            return true;
        }
        _dialogs.ShowInfo("Önce bir pano yerleşimi sayfası açın (Sayfa → Yeni pano yerleşimi).");
        return false;
    }
}
