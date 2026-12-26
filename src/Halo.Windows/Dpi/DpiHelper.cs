using System.Runtime.InteropServices;

namespace Halo.Windows.Dpi;

/// <summary>
/// The single place for converting between physical screen pixels and WPF
/// device-independent units (DIPs, 1/96 inch), using per-monitor DPI
/// (<c>GetDpiForMonitor</c>). Keeping all of this maths here means the rest of
/// the app never hard-codes 96 or a scale factor (PRD section 7).
/// </summary>
public static class DpiHelper
{
    /// <summary>WPF's base DPI: 96 DIPs per inch (scale factor 1.0).</summary>
    public const double DefaultDpi = 96.0;

    private enum MonitorDpiType
    {
        Effective = 0,
        Angular = 1,
        Raw = 2,
    }

    // MONITOR_DEFAULTTONEAREST
    private const uint MonitorDefaultToNearest = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Point pt, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(
        IntPtr hmonitor, MonitorDpiType dpiType, out uint dpiX, out uint dpiY);

    /// <summary>
    /// Effective DPI of the monitor containing the given screen point (in physical
    /// pixels). Falls back to <see cref="DefaultDpi"/> if the query fails.
    /// </summary>
    public static (double DpiX, double DpiY) GetDpiForPoint(int xPixels, int yPixels)
    {
        IntPtr monitor = MonitorFromPoint(new Point { X = xPixels, Y = yPixels }, MonitorDefaultToNearest);
        return GetDpiForMonitorHandle(monitor);
    }

    /// <summary>
    /// Effective DPI of the monitor that most contains the given window. Falls
    /// back to <see cref="DefaultDpi"/> if the query fails.
    /// </summary>
    public static (double DpiX, double DpiY) GetDpiForWindow(IntPtr hwnd)
    {
        IntPtr monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        return GetDpiForMonitorHandle(monitor);
    }

    /// <summary>
    /// Effective DPI of the given monitor handle (HMONITOR). Falls back to
    /// <see cref="DefaultDpi"/> if the handle is null or the query fails.
    /// </summary>
    public static (double DpiX, double DpiY) GetDpiForMonitorHandle(IntPtr monitor)
    {
        if (monitor != IntPtr.Zero &&
            GetDpiForMonitor(monitor, MonitorDpiType.Effective, out uint dpiX, out uint dpiY) == 0)
        {
            return (dpiX, dpiY);
        }

        return (DefaultDpi, DefaultDpi);
    }

    /// <summary>Scale factor for a DPI value (1.0 at 96 DPI, 1.5 at 144 DPI).</summary>
    public static double ScaleFromDpi(double dpi) => dpi / DefaultDpi;

    /// <summary>Converts a measurement in physical pixels to WPF DIPs at the given DPI.</summary>
    public static double PixelsToDips(double pixels, double dpi) => pixels * DefaultDpi / dpi;

    /// <summary>Converts a measurement in WPF DIPs to physical pixels at the given DPI.</summary>
    public static double DipsToPixels(double dips, double dpi) => dips * dpi / DefaultDpi;
}
