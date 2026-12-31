namespace MYG.Electrical.App.Services;

public interface IDialogService
{
    string? OpenProjectFile();
    string? SaveProjectFile(string suggestedName);
    string? SavePdfFile(string suggestedName);
    string? OpenImageFile();

    /// <summary>Genel kaydetme diyaloğu (raporlar).</summary>
    string? SaveFile(string suggestedName, string filter, string title);

    /// <summary>Pin aracında bağlantı adı penceresi. Ekle → true.</summary>
    bool ShowPinName(ViewModels.PinNameViewModel vm);

    /// <summary>Seçimden cihaz oluştur penceresi. Oluştur → true.</summary>
    bool ShowCreateDevice(ViewModels.CreateDeviceViewModel vm);

    /// <summary>Kütüphane cihazını düzenle penceresi. Kaydet → true.</summary>
    bool ShowEditDevice(ViewModels.EditDeviceViewModel vm);

    /// <summary>Yapay zekâ ile proje penceresi. Projeyi oluştur → true (tarif okunmuştur).</summary>
    bool ShowAiProject(ViewModels.AiProjectViewModel vm);

    /// <summary>Kanal tablosu (PLC / modül / sürücü kanal işlevleri). Uygula → true.</summary>
    bool ShowChannelTable(ViewModels.ChannelTableViewModel vm);

    /// <summary>Revizyon yayınlama penceresi. Yayınla → true.</summary>
    bool ShowRevision(ViewModels.RevisionViewModel vm);

    /// <summary>Klasör seç (kütüphane klasörü). İptal → null.</summary>
    string? PickFolder(string title, string? initialFolder);

    /// <summary>Renk ayarları penceresi. Kaydet → true.</summary>
    bool ShowColorSettings(ViewModels.ColorSettingsViewModel vm);

    /// <summary>Kablo etiketi tasarımı (Tamam → true).</summary>
    bool ShowWireLabelDesigner(ViewModels.WireLabelDesignerViewModel vm);

    /// <summary>Resim ekle/ayarla penceresi. Tamam → true.</summary>
    bool ShowImageDialog(ViewModels.ImageDialogViewModel vm);

    void ShowAbout(ViewModels.AboutViewModel vm);

    /// <summary>Kapak şablonları penceresi.</summary>
    void ShowCoverTemplates(ViewModels.CoverTemplatesViewModel vm);

    /// <summary>Cihaz özellikleri penceresi. Tamam → true (değişiklikler uygulanmıştır).</summary>
    bool ShowDeviceProperties(ViewModels.DevicePropertiesViewModel vm, Core.Symbols.ISymbolCatalog catalog, Action<string> open);
    void ShowShortcuts();

    /// <summary>Kullanım kılavuzu (modsuz; açıksa öne gelir). topic: "05-cizim" veya "05-cizim#başlık".</summary>
    void ShowGuide(string? topic);

    /// <summary>Kaydedilmemiş değişiklikler için Evet/Hayır/İptal. İptal → null.</summary>
    bool? ConfirmSaveChanges(string projectName);

    /// <summary>Evet/Hayır/İptal sorusu. İptal → null.</summary>
    bool? AskYesNoCancel(string message, string title);

    /// <summary>Evet/Hayır onayı (ör. dolu sayfayı silme).</summary>
    bool Confirm(string message);

    /// <summary>Yeni pano yerleşimi: pano ölçüleri (mm). Tamam → true.</summary>
    bool ShowPanelPage(ref double width, ref double height, ref double depth);

    /// <summary>Metin sonucu gösteren bilgi penceresi (pano denetimi gibi uzun listeler).</summary>
    void ShowText(string title, string text);

    void ShowError(string message);
    void ShowInfo(string message);
}

/// <summary>Çizim alanına görünüm komutlarını iletmek için (View tarafından sağlanır).</summary>
public interface ICanvasController
{
    void ZoomIn();
    void ZoomOut();
    void ZoomToFit();
    void RefreshAll();

    /// <summary>Dünya noktasını görünümün ortasına getirir.</summary>
    void CenterOn(MYG.Electrical.Core.Geometry.Point2D world);

    /// <summary>Yerleştirme önizlemesini 90° döndürür.</summary>
    void RotatePlacement();

    /// <summary>Logo gibi dosyadan okunan resimler değişince önbelleği yeniler.</summary>
    void InvalidateFileImages();
}

/// <summary>Bağlantıları ve klasörleri işletim sisteminin varsayılan uygulamasıyla açar.</summary>
public interface IShellService
{
    void OpenUrl(string url);
}
