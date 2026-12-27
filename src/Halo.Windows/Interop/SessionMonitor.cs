using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Halo.Windows.Interop;

/// <summary>
/// Raises <see cref="Suspending"/>/<see cref="Resumed"/> on power suspend/resume
/// and <see cref="Locked"/>/<see cref="Unlocked"/> on session lock/unlock
/// (PRD 4.1, 4.5, 9). Suspend/resume come from
/// <see cref="SystemEvents.PowerModeChanged"/>; lock/unlock come from
/// <c>WTSRegisterSessionNotification</c> and <c>WM_WTSSESSION_CHANGE</c> on a
/// message-only window.
///
/// Create it on a thread with a message loop (the WPF UI thread): it captures
/// that thread's <see cref="SynchronizationContext"/> and raises every event on
/// it, so handlers can touch the timer and UI safely even though power events
/// originate on a background thread. Reused by H-30 (usage idle/lock cut-off).
/// </summary>
public sealed class SessionMonitor : IDisposable
{
    private const int WM_WTSSESSION_CHANGE = 0x02B1;
    private const int WTS_SESSION_LOCK = 0x7;
    private const int WTS_SESSION_UNLOCK = 0x8;
    private const uint NOTIFY_FOR_THIS_SESSION = 0;

    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public int cbSize;
        public uint style;
        public WndProc lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(
        uint dwExStyle, string lpClassName, string? lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight,
        IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool UnregisterClass(string lpClassName, IntPtr hInstance);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSRegisterSessionNotification(IntPtr hWnd, uint dwFlags);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSUnRegisterSessionNotification(IntPtr hWnd);

    // Kept in a field so the GC cannot collect the delegate while the window lives.
    private readonly WndProc _wndProc;
    private readonly string _className;
    private readonly SynchronizationContext? _sync;
    private IntPtr _hwnd;
    private bool _classRegistered;
    private bool _disposed;

    /// <summary>The machine is about to suspend (sleep).</summary>
    public event EventHandler? Suspending;

    /// <summary>The machine has resumed from suspend.</summary>
    public event EventHandler? Resumed;

    /// <summary>The session was locked (e.g. Win+L).</summary>
    public event EventHandler? Locked;

    /// <summary>The session was unlocked.</summary>
    public event EventHandler? Unlocked;

    public SessionMonitor()
    {
        _sync = SynchronizationContext.Current;
        _wndProc = WindowProc;
        _className = "HaloSessionMonitor_" + Guid.NewGuid().ToString("N");

        var wc = new WNDCLASSEX
        {
            cbSize = Marshal.SizeOf<WNDCLASSEX>(),
            lpfnWndProc = _wndProc,
            lpszClassName = _className,
        };

        if (RegisterClassEx(ref wc) == 0)
        {
            throw new InvalidOperationException(
                $"SessionMonitor: RegisterClassEx failed ({Marshal.GetLastWin32Error()}).");
        }

        _classRegistered = true;

        _hwnd = CreateWindowEx(0, _className, null, 0, 0, 0, 0, 0, HWND_MESSAGE, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            UnregisterClass(_className, IntPtr.Zero);
            _classRegistered = false;
            throw new InvalidOperationException($"SessionMonitor: CreateWindowEx failed ({error}).");
        }

        // Best effort: if session notifications cannot be registered, lock/unlock
        // simply will not fire; the app still runs.
        WTSRegisterSessionNotification(_hwnd, NOTIFY_FOR_THIS_SESSION);
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_WTSSESSION_CHANGE)
        {
            int code = (int)wParam;
            if (code == WTS_SESSION_LOCK)
            {
                Raise(Locked);
            }
            else if (code == WTS_SESSION_UNLOCK)
            {
                Raise(Unlocked);
            }
        }

        return DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
        {
            Raise(Suspending);
        }
        else if (e.Mode == PowerModes.Resume)
        {
            Raise(Resumed);
        }
    }

    private void Raise(EventHandler? handler)
    {
        if (handler is null)
        {
            return;
        }

        if (_sync is not null)
        {
            _sync.Post(_ => handler(this, EventArgs.Empty), null);
        }
        else
        {
            handler(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;

        if (_hwnd != IntPtr.Zero)
        {
            WTSUnRegisterSessionNotification(_hwnd);
            DestroyWindow(_hwnd);
            _hwnd = IntPtr.Zero;
        }

        if (_classRegistered)
        {
            UnregisterClass(_className, IntPtr.Zero);
            _classRegistered = false;
        }
    }
}
