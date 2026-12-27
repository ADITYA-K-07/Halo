using System.Globalization;

namespace Halo.Core.Data;

/// <summary>
/// Converts between .NET time values and the text SQLite stores. Instants are
/// kept as round-trip UTC ISO-8601 (PRD 8), and a "day" is the local calendar
/// date as <c>yyyy-MM-dd</c>, the key used to group usage and done tasks by day.
/// </summary>
public static class DbTime
{
    private const string DayFormat = "yyyy-MM-dd";

    /// <summary>Formats a UTC instant for storage. Any kind is normalised to UTC first.</summary>
    public static string ToText(DateTime instant)
    {
        DateTime utc = instant.Kind switch
        {
            DateTimeKind.Utc => instant,
            DateTimeKind.Local => instant.ToUniversalTime(),
            _ => DateTime.SpecifyKind(instant, DateTimeKind.Utc),
        };

        return utc.ToString("O", CultureInfo.InvariantCulture);
    }

    /// <summary>Parses a stored instant back to a UTC <see cref="DateTime"/>.</summary>
    public static DateTime FromText(string text)
    {
        DateTime parsed = DateTime.Parse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

        return DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
    }

    /// <summary>The storage key for a local calendar date.</summary>
    public static string DayKey(DateOnly day) => day.ToString(DayFormat, CultureInfo.InvariantCulture);

    /// <summary>Parses a stored day key back to a <see cref="DateOnly"/>.</summary>
    public static DateOnly DayFromKey(string key) =>
        DateOnly.ParseExact(key, DayFormat, CultureInfo.InvariantCulture);
}
