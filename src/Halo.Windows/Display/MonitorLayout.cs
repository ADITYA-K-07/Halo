using System.Runtime.InteropServices;
using Halo.Windows.Dpi;

namespace Halo.Windows.Display;

/// <summary>
/// Enumerates the current monitors and resolves a monitor from a screen point or
/// a saved id. Everything is in physical pixels; convert to WPF units with
/// <see cref="DpiHelper"/>. Reused by H-05 (display changes) and H-30 (usage).
/// </summary>
public static class MonitorLayout
{
    private const uint MonitorInfoFPrimary = 0x1;
    private const uint MonitorDefaultToNearest = 2;
    private const uint MonitorDefaultToPrimary = 1;
    private const uint EddGetDeviceInterfaceName = 0x00000001;

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref Rect lprcMonitor, IntPtr dwData);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int cbSize;
        public Rect rcMonitor;
        public Rect rcWork;
        public uint dwFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int cb;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;

        public uint StateFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfoEx lpmi);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint pt, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DisplayDevice lpDisplayDevice, uint dwFlags);

    /// <summary>All monitors in the current layout.</summary>
    public static IReadOnlyList<MonitorInfo> GetAll()
    {
        var monitors = new List<MonitorInfo>();

        bool Callback(IntPtr hMonitor, IntPtr hdc, ref Rect rect, IntPtr data)
        {
            var info = new MonitorInfoEx { cbSize = Marshal.SizeOf<MonitorInfoEx>() };
            if (GetMonitorInfo(hMonitor, ref info))
            {
                (double dpiX, _) = DpiHelper.GetDpiForMonitorHandle(hMonitor);
                monitors.Add(new MonitorInfo
                {
                    Id = ResolveStableId(info.szDevice),
                    DeviceName = info.szDevice,
                    Bounds = ToPixelRect(info.rcMonitor),
                    WorkArea = ToPixelRect(info.rcWork),
                    IsPrimary = (info.dwFlags & MonitorInfoFPrimary) != 0,
                    Dpi = dpiX,
                    Handle = hMonitor,
                });
            }

            return true;
        }

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Callback, IntPtr.Zero);
        return monitors;
    }

    /// <summary>The primary monitor, or the first enumerated one.</summary>
    public static MonitorInfo? GetPrimary()
    {
        IReadOnlyList<MonitorInfo> all = GetAll();
        foreach (MonitorInfo m in all)
        {
            if (m.IsPrimary)
            {
                return m;
            }
        }

        return all.Count > 0 ? all[0] : null;
    }

    /// <summary>The monitor nearest the given screen point (physical pixels).</summary>
    public static MonitorInfo? FromPoint(int xPixels, int yPixels)
    {
        IntPtr handle = MonitorFromPoint(new NativePoint { X = xPixels, Y = yPixels }, MonitorDefaultToNearest);
        IReadOnlyList<MonitorInfo> all = GetAll();

        foreach (MonitorInfo m in all)
        {
            if (m.Handle == handle)
            {
                return m;
            }
        }

        foreach (MonitorInfo m in all)
        {
            if (m.Bounds.Contains(xPixels, yPixels))
            {
                return m;
            }
        }

        return GetPrimary();
    }

    /// <summary>The monitor with the given saved id, if it is still connected.</summary>
    public static MonitorInfo? FromId(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        foreach (MonitorInfo m in GetAll())
        {
            if (m.Id == id)
            {
                return m;
            }
        }

        return null;
    }

    private static PixelRect ToPixelRect(Rect r) => new(r.Left, r.Top, r.Right, r.Bottom);

    private static string ResolveStableId(string deviceName)
    {
        try
        {
            var device = new DisplayDevice { cb = Marshal.SizeOf<DisplayDevice>() };
            if (EnumDisplayDevices(deviceName, 0, ref device, EddGetDeviceInterfaceName) &&
                !string.IsNullOrWhiteSpace(device.DeviceID))
            {
                return device.DeviceID;
            }
        }
        catch
        {
            // Fall through to the adapter name.
        }

        return deviceName;
    }
}
