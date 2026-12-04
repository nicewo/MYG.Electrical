using System.Runtime.ExceptionServices;

namespace MYG.Electrical.Drawing.Tests;

/// <summary>WPF nesneleri STA iş parçacığı gerektirir; test gövdesini STA'da çalıştırır.</summary>
internal static class Sta
{
    public static void Run(Action action, [System.Runtime.CompilerServices.CallerMemberName] string test = "")
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ExceptionDispatchInfo.Capture(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        // Takılan WPF testi CI'ı 30 dk kilitlemesin: hangi test olduğu yazılarak başarısız olsun
        if (!thread.Join(TimeSpan.FromSeconds(60)))
        {
            throw new TimeoutException($"STA testi 60 sn içinde bitmedi: {test}");
        }
        error?.Throw();
    }
}
