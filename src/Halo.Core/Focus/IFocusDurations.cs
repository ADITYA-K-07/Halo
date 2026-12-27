using Halo.Core.Settings;

namespace Halo.Core.Focus;

/// <summary>
/// Supplies the focus timer's phase lengths and long-break cadence. An interface
/// so the real lengths come from settings (PRD 4.1) while tests can use short,
/// sub-minute durations. Values are read live, so a settings change applies
/// without recreating the timer.
/// </summary>
public interface IFocusDurations
{
    TimeSpan Work { get; }

    TimeSpan ShortBreak { get; }

    TimeSpan LongBreak { get; }

    /// <summary>A long break replaces the short one after every Nth work session.</summary>
    int LongBreakEvery { get; }
}

/// <summary>
/// <see cref="IFocusDurations"/> backed by <see cref="FocusSettings"/> (whole
/// minutes). Holds a reference to the live settings so edits apply immediately.
/// </summary>
public sealed class SettingsFocusDurations : IFocusDurations
{
    private readonly FocusSettings _settings;

    public SettingsFocusDurations(FocusSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
    }

    public TimeSpan Work => TimeSpan.FromMinutes(_settings.WorkMinutes);

    public TimeSpan ShortBreak => TimeSpan.FromMinutes(_settings.ShortBreakMinutes);

    public TimeSpan LongBreak => TimeSpan.FromMinutes(_settings.LongBreakMinutes);

    public int LongBreakEvery => _settings.LongBreakEvery;
}

/// <summary>
/// Fixed, directly-set durations. Useful for the short manual focus test (H-16
/// debug trigger, H-18) where sub-minute breaks are wanted, and for tests.
/// </summary>
public sealed class FixedFocusDurations : IFocusDurations
{
    public TimeSpan Work { get; set; } = TimeSpan.FromMinutes(25);

    public TimeSpan ShortBreak { get; set; } = TimeSpan.FromMinutes(5);

    public TimeSpan LongBreak { get; set; } = TimeSpan.FromMinutes(15);

    public int LongBreakEvery { get; set; } = 4;
}
