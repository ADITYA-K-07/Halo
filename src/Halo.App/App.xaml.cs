using System.Windows;
using Halo.App.Tray;
using Halo.App.Windows;
using Halo.Core.Settings;
using Halo.Windows.Interop;

namespace Halo.App;

/// <summary>
/// Application entry point. Enforces a single instance, loads settings, shows the
/// floating dot, keeps it topmost, and owns the tray icon. The app only exits via
/// the tray's Quit, so hiding or closing the dot never ends it
/// (ShutdownMode = OnExplicitShutdown).
/// </summary>
public partial class App : Application
{
    private const string InstanceName = "Halo.SingleInstance.v1";

    private SingleInstance? _single;
    private SettingsStore? _settings;
    private DotWindow? _dot;
    private ForegroundWatcher? _foreground;
    private HaloTrayIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Debug: --gallery shows the theme gallery (every token, font, icon and
        // control style) and nothing else. Closing it exits the app.
        if (e.Args.Any(a => string.Equals(a, "--gallery", StringComparison.OrdinalIgnoreCase)))
        {
            // Diagnostic: list the font families WPF resolves from the embedded
            // resources, so a wrong family name (which falls back silently) is
            // caught. Expect "Cormorant Garamond" and "Manrope".
            foreach (var fam in System.Windows.Media.Fonts.GetFontFamilies(
                         new Uri("pack://application:,,,/"), "./Assets/Fonts/"))
            {
                Console.WriteLine($"[font] {fam.Source}");
            }

            var gallery = new GalleryWindow();
            gallery.Closed += (_, _) => Shutdown();
            gallery.Show();
            return;
        }

        _single = new SingleInstance(InstanceName);
        if (!_single.IsFirstInstance)
        {
            // Another Halo is already running: ask it to show its dot, then exit.
            _single.SignalFirstInstance();
            Shutdown();
            return;
        }

        _single.ShowRequested += OnShowRequestedFromOtherInstance;
        _single.StartListening();

        _settings = new SettingsStore();

        _dot = new DotWindow(_settings);
        _dot.Show();

        // Keep the dot topmost whenever the foreground app changes (H-05).
        _foreground = new ForegroundWatcher();
        _foreground.ForegroundChanged += OnForegroundChanged;

        _tray = new HaloTrayIcon();
        _tray.ShowHideRequested += ToggleDot;
        _tray.QuitRequested += QuitApp;
        _tray.SetDotVisible(true);
    }

    private void OnShowRequestedFromOtherInstance()
    {
        Dispatcher.BeginInvoke(ShowDot);
    }

    private void OnForegroundChanged(object? sender, IntPtr hwnd)
    {
        _dot?.ReassertTopmost();
    }

    private void ToggleDot()
    {
        if (_dot is null)
        {
            return;
        }

        if (_dot.IsVisible)
        {
            _dot.Hide();
            _tray?.SetDotVisible(false);
        }
        else
        {
            ShowDot();
        }
    }

    private void ShowDot()
    {
        if (_dot is null)
        {
            return;
        }

        _dot.Show();
        _dot.ReassertTopmost();
        _tray?.SetDotVisible(true);
    }

    private void QuitApp()
    {
        _settings?.Save();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();

        if (_foreground is not null)
        {
            _foreground.ForegroundChanged -= OnForegroundChanged;
            _foreground.Dispose();
        }

        if (_single is not null)
        {
            _single.ShowRequested -= OnShowRequestedFromOtherInstance;
            _single.Dispose();
        }

        _settings?.Dispose();
        base.OnExit(e);
    }
}
