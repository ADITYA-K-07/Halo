using System.Windows;
using Halo.App.Windows;
using Halo.Core.Settings;

namespace Halo.App;

/// <summary>
/// Application entry point. Loads settings and shows the floating dot (H-03).
/// There is no tray icon or Quit yet (H-06), so the app runs until its process
/// is ended.
/// </summary>
public partial class App : Application
{
    private SettingsStore? _settings;
    private DotWindow? _dot;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _settings = new SettingsStore();
        _dot = new DotWindow(_settings.Current);
        _dot.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _settings?.Dispose();
        base.OnExit(e);
    }
}
