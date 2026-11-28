using MYG.Electrical.App.Services;
using Velopack;

namespace MYG.Electrical.App;

/// <summary>
/// Giriş noktası. Velopack kurulum, kaldırma ve güncelleme sonrası kancalarını WPF başlamadan çalıştırır
/// (bu durumlarda uygulama hiç açılmadan çıkar).
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Kurulum / güncelleme / kaldırma kancaları hızlı ve arayüzsüz çalışmalı; hata kurulumu durdurmamalı
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => Safe(() => FileAssociation.Register(Environment.ProcessPath!)))
            .OnAfterUpdateFastCallback(_ => Safe(() => FileAssociation.Register(Environment.ProcessPath!)))
            .OnBeforeUninstallFastCallback(_ => Safe(() => FileAssociation.Unregister(Environment.ProcessPath!)))
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }

    private static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            // Dosya ilişkilendirmesi olmadan da program çalışır; açılışta yeniden denenir
        }
    }
}
