namespace Halo.Core.Focus;

/// <summary>
/// Stores completed and reset Work sessions and reports focused-time totals
/// (PRD 4.1, 8). Totals group a session by the local date of its start (PRD 8).
/// </summary>
public interface IFocusSessionRepository
{
    /// <summary>
    /// Records one Work session and returns its row id. <paramref name="taskId"/>
    /// is null until H-21 pins a task.
    /// </summary>
    long Add(DateTime startedAtUtc, int seconds, bool completed, long? taskId = null);

    /// <summary>Total focused seconds whose session started on the local "today".</summary>
    int FocusedSecondsToday();

    /// <summary>Total focused seconds whose session started in the current local week (Monday start).</summary>
    int FocusedSecondsThisWeek();
}
