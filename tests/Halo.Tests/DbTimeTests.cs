using Halo.Core.Data;

namespace Halo.Tests;

public sealed class DbTimeTests
{
    [Fact]
    public void Instant_RoundTripsAsUtc()
    {
        var utc = new DateTime(2026, 12, 27, 9, 31, 58, 123, DateTimeKind.Utc);

        DateTime back = DbTime.FromText(DbTime.ToText(utc));

        Assert.Equal(DateTimeKind.Utc, back.Kind);
        Assert.Equal(utc, back);
    }

    [Fact]
    public void LocalInstant_IsNormalisedToUtc()
    {
        var local = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Local);

        DateTime back = DbTime.FromText(DbTime.ToText(local));

        Assert.Equal(DateTimeKind.Utc, back.Kind);
        Assert.Equal(local.ToUniversalTime(), back);
    }

    [Fact]
    public void DayKey_RoundTrips()
    {
        var day = new DateOnly(2026, 2, 9);

        Assert.Equal("2026-02-09", DbTime.DayKey(day));
        Assert.Equal(day, DbTime.DayFromKey(DbTime.DayKey(day)));
    }
}
