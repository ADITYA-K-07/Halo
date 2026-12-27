using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Halo.Windows.Input;

/// <summary>
/// Mouse button-down information from the global low-level mouse hook. Screen
/// coordinates are physical pixels. Mouse events are always passed on.
/// </summary>
public sealed class GlobalMouseButtonDownEventArgs(int x, int y) : EventArgs
{
    public int X { get; } = x;

    public int Y { get; } = y;
}

/// <summary>
/// Keyboard information from the global low-level keyboard hook. Set
/// <see cref="Handled"/> to keep the key from reaching the foreground app.
/// </summary>
public sealed class GlobalKeyboardEventArgs(
    int virtualKey,
    bool isKeyDown,
    bool isShiftDown) : EventArgs
{
    public int VirtualKey { get; } = virtualKey;

    public bool IsKeyDown { get; } = isKeyDown;

    public bool IsShiftDown { get; } = isShiftDown;

    public bool Handled { get; set; }
}

/// <summary>
/// Temporary low-level mouse and keyboard hooks for Halo's non-activating
/// overlays. Install only while the wheel is open and keep subscribers fast.
/// </summary>
public sealed class GlobalInputHooks : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WhMouseLl = 14;

    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;

    private const int WmLButtonDown = 0x0201;
    private const int WmRButtonDown = 0x0204;
    private const int WmMButtonDown = 0x0207;
    private const int WmXButtonDown = 0x020B;

    private const int VkShift = 0x10;

    private readonly HookProc _mouseCallback;
    private readonly HookProc _keyboardCallback;

    private IntPtr _mouseHook;
    private IntPtr _keyboardHook;
    private bool _disposed;

    public GlobalInputHooks()
    {
        // Keep the delegates rooted for the full hook lifetime.
        _mouseCallback = MouseHookCallback;
        _keyboardCallback = KeyboardHookCallback;
    }

    public event EventHandler<GlobalMouseButtonDownEventArgs>? MouseButtonDown;

    public event EventHandler<GlobalKeyboardEventArgs>? KeyboardEvent;

    public bool IsInstalled => _mouseHook != IntPtr.Zero && _keyboardHook != IntPtr.Zero;

    public void Install()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsInstalled)
        {
            return;
        }

        IntPtr module = GetModuleHandle(null);
        _mouseHook = SetWindowsHookEx(WhMouseLl, _mouseCallback, module, 0);
        if (_mouseHook == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the mouse hook.");
        }

        _keyboardHook = SetWindowsHookEx(WhKeyboardLl, _keyboardCallback, module, 0);
        if (_keyboardHook == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            Uninstall();
            throw new Win32Exception(error, "Could not install the keyboard hook.");
        }
    }

    public void Uninstall()
    {
        if (_keyboardHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }

        if (_mouseHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }
    }

    private IntPtr MouseHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && IsMouseButtonDown(wParam))
        {
            var data = Marshal.PtrToStructure<MsllHookStruct>(lParam);
            try
            {
                MouseButtonDown?.Invoke(this, new GlobalMouseButtonDownEventArgs(data.Point.X, data.Point.Y));
            }
            catch
            {
                // A global hook must never strand input because an app subscriber
                // failed. Mouse input is always forwarded below.
            }
        }

        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    private IntPtr KeyboardHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && TryGetKeyState(wParam, out bool isKeyDown))
        {
            var data = Marshal.PtrToStructure<KbdllHookStruct>(lParam);
            var args = new GlobalKeyboardEventArgs(
                unchecked((int)data.VirtualKey),
                isKeyDown,
                (GetAsyncKeyState(VkShift) & 0x8000) != 0);

            try
            {
                KeyboardEvent?.Invoke(this, args);
            }
            catch
            {
                // Pass the key on if a subscriber fails.
                args.Handled = false;
            }

            if (args.Handled)
            {
                return new IntPtr(1);
            }
        }

        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    private static bool IsMouseButtonDown(IntPtr message)
    {
        int value = unchecked((int)message.ToInt64());
        return value is WmLButtonDown or WmRButtonDown or WmMButtonDown or WmXButtonDown;
    }

    private static bool TryGetKeyState(IntPtr message, out bool isKeyDown)
    {
        int value = unchecked((int)message.ToInt64());
        isKeyDown = value is WmKeyDown or WmSysKeyDown;
        return isKeyDown || value is WmKeyUp or WmSysKeyUp;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Uninstall();
        _disposed = true;
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Point
    {
        public readonly int X;
        public readonly int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct MsllHookStruct
    {
        public readonly Point Point;
        public readonly uint MouseData;
        public readonly uint Flags;
        public readonly uint Time;
        public readonly nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct KbdllHookStruct
    {
        public readonly uint VirtualKey;
        public readonly uint ScanCode;
        public readonly uint Flags;
        public readonly uint Time;
        public readonly nuint ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int hookId,
        HookProc callback,
        IntPtr module,
        uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hook,
        int code,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}
