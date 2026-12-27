using Halo.Core.Data;
using Halo.Core.Focus;
using Microsoft.Data.Sqlite;

namespace Halo.Tests;

public sealed class FocusSessionRepositoryTests : IDisposable
{
    // A deliberately non-UTC local zone (+05:30) so day/week grouping is tested
    // against a real offset, not just UTC.
    private static readonly TimeSpan Offset = TimeSpan.FromHours(5.5);

    private readonly string _dir;
    private readonly HaloDatabase _db;
    private readonly TestClock _clock;

    public FocusSessionRepositoryTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "halo-focus-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _db = new HaloDatabase(Path.Combine(_dir, "halo.db"));
        _db.Initialize();

        // "Now" is Tuesday 2026-03-10 10:00 local (+05:30).
        _clock = new TestClock(new DateTimeOffset(2026, 3, 10, 10, 0, 0, Offset));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, recursive: true); } catch { /* ignore */ }
    }

    private FocusSessionRepository NewRepo() => new(_db.Factory, _clock);

    // Expresses a local wall-clock time (+05:30) as the UTC instant stored.
    private static DateTime LocalAsUtc(int y, int mo, int d, int h, int mi, int s = 0) =>
        new DateTimeOffset(y, mo, d, h, mi, s, Offset).UtcDateTime;

    [Fact]
    public void Add_ReturnsRowId_AndStoresRow()
    {
        var repo = NewRepo();
        long id = repo.Add(LocalAsUtc(2026, 3, 10, 9, 30), 1500, completed: true);
        Assert.True(id > 0);
    }

    [Fact]
    public void Today_CountsOnlySessionsStartedOnTheLocalDate()
    {
        var repo = NewRepo();
        repo.Add(LocalAsUtc(2026, 3, 10, 9, 30), 1500, true);   // today
        repo.Add(LocalAsUtc(2026, 3, 10, 14, 0), 300, true);    // today
        repo.Add(LocalAsUtc(2026, 3, 9, 22, 30), 1500, true);   // yesterday (local)

        Assert.Equal(1800, repo.FocusedSecondsToday());
    }

    [Fact]
    public void Today_MidnightBoundaryIsLocal()
    {
        var repo = NewRepo();
        repo.Add(LocalAsUtc(2026, 3, 10, 0, 0, 0), 100, true);    // exactly local midnight -> today
        repo.Add(LocalAsUtc(2026, 3, 9, 23, 59, 59), 200, true);  // one second before -> yesterday

        Assert.Equal(100, repo.FocusedSecondsToday());
    }

    [Fact]
    public void Week_StartsMonday_Local()
    {
        var repo = NewRepo();
        repo.Add(LocalAsUtc(2026, 3, 9, 8, 0), 60, true);    // Monday (week start) -> in
        repo.Add(LocalAsUtc(2026, 3, 10, 9, 0), 60, true);   // Tuesday (today) -> in
        repo.Add(LocalAsUtc(2026, 3, 15, 20, 0), 60, true);  // Sunday -> in
        repo.Add(LocalAsUtc(2026, 3, 8, 20, 0), 999, true);  // previous Sunday -> out
        repo.Add(LocalAsUtc(2026, 3, 16, 0, 0), 999, true);  // next Monday -> out

        Assert.Equal(180, repo.FocusedSecondsThisWeek());
    }

    [Fact]
    public void Totals_IncludeResetPartialSessions()
    {
        var repo = NewRepo();
        repo.Add(LocalAsUtc(2026, 3, 10, 9, 0), 1500, completed: true);
        repo.Add(LocalAsUtc(2026, 3, 10, 10, 0), 120, completed: false); // reset partial still focused time

        Assert.Equal(1620, repo.FocusedSecondsToday());
    }

    [Fact]
    public void Totals_SurviveRestart()
    {
        NewRepo().Add(LocalAsUtc(2026, 3, 10, 9, 0), 1500, true);

        // A new repository over the same database file (as if the app restarted).
        var reopened = new FocusSessionRepository(_db.Factory, _clock);
        Assert.Equal(1500, reopened.FocusedSecondsToday());
    }

    [Fact]
    public void Empty_TotalsAreZero()
    {
        var repo = NewRepo();
        Assert.Equal(0, repo.FocusedSecondsToday());
        Assert.Equal(0, repo.FocusedSecondsThisWeek());
    }
}
