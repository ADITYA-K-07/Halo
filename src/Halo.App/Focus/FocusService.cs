using System.Windows.Threading;
using Halo.Core.Focus;
using Halo.Core.Settings;
using Halo.Core.Time;
using Halo.Windows.Interop;

namespace Halo.App.Focus;

/// <summary>
/// The app-level owner of the <see cref="FocusTimer"/> (PRD 4.1). It drives the
/// timer once a second with a WPF <see cref="DispatcherTimer"/> (only while
/// running, so idle CPU stays near zero), and pauses it on system suspend or
/// session lock through a <see cref="SessionMonitor"/> (H-16): suspend/lock call
/// <see cref="FocusTimer.SuspendForSystem"/>, resume/unlock call
/// <see cref="FocusTimer.ResumeFromSystem"/> (which leaves it paused until the
/// user presses Resume).
///
/// The service lives for the whole app, independent of the panel (PRD 2.3): the
/// timer keeps running when the wheel or panel closes. H-17 subscribes
/// <see cref="FocusTimer.PhaseCompleted"/> to persist sessions; H-18 binds the
/// panel, dot arc, toast and chime.
/// </summary>
public sealed class FocusService : IDisposable
{
    private readonly DispatcherTimer _driver;
    private readonly SessionMonitor _session;

    /// <summary>Creates the service over the live focus settings and the system clock.</summary>
    public FocusService(HaloSettings settings)
        : this(new SettingsFocusDurations(settings.Focus), SystemClock.Instance)
    {
    }

    /// <summary>Creates the service over explicit durations and clock (for the debug trigger).</summary>
    public FocusService(IFocusDurations durations, IClock clock)
    {
        Timer = new FocusTimer(durations, clock);

        _driver = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _driver.Tick += (_, _) => Timer.Tick();
        Timer.StateChanged += OnStateChanged;

        _session = new SessionMonitor();
        _session.Suspending += OnSuspendOrLock;
        _session.Locked += OnSuspendOrLock;
        _session.Resumed += OnResumeOrUnlock;
        _session.Unlocked += OnResumeOrUnlock;
    }

    /// <summary>The timer. H-18 binds the panel to it and calls Start/Pause/Resume/Reset.</summary>
    public FocusTimer Timer { get; }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        // Tick only while counting down; a paused or idle timer needs no polling.
        if (Timer.State == TimerState.Running)
        {
            if (!_driver.IsEnabled)
            {
                _driver.Start();
            }
        }
        else if (_driver.IsEnabled)
        {
            _driver.Stop();
        }
    }

    private void OnSuspendOrLock(object? sender, EventArgs e) => Timer.SuspendForSystem();

    private void OnResumeOrUnlock(object? sender, EventArgs e) => Timer.ResumeFromSystem();

    public void Dispose()
    {
        _driver.Stop();
        Timer.StateChanged -= OnStateChanged;
        _session.Suspending -= OnSuspendOrLock;
        _session.Locked -= OnSuspendOrLock;
        _session.Resumed -= OnResumeOrUnlock;
        _session.Unlocked -= OnResumeOrUnlock;
        _session.Dispose();
    }
}
