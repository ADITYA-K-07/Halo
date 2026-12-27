using System.Windows;
using System.Windows.Interop;
using Halo.App.Tray;
using Halo.App.ViewModels;
using Halo.App.Focus;
using Halo.App.Windows;
using Halo.Core.Data;
using Halo.Core.Focus;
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
    private HaloDatabase? _database;
    private FocusService? _focus;
    private FocusViewModel? _focusVm;
    private FocusNotifier? _focusNotifier;
    private DotWindow? _dot;
    private WheelWindow? _wheel;
    private OverlayController? _overlay;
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

        // Debug: --wheel-shot <path> renders the wheel to a PNG offscreen (for
        // verifying the layout without a screen capture), then exits.
        var shotIndex = Array.FindIndex(e.Args,
            a => string.Equals(a, "--wheel-shot", StringComparison.OrdinalIgnoreCase));
        if (shotIndex >= 0 && shotIndex + 1 < e.Args.Length)
        {
            var path = e.Args[shotIndex + 1];
            var shotWheel = new WheelWindow { Left = -10000, Top = -10000 };
            shotWheel.ViewModel.ActiveTool = WheelTool.Focus;   // show one selected slot
            shotWheel.Loaded += (_, _) =>
            {
                shotWheel.DebugForceTooltip("Focus");           // show one tooltip
                shotWheel.UpdateLayout();
                shotWheel.RenderToPng(path);
                shotWheel.Close();
                Shutdown();
            };
            shotWheel.Show();
            return;
        }

        // Debug: --wheel shows the wheel on its own, centred on the primary
        // monitor, so the H-08 layout and tooltips can be checked. H-09 replaces
        // this with opening the wheel from the dot. Closing it exits the app.
        if (e.Args.Any(a => string.Equals(a, "--wheel", StringComparison.OrdinalIgnoreCase)))
        {
            var wheel = new WheelWindow();
            wheel.CloseRequested += (_, _) => wheel.Close();
            var area = SystemParameters.WorkArea;
            wheel.Left = area.Left + ((area.Width - wheel.Width) / 2);
            wheel.Top = area.Top + ((area.Height - wheel.Height) / 2);
            wheel.Closed += (_, _) => Shutdown();
            wheel.Show();
            return;
        }

        // Debug: --focus-test runs a focus session with short lengths in a tiny
        // always-on-top window that shows the live phase/state/time, so sleep and
        // lock handling (H-16) can be checked by hand: lock with Win+L and watch
        // it pause and stay paused on unlock. H-18 replaces this with the panel.
        if (e.Args.Any(a => string.Equals(a, "--focus-test", StringComparison.OrdinalIgnoreCase)))
        {
            ShowFocusTestWindow();
            return;
        }

        // Debug: --focus-shot <path> renders the Focus panel offscreen to a PNG,
        // for verifying the H-18 layout/bindings without clicking through the UI.
        var focusShot = Array.FindIndex(e.Args,
            a => string.Equals(a, "--focus-shot", StringComparison.OrdinalIgnoreCase));
        if (focusShot >= 0 && focusShot + 1 < e.Args.Length)
        {
            RenderFocusShot(e.Args[focusShot + 1]);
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

        // Open (and migrate/create) the SQLite database up front so the focus,
        // to-do, clipboard and usage features (M3+) have their schema ready.
        _database = new HaloDatabase();
        _database.Initialize();

        // Focus timer runs for the life of the app, independent of any panel
        // (H-16). Completed/reset Work sessions persist via the repository (H-17);
        // H-18 binds the panel, dot arc, notification and chime to it.
        var focusSessions = new FocusSessionRepository(_database.Factory, Halo.Core.Time.SystemClock.Instance);
        _focus = new FocusService(_settings.Current, focusSessions);
        _focusVm = new FocusViewModel(_focus);

        _dot = new DotWindow(_settings);
        _dot.Show();

        // The dot shows a thin progress arc during a focus session (H-18).
        _focus.Timer.Ticked += UpdateDotFocusArc;
        _focus.Timer.StateChanged += UpdateDotFocusArc;

        // The wheel is created once and kept hidden so opening it is instant (the
        // 200 ms target, H-09). EnsureHandle creates its window handle now, which
        // runs OnSourceInitialized (the non-activating tool-window styles) without
        // showing it. The OverlayController owns opening it from a dot click and
        // closing it from the centre ✕.
        _wheel = new WheelWindow();
        new WindowInteropHelper(_wheel).EnsureHandle();
        _wheel.Hide();   // keep it out of sight until the first open
        _overlay = new OverlayController(_dot, _wheel, _focusVm);
        _shortcut = new WheelShortcut(_settings, _overlay.Toggle);

        // Keep the dot topmost whenever the foreground app changes (H-05).
        _foreground = new ForegroundWatcher();
        _foreground.ForegroundChanged += OnForegroundChanged;

        _tray = new HaloTrayIcon();
        _tray.ShowHideRequested += ToggleDot;
        _tray.QuitRequested += QuitApp;
        _tray.SetDotVisible(true);

        // End-of-phase Windows notification + soft chime (H-18).
        _focusNotifier = new FocusNotifier(_focus.Timer, _tray);
    }

    private void RenderFocusShot(string path)
    {
        var durations = new FixedFocusDurations();
        _focus = new FocusService(durations, Halo.Core.Time.SystemClock.Instance);
        _focus.Timer.Start();
        _focusVm = new FocusViewModel(_focus);

        var view = new Views.FocusView { DataContext = _focusVm };
        var panel = new System.Windows.Controls.Border
        {
            Style = (Style)FindResource("GlassPanel"),
            Width = 426,
            Height = 511,
            Child = view,
        };
        var root = new System.Windows.Controls.Grid { Width = 426, Height = 511 };
        root.Children.Add(new System.Windows.Shapes.Rectangle
        {
            Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x16, 0x1C, 0x38)),
        });
        root.Children.Add(panel);

        var size = new Size(426, 511);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();

        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(426, 511, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(root);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using (var stream = System.IO.File.Create(path))
        {
            encoder.Save(stream);
        }

        Shutdown();
    }

    private void UpdateDotFocusArc(object? sender, EventArgs e)
    {
        if (_focus is null || _dot is null)
        {
            return;
        }

        FocusTimer t = _focus.Timer;
        double total = t.PhaseDuration.TotalSeconds;
        double fraction = total <= 0 ? 0 : t.Remaining.TotalSeconds / total;
        _dot.SetFocusProgress(fraction, t.State != TimerState.Idle);
    }

    private void ShowFocusTestWindow()
    {
        var durations = new FixedFocusDurations
        {
            Work = TimeSpan.FromSeconds(60),
            ShortBreak = TimeSpan.FromSeconds(20),
            LongBreak = TimeSpan.FromSeconds(40),
            LongBreakEvery = 4,
        };
        _focus = new FocusService(durations, Halo.Core.Time.SystemClock.Instance);

        var text = new System.Windows.Controls.TextBlock
        {
            Foreground = System.Windows.Media.Brushes.White,
            FontSize = 18,
            Margin = new Thickness(18),
            Width = 300,
        };

        void Refresh()
        {
            var t = _focus.Timer;
            string paused = t.State == TimerState.Paused && t.PausedBySystem ? " (system)" : string.Empty;
            text.Text =
                $"Phase:  {t.CurrentPhase}\n" +
                $"State:  {t.State}{paused}\n" +
                $"Left:   {t.Remaining:mm\\:ss}\n" +
                $"Works:  {t.CompletedWorkSessions}\n\n" +
                "Lock with Win+L, then unlock: it should\nstay Paused (system) with the same time.";
        }

        _focus.Timer.Ticked += (_, _) => Refresh();
        _focus.Timer.StateChanged += (_, _) => Refresh();

        var window = new Window
        {
            Title = "Halo focus test",
            WindowStyle = WindowStyle.ToolWindow,
            Background = System.Windows.Media.Brushes.Black,
            SizeToContent = SizeToContent.WidthAndHeight,
            Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = text,
        };
        window.Closed += (_, _) => Shutdown();

        Refresh();
        _focus.Timer.Start();
        window.Show();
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
        _focusNotifier?.Dispose();
        if (_focus is not null)
        {
            _focus.Timer.Ticked -= UpdateDotFocusArc;
            _focus.Timer.StateChanged -= UpdateDotFocusArc;
        }

        _focusVm?.Dispose();
        _focus?.Dispose();
        _shortcut?.Dispose();
        _overlay?.Dispose();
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

    private WheelShortcut? _shortcut;
}
