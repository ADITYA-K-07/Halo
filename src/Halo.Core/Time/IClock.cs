namespace Halo.Core.Time;

/// <summary>
/// The single source of "now" for every feature, so timers, totals and usage
/// accounting can be tested without the wall clock. PRD 8: times are stored in
/// UTC, and "today" is grouped by the local date.
/// </summary>
public interface IClock
{
    /// <summary>The current UTC instant. Its <see cref="DateTime.Kind"/> is <see cref="DateTimeKind.Utc"/>.</summary>
    DateTime UtcNow { get; }

    /// <summary>The current local time, with its UTC offset.</summary>
    DateTimeOffset LocalNow { get; }

    /// <summary>The local calendar date, used to group "today" (PRD 8).</summary>
    DateOnly LocalToday { get; }
}

/// <summary>The real clock, backed by the system time.</summary>
public sealed class SystemClock : IClock
{
    /// <summary>A shared instance; the clock holds no state.</summary>
    public static readonly SystemClock Instance = new();

    public DateTime UtcNow => DateTime.UtcNow;

    public DateTimeOffset LocalNow => DateTimeOffset.Now;

    public DateOnly LocalToday => DateOnly.FromDateTime(DateTime.Now);
}
