using System.Windows;
using VanguardPark.Core;

namespace VanguardPark;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, ex) =>
        {
            Log.Write($"Unexpected error: {ex.Exception}");
            MessageBox.Show($"Vanguard Park hit an unexpected error and logged it:\n\n{ex.Exception.Message}",
                "Vanguard Park", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => Log.Write($"Fatal error: {ex.ExceptionObject}");
        var args = e.Args.Select(a => a.ToLowerInvariant()).ToArray();

        // Verb mode: run one elevated action without a window and exit with its result.
        if (args.Contains("--park") || args.Contains("--unpark"))
        {
            var park = args.Contains("--park");
            try
            {
                Log.Write(park ? VanguardControl.Park() : VanguardControl.Unpark());
                Shutdown(0);
            }
            catch (Exception ex)
            {
                Log.Write($"{(park ? "Park" : "Unpark")} failed: {ex.Message}");
                Shutdown(1);
            }
            return;
        }

        var capture = Array.IndexOf(args, "--capture") is var i and >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : null;
        var window = new MainWindow(playOnOpen: args.Contains("--play-after-restart"), solid: args.Contains("--solid") || capture is not null);
        if (capture is not null) window.ContentRendered += async (_, _) =>
        {
            await Task.Delay(1200);
            CaptureWindow.Save(window, capture);
            Shutdown(0);
        };
        window.Show();
    }
}
