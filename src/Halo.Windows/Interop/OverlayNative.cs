using System.Runtime.InteropServices;

namespace Halo.Windows.Interop;

public static class OverlayNative
{
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")]
    private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint hwnd, nint dc);
    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(nint target,int x,int y,int width,int height,nint source,int left,int top,uint operation);

    public static bool Capture(nint target,int left,int top,int width,int height)
    {
        var desktop = GetDC(0);
        if (desktop == 0) return false;
        try { return BitBlt(target,0,0,width,height,desktop,left,top,0x40CC0020); }
        finally { ReleaseDC(0,desktop); }
    }
}
