using System.IO;
using MYG.Electrical.App.Mvvm;
using MYG.Electrical.Core.Generation;

namespace MYG.Electrical.App.ViewModels;

/// <summary>
/// "Yapay zekâ ile proje" penceresi: 1) hazır komutu kopyala, herhangi bir yapay zekâya yapıştır, makineyi tarif et;
/// 2) verdiği JSON'u buraya yapıştır (veya dosyadan aç) → proje oluşur. Yapıştırılan metin pencere kapanınca kalır.
/// </summary>
public sealed class AiProjectViewModel : ObservableObject
{
    private string _json = string.Empty;
    private string _error = string.Empty;

    public string Prompt => MachineSpecPrompt.Text;

    public string Json
    {
        get => _json;
        set
        {
            if (SetField(ref _json, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        set => SetField(ref _error, value);
    }

    /// <summary>Okunan tarif (Oluştur'a basılınca dolar).</summary>
    public MachineSpec? Spec { get; private set; }

    public void LoadExample() => Json = MachineSpecPrompt.ExampleJson;

    public void LoadFile(string path)
    {
        try
        {
            Json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = $"Dosya okunamadı: {ex.Message}";
        }
    }

    /// <summary>JSON'u okur; hata varsa <see cref="Error"/> dolar ve false.</summary>
    public bool TryRead()
    {
        if (string.IsNullOrWhiteSpace(Json))
        {
            Error = "Önce yapay zekânın verdiği JSON'u yapıştırın.";
            return false;
        }
        Spec = MachineSpec.Parse(Json, out var error);
        Error = error ?? string.Empty;
        return Spec is not null;
    }
}
