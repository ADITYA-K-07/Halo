using Halo.Core.Time;

namespace Halo.Tests;

/// <summary>
/// A controllable <see cref="IClock"/> for tests. Set <see cref="LocalNow"/> to
/// fix the local time (and its offset); <see cref="UtcNow"/> and
/// <see cref="LocalToday"/> follow from it. <see cref="Advance"/> moves time
/// forward.
/// </summary>
public sealed class TestClock : IClock
{
    public TestClock(DateTimeOffset localNow)
    {
        LocalNow = localNow;
    }

    /// <summary>Starts at an arbitrary fixed local time (UTC offset zero).</summary>
    public TestClock()
        : this(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero))
    {
    }

    public DateTimeOffset LocalNow { get; set; }

    public DateTime UtcNow => LocalNow.UtcDateTime;

    public DateOnly LocalToday => DateOnly.FromDateTime(LocalNow.DateTime);

    /// <summary>Moves the clock forward by <paramref name="delta"/>.</summary>
    public void Advance(TimeSpan delta) => LocalNow = LocalNow.Add(delta);
}
