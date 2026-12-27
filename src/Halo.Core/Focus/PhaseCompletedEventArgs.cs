namespace Halo.Core.Focus;

/// <summary>
/// Raised when a phase ends: either it ran to its full length
/// (<see cref="Completed"/> true) or a Work phase was cut short by Reset
/// (<see cref="Completed"/> false). H-17 writes a <c>focus_sessions</c> row for
/// Work phases; H-18 shows the toast and chime.
/// </summary>
public sealed class PhaseCompletedEventArgs : EventArgs
{
    public PhaseCompletedEventArgs(TimerPhase phase, DateTime startedAtUtc, int secondsFocused, bool completed)
    {
        Phase = phase;
        StartedAtUtc = startedAtUtc;
        SecondsFocused = secondsFocused;
        Completed = completed;
    }

    /// <summary>The phase that just ended.</summary>
    public TimerPhase Phase { get; }

    /// <summary>When the phase began (UTC), excluding later pauses. H-17 stores this as started_at.</summary>
    public DateTime StartedAtUtc { get; }

    /// <summary>Seconds actually spent in the phase (not counting paused/suspended time).</summary>
    public int SecondsFocused { get; }

    /// <summary>True if the phase reached its full length; false if Reset ended it early.</summary>
    public bool Completed { get; }
}
