using Halo.Core.Data;
using Halo.Core.Time;
using Microsoft.Data.Sqlite;

namespace Halo.Core.Focus;

/// <summary>
/// SQLite-backed <see cref="IFocusSessionRepository"/> over the
/// <c>focus_sessions</c> table. Instants are stored as UTC text (<see cref="DbTime"/>);
/// day and week totals are derived by converting local midnights to a UTC range
/// using the clock's current offset, so a session counts toward the local date
/// on which it started (PRD 8). started_at is stored in a fixed-width sortable
/// UTC format, so the range comparison is a plain text comparison.
/// </summary>
public sealed class FocusSessionRepository : RepositoryBase, IFocusSessionRepository
{
    public FocusSessionRepository(SqliteConnectionFactory factory, IClock clock)
        : base(factory, clock)
    {
    }

    public long Add(DateTime startedAtUtc, int seconds, bool completed, long? taskId = null)
    {
        return WithConnection(connection =>
        {
            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText =
                "INSERT INTO focus_sessions (task_id, started_at, seconds, completed) " +
                "VALUES ($task, $started, $seconds, $completed); " +
                "SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$task", (object?)taskId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$started", DbTime.ToText(startedAtUtc));
            cmd.Parameters.AddWithValue("$seconds", seconds);
            cmd.Parameters.AddWithValue("$completed", completed ? 1 : 0);
            return (long)cmd.ExecuteScalar()!;
        });
    }

    public int FocusedSecondsToday()
    {
        DateTimeOffset start = LocalMidnight(Clock.LocalToday);
        return SumSecondsBetween(start.UtcDateTime, start.AddDays(1).UtcDateTime);
    }

    public int FocusedSecondsThisWeek()
    {
        DateOnly today = Clock.LocalToday;
        int daysSinceMonday = ((int)today.DayOfWeek + 6) % 7; // Monday = 0
        DateOnly weekStart = today.AddDays(-daysSinceMonday);

        DateTimeOffset start = LocalMidnight(weekStart);
        return SumSecondsBetween(start.UtcDateTime, start.AddDays(7).UtcDateTime);
    }

    private DateTimeOffset LocalMidnight(DateOnly date)
    {
        // Use the clock's current offset for the whole window: simple, deterministic
        // and testable. (A DST change inside the window is not modelled.)
        TimeSpan offset = Clock.LocalNow.Offset;
        return new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, offset);
    }

    private int SumSecondsBetween(DateTime startUtc, DateTime endUtc)
    {
        return WithConnection(connection =>
        {
            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText =
                "SELECT COALESCE(SUM(seconds), 0) FROM focus_sessions " +
                "WHERE started_at >= $start AND started_at < $end;";
            cmd.Parameters.AddWithValue("$start", DbTime.ToText(startUtc));
            cmd.Parameters.AddWithValue("$end", DbTime.ToText(endUtc));
            return Convert.ToInt32(cmd.ExecuteScalar());
        });
    }
}
