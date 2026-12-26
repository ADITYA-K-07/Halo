using System.Windows;
using Halo.App.Windows;
using Halo.Core.Settings;
using Halo.Windows.Interop;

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
    private ForegroundWatcher? _foreground;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _settings = new SettingsStore();
        _dot = new DotWindow(_settings);
        _dot.Show();

        // Re-assert the dot's topmost position whenever the foreground app changes
        // (H-05), so another topmost window never keeps it covered.
        _foreground = new ForegroundWatcher();
        _foreground.ForegroundChanged += OnForegroundChanged;
    }

    private void OnForegroundChanged(object? sender, IntPtr hwnd)
    {
        _dot?.ReassertTopmost();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_foreground is not null)
        {
            _foreground.ForegroundChanged -= OnForegroundChanged;
            _foreground.Dispose();
        }

        _settings?.Dispose();
        base.OnExit(e);
    }
}
