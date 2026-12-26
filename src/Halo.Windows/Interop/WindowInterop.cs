using System.Runtime.InteropServices;

namespace Halo.Windows.Interop;

/// <summary>
/// Small helpers for applying Win32 extended window styles that WPF does not
/// expose. Targets 64-bit Windows (the <c>*Ptr</c> entry points).
/// </summary>
public static class WindowInterop
{
    private const int GWL_EXSTYLE = -20;

    // Extended window styles.
    private const long WS_EX_TOOLWINDOW = 0x00000080; // keep out of the Alt+Tab list
    private const long WS_EX_NOACTIVATE = 0x08000000; // never take foreground/activation

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    /// <summary>
    /// Adds <c>WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW</c> to the window so that
    /// clicking it never steals keyboard focus and it stays out of the taskbar
    /// and the Alt+Tab list. Call once the window handle exists
    /// (e.g. from <c>OnSourceInitialized</c>).
    /// </summary>
    public static void MakeNonActivatingToolWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        long exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        exStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
    }
}
