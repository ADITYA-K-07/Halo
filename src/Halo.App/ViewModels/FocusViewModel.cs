using System;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Halo.App.Focus;
using Halo.Core.Focus;

namespace Halo.App.ViewModels;

/// <summary>
/// View model for the Focus panel (PRD 4.1, Appendix A). Reflects the live
/// <see cref="FocusService"/>: the ring geometry, the mm:ss time left, the
/// subtitle, the primary button label, and "Focused today". Every timer tick or
/// state change invalidates all bindings; the Primary and Reset commands drive
/// the timer. The timer itself keeps running regardless of this view.
/// </summary>
public sealed partial class FocusViewModel : ObservableObject, IDisposable
{
    private const double RingDiameter = 200;
    private const double RingThickness = 8;

    private readonly FocusService _service;

    public FocusViewModel(FocusService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;

        Timer.Ticked += OnTimerChanged;
        Timer.StateChanged += OnTimerChanged;
        Timer.PhaseCompleted += OnTimerChanged;
    }

    private FocusTimer Timer => _service.Timer;

    /// <summary>Fraction of the phase still remaining (1 = full), the accent portion of the ring.</summary>
    public double RingFraction
    {
        get
        {
            double total = Timer.PhaseDuration.TotalSeconds;
            return total <= 0 ? 0 : Math.Clamp(Timer.Remaining.TotalSeconds / total, 0, 1);
        }
    }

    /// <summary>The remaining-time arc, drawn clockwise from the top.</summary>
    public Geometry RingGeometry => BuildRing(RingFraction);

    /// <summary>Time left as mm:ss.</summary>
    public string TimeText
    {
        get
        {
            int s = Timer.RemainingSeconds;
            return $"{s / 60:00}:{s % 60:00}";
        }
    }

    /// <summary>Caption under the time (PRD 4.1).</summary>
    public string Subtitle => Timer.State == TimerState.Idle
        ? "ready to start"
        : Timer.CurrentPhase == TimerPhase.Work ? "until your break" : "of your break";

    /// <summary>Primary button label: Start / Pause / Resume by state.</summary>
    public string PrimaryLabel => Timer.State switch
    {
        TimerState.Running => "Pause",
        TimerState.Paused => "Resume",
        _ => "Start",
    };

    /// <summary>"Focused today" value, e.g. "1 h 22 min".</summary>
    public string FocusedTodayText => FormatDuration(_service.FocusedSecondsToday());

    [RelayCommand]
    private void Primary()
    {
        switch (Timer.State)
        {
            case TimerState.Running:
                Timer.Pause();
                break;
            case TimerState.Paused:
                Timer.Resume();
                break;
            default:
                Timer.Start();
                break;
        }
    }

    [RelayCommand]
    private void Reset() => Timer.Reset();

    private void OnTimerChanged(object? sender, EventArgs e) => OnPropertyChanged(string.Empty);

    /// <summary>Formats seconds as "H h M min" or "M min" (PRD 4.1 example "1 h 22 min").</summary>
    public static string FormatDuration(int seconds)
    {
        int minutes = Math.Max(0, seconds) / 60;
        int hours = minutes / 60;
        int mins = minutes % 60;
        return hours > 0 ? $"{hours} h {mins} min" : $"{mins} min";
    }

    private static Geometry BuildRing(double fraction)
    {
        const double r = (RingDiameter - RingThickness) / 2; // stroke centred inside the 200px box
        const double cx = RingDiameter / 2;
        const double cy = RingDiameter / 2;

        if (fraction <= 0)
        {
            return Geometry.Empty;
        }

        if (fraction >= 1)
        {
            var full = new EllipseGeometry(new System.Windows.Point(cx, cy), r, r);
            full.Freeze();
            return full;
        }

        double angle = 2 * Math.PI * fraction;
        var start = new System.Windows.Point(cx, cy - r);
        var end = new System.Windows.Point(cx + (r * Math.Sin(angle)), cy - (r * Math.Cos(angle)));

        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(start, isFilled: false, isClosed: false);
            ctx.ArcTo(
                end,
                new System.Windows.Size(r, r),
                rotationAngle: 0,
                isLargeArc: fraction > 0.5,
                SweepDirection.Clockwise,
                isStroked: true,
                isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    public void Dispose()
    {
        Timer.Ticked -= OnTimerChanged;
        Timer.StateChanged -= OnTimerChanged;
        Timer.PhaseCompleted -= OnTimerChanged;
    }
}
