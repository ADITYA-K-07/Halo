using Halo.Core.Time;

namespace Halo.Core.Focus;

/// <summary>
/// The focus-timer state machine (PRD 4.1, decisions D4/D5). Pure Core logic: it
/// holds no real timer. A 1 s driver calls <see cref="Tick"/> (wired to the UI in
/// H-18); remaining time is always computed from timestamps via the injected
/// <see cref="IClock"/>, never by counting ticks, so sleep, lock and irregular
/// ticks stay accurate.
///
/// Flow: Work runs; when it ends the break starts on its own; when the break ends
/// the timer returns to Idle with the next Work ready, waiting for Start. A long
/// break replaces the short one after every Nth completed work session.
/// </summary>
public sealed class FocusTimer
{
    private readonly IFocusDurations _durations;
    private readonly IClock _clock;

    private DateTime _runStartUtc;       // when the current running segment began
    private DateTime _phaseStartUtc;     // when the current phase first began (ignores later pauses)
    private TimeSpan _accumulated;       // elapsed in this phase before the current segment

    public FocusTimer(IFocusDurations durations, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(durations);
        ArgumentNullException.ThrowIfNull(clock);
        _durations = durations;
        _clock = clock;

        CurrentPhase = TimerPhase.Work;
        State = TimerState.Idle;
    }

    /// <summary>Fires whenever <see cref="State"/> or <see cref="CurrentPhase"/> changes.</summary>
    public event EventHandler? StateChanged;

    /// <summary>Fires on every <see cref="Tick"/>, for the UI to refresh the countdown.</summary>
    public event EventHandler? Ticked;

    /// <summary>Fires when a phase ends (completed in full, or a Work phase reset early).</summary>
    public event EventHandler<PhaseCompletedEventArgs>? PhaseCompleted;

    public TimerPhase CurrentPhase { get; private set; }

    public TimerState State { get; private set; }

    /// <summary>Number of Work phases completed in full since the last app start.</summary>
    public int CompletedWorkSessions { get; private set; }

    /// <summary>True when a system suspend/lock caused the current pause (PRD D4). Cleared by Resume.</summary>
    public bool PausedBySystem { get; private set; }

    /// <summary>Full length of the current phase, read live from settings.</summary>
    public TimeSpan PhaseDuration => DurationOf(CurrentPhase);

    /// <summary>Time spent in the current phase so far, excluding paused/suspended time.</summary>
    public TimeSpan Elapsed => State switch
    {
        TimerState.Running => _accumulated + (_clock.UtcNow - _runStartUtc),
        TimerState.Paused => _accumulated,
        _ => TimeSpan.Zero,
    };

    /// <summary>Time left in the current phase, never negative.</summary>
    public TimeSpan Remaining
    {
        get
        {
            TimeSpan left = PhaseDuration - Elapsed;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    /// <summary>Whole seconds left, rounded up so the countdown shows the starting value first.</summary>
    public int RemainingSeconds => (int)Math.Ceiling(Remaining.TotalSeconds);

    /// <summary>Starts counting the current phase. Only valid from Idle.</summary>
    public void Start()
    {
        if (State != TimerState.Idle)
        {
            return;
        }

        _accumulated = TimeSpan.Zero;
        _runStartUtc = _clock.UtcNow;
        _phaseStartUtc = _runStartUtc;
        PausedBySystem = false;
        State = TimerState.Running;
        RaiseStateChanged();
    }

    /// <summary>Holds the timer. Only valid while Running.</summary>
    public void Pause() => PauseInternal(bySystem: false);

    /// <summary>Resumes a held timer. Only valid while Paused.</summary>
    public void Resume()
    {
        if (State != TimerState.Paused)
        {
            return;
        }

        _runStartUtc = _clock.UtcNow;
        PausedBySystem = false;
        State = TimerState.Running;
        RaiseStateChanged();
    }

    /// <summary>
    /// Abandons the current phase and returns to a fresh Work phase in Idle. A
    /// Work phase with time on it reports a <see cref="PhaseCompleted"/> with
    /// <see cref="PhaseCompletedEventArgs.Completed"/> false so H-17 can record
    /// the partial session. The completed-work count (long-break cadence) is kept.
    /// </summary>
    public void Reset()
    {
        if (CurrentPhase == TimerPhase.Work && State != TimerState.Idle)
        {
            int seconds = SecondsFocusedSoFar();
            if (seconds > 0)
            {
                PhaseCompleted?.Invoke(this, new PhaseCompletedEventArgs(TimerPhase.Work, _phaseStartUtc, seconds, completed: false));
            }
        }

        CurrentPhase = TimerPhase.Work;
        State = TimerState.Idle;
        _accumulated = TimeSpan.Zero;
        PausedBySystem = false;
        RaiseStateChanged();
    }

    /// <summary>
    /// Advances the timer to "now" and completes the phase if its time is up.
    /// Called once a second by the driver; safe to call at any cadence.
    /// </summary>
    public void Tick()
    {
        if (State == TimerState.Running && Elapsed >= PhaseDuration)
        {
            CompleteCurrentPhase();
        }

        Ticked?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>System is suspending or the session is locking: pause so the gap is not counted (PRD D4).</summary>
    public void SuspendForSystem()
    {
        if (State == TimerState.Running)
        {
            PauseInternal(bySystem: true);
        }
    }

    /// <summary>
    /// System resumed or unlocked. The timer stays paused until the user presses
    /// Resume (PRD D4), so this only matters for whatever the UI shows.
    /// </summary>
    public void ResumeFromSystem()
    {
        // Intentionally leaves State == Paused. Kept as a named entry point so
        // H-16 wires resume/unlock symmetrically with suspend/lock.
    }

    private void PauseInternal(bool bySystem)
    {
        if (State != TimerState.Running)
        {
            return;
        }

        _accumulated += _clock.UtcNow - _runStartUtc;
        State = TimerState.Paused;
        PausedBySystem = bySystem;
        RaiseStateChanged();
    }

    private void CompleteCurrentPhase()
    {
        TimerPhase finished = CurrentPhase;
        int seconds = (int)Math.Round(Math.Min(Elapsed.TotalSeconds, PhaseDuration.TotalSeconds));

        PhaseCompleted?.Invoke(this, new PhaseCompletedEventArgs(finished, _phaseStartUtc, seconds, completed: true));

        if (finished == TimerPhase.Work)
        {
            CompletedWorkSessions++;

            bool longDue = _durations.LongBreakEvery > 0
                && CompletedWorkSessions % _durations.LongBreakEvery == 0;
            CurrentPhase = longDue ? TimerPhase.LongBreak : TimerPhase.ShortBreak;

            // The break starts on its own (D5): stay Running from now.
            _accumulated = TimeSpan.Zero;
            _runStartUtc = _clock.UtcNow;
            _phaseStartUtc = _runStartUtc;
            State = TimerState.Running;
        }
        else
        {
            // A break ended: the next Work waits for Start (D5).
            CurrentPhase = TimerPhase.Work;
            _accumulated = TimeSpan.Zero;
            State = TimerState.Idle;
        }

        RaiseStateChanged();
    }

    private int SecondsFocusedSoFar() =>
        (int)Math.Round(Math.Min(Elapsed.TotalSeconds, PhaseDuration.TotalSeconds));

    private TimeSpan DurationOf(TimerPhase phase) => phase switch
    {
        TimerPhase.Work => _durations.Work,
        TimerPhase.ShortBreak => _durations.ShortBreak,
        TimerPhase.LongBreak => _durations.LongBreak,
        _ => _durations.Work,
    };

    private void RaiseStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
