namespace Halo.Core.Settings;

/// <summary>
/// The full set of user settings, persisted as <c>settings.json</c>. Every
/// property has a default matching PRD sections 8 and 4.7, so a fresh install
/// (or a missing/corrupt file) produces a complete, working configuration.
///
/// The model is a plain POCO graph so it round-trips with System.Text.Json.
/// Later issues extend the placeholder types (<see cref="ShortcutAction"/> in
/// H-32, <see cref="SoundMix"/> in H-29); because unknown JSON members are
/// ignored and absent members keep these defaults, those changes stay
/// backward-compatible.
/// </summary>
public sealed class HaloSettings
{
    /// <summary>Settings schema version, for future migrations.</summary>
    public int SchemaVersion { get; set; } = 1;

    // --- General (PRD 2.1, 2.2, 2.4, 4.7) ---

    /// <summary>Global hotkey that toggles the wheel.</summary>
    public string Hotkey { get; set; } = "Ctrl+Alt+Space";

    /// <summary>Dot opacity when idle (0..1). PRD 2.1 default 50%.</summary>
    public double IdleOpacity { get; set; } = 0.5;

    /// <summary>Seconds without the pointer over the dot before it fades. PRD 2.1 default 4 s.</summary>
    public double IdleDelaySeconds { get; set; } = 4.0;

    /// <summary>Hide the dot over full-screen apps. PRD 2.4 default on.</summary>
    public bool HideOverFullScreen { get; set; } = true;

    /// <summary>Launch Halo at sign-in. Off until the user opts in (PRD 2.4).</summary>
    public bool StartWithWindows { get; set; }

    /// <summary>Set once the first-run tour has been completed or skipped (PRD 2.4).</summary>
    public bool FirstRunDone { get; set; }

    // --- Dot position, per monitor (PRD 2.1; H-04 reads/writes this) ---

    /// <summary>
    /// Saved dot position keyed by a stable monitor id. Empty by default; H-03
    /// shows the dot at a temporary spot and H-04 fills this in on drag.
    /// </summary>
    public Dictionary<string, DotPosition> DotPositions { get; set; } = new();

    /// <summary>
    /// The monitor id the dot was last snapped to, so startup can restore it to
    /// the right monitor (PRD 2.1). Null before the dot has ever been moved.
    /// </summary>
    public string? ActiveDotMonitorId { get; set; }

    // --- Feature groups ---

    public FocusSettings Focus { get; set; } = new();

    public ClipboardSettings Clipboard { get; set; } = new();

    public SoundSettings Sounds { get; set; } = new();

    /// <summary>
    /// The three user shortcut slots (PRD 4.6). A null entry is an empty slot.
    /// The payload shape is owned by H-32.
    /// </summary>
    public ShortcutAction?[] Slots { get; set; } = new ShortcutAction?[3];
}

/// <summary>Which work-area edge the dot is snapped to.</summary>
public enum DotEdge
{
    Left,
    Right,
    Top,
    Bottom,
}

/// <summary>A dot resting position on one monitor (PRD 2.1, H-04).</summary>
public sealed class DotPosition
{
    /// <summary>The work-area edge the dot is snapped to.</summary>
    public DotEdge Edge { get; set; } = DotEdge.Right;

    /// <summary>Position along that edge, as a fraction 0..1 (0 = top/left end).</summary>
    public double Offset { get; set; } = 0.5;
}

/// <summary>Focus-timer lengths (PRD 4.1, minutes).</summary>
public sealed class FocusSettings
{
    public int WorkMinutes { get; set; } = 25;

    public int ShortBreakMinutes { get; set; } = 5;

    public int LongBreakMinutes { get; set; } = 15;

    /// <summary>A long break replaces the short one every Nth break.</summary>
    public int LongBreakEvery { get; set; } = 4;
}

/// <summary>Clipboard-history settings (PRD 4.3).</summary>
public sealed class ClipboardSettings
{
    /// <summary>When true, recording is paused.</summary>
    public bool Paused { get; set; }

    /// <summary>How many unpinned items to keep. PRD 4.3 default 20.</summary>
    public int HistorySize { get; set; } = 20;
}

/// <summary>Sound-mixer settings (PRD 4.4, 4.7).</summary>
public sealed class SoundSettings
{
    /// <summary>Default sleep-timer length in minutes; 0 means off.</summary>
    public int SleepTimerDefaultMinutes { get; set; }

    /// <summary>Start and stop sounds with focus work phases (PRD 4.4).</summary>
    public bool PlayWithFocus { get; set; }

    /// <summary>Master volume 0..100. Appendix A default 60.</summary>
    public int MasterVolume { get; set; } = 60;

    /// <summary>The scene last selected. Scene keys are defined by H-27.</summary>
    public string CurrentScene { get; set; } = "Rain";

    /// <summary>
    /// Saved layer volumes keyed by "Scene/Layer". Empty by default: the mixer
    /// (H-27) falls back to the Appendix A per-layer defaults for any missing
    /// key, so those defaults are not duplicated here.
    /// </summary>
    public Dictionary<string, int> SceneLevels { get; set; } = new();

    /// <summary>User-saved mixes (PRD 4.4; managed by H-29).</summary>
    public List<SoundMix> SavedMixes { get; set; } = new();
}

/// <summary>A named saved mix (PRD 4.4). Fleshed out by H-29.</summary>
public sealed class SoundMix
{
    public string Name { get; set; } = string.Empty;

    public string Scene { get; set; } = "Rain";

    public Dictionary<string, int> Levels { get; set; } = new();

    public int Master { get; set; } = 60;
}

/// <summary>
/// A shortcut assigned to a wheel slot (PRD 4.6). Placeholder shape; H-32 owns
/// the full set of kinds and the data format.
/// </summary>
public sealed class ShortcutAction
{
    /// <summary>Action kind, e.g. OpenPath, OpenUrl, System, KeyCombo (H-32).</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Kind-specific data (path, URL, system action id, recorded keys).</summary>
    public string? Data { get; set; }
}
