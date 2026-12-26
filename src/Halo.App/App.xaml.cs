using System.Windows;

namespace Halo.App;

/// <summary>
/// Application entry point. For now it starts with no window and exits cleanly;
/// the floating dot (H-03) and tray icon (H-06) replace the immediate shutdown
/// in later issues.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Scaffold placeholder: there is no UI yet, so exit cleanly instead of
        // running an empty message loop. Later issues keep the app alive.
        Shutdown();
    }
}
