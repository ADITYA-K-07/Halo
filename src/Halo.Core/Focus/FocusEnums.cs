namespace Halo.Core.Focus;

/// <summary>The kind of interval the focus timer is currently on (PRD 4.1).</summary>
public enum TimerPhase
{
    Work,
    ShortBreak,
    LongBreak,
}

/// <summary>Whether the focus timer is stopped, counting down, or held (PRD 4.1).</summary>
public enum TimerState
{
    /// <summary>Nothing is counting; the next phase is ready and waits for Start.</summary>
    Idle,

    /// <summary>Counting down.</summary>
    Running,

    /// <summary>Held: time does not accrue until Resume.</summary>
    Paused,
}
