using System.Runtime.InteropServices;
using Halo.Windows.Display;

namespace Halo.Windows.Interop;

/// <summary>
/// Moves a window using physical screen pixels, which is reliable across
/// monitors of different DPI (unlike WPF's primary-DPI Left/Top). Also reads the
/// cursor position in physical pixels for dragging.
/// </summary>
public static class WindowPlacement
{
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;

    private static readonly IntPtr HWND_TOPMOST = new(-1);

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

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint lpPoint);

    /// <summary>The window's bounds in physical pixels.</summary>
    public static PixelRect GetBounds(IntPtr hwnd)
    {
        if (GetWindowRect(hwnd, out Rect r))
        {
            return new PixelRect(r.Left, r.Top, r.Right, r.Bottom);
        }

        return default;
    }

    /// <summary>Moves the window's top-left to (x, y) in physical pixels, without resizing or activating it.</summary>
    public static void Move(IntPtr hwnd, int x, int y)
    {
        SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    /// <summary>
    /// Re-asserts the window as topmost without moving, resizing or activating it.
    /// Use when another app may have inserted a window above it.
    /// </summary>
    public static void SetTopmost(IntPtr hwnd)
    {
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>Current cursor position in physical pixels.</summary>
    public static (int X, int Y) GetCursorPosition()
    {
        if (GetCursorPos(out NativePoint p))
        {
            return (p.X, p.Y);
        }

        return (0, 0);
    }
}
