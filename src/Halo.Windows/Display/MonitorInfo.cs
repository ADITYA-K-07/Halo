namespace Halo.Windows.Display;

/// <summary>
/// A monitor in the current display layout: its bounds and work area in physical
/// pixels, its effective DPI, and a reasonably stable id used to remember the
/// dot's position per monitor (PRD 2.1, H-04).
/// </summary>
public sealed class MonitorInfo
{
    /// <summary>
    /// A stable id for this physical monitor. Prefers the monitor's hardware
    /// device interface name (survives re-plugging to a different port); falls
    /// back to the adapter device name.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>The adapter device name, e.g. <c>\\.\DISPLAY1</c>.</summary>
    public required string DeviceName { get; init; }

    /// <summary>Full monitor rectangle in physical pixels.</summary>
    public required PixelRect Bounds { get; init; }

    /// <summary>Work area (excludes the taskbar) in physical pixels.</summary>
    public required PixelRect WorkArea { get; init; }

    /// <summary>True for the primary monitor.</summary>
    public required bool IsPrimary { get; init; }

    /// <summary>Effective DPI (96 = 100%).</summary>
    public required double Dpi { get; init; }

    /// <summary>The HMONITOR handle (valid for the current session only).</summary>
    public required IntPtr Handle { get; init; }

    /// <summary>Scale factor (1.0 at 96 DPI).</summary>
    public double Scale => Dpi / 96.0;
}
