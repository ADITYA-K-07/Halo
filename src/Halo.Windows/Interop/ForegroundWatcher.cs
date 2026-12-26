using System.Runtime.InteropServices;

namespace Halo.Windows.Interop;

/// <summary>
/// Raises <see cref="ForegroundChanged"/> whenever the foreground window changes,
/// using a <c>SetWinEventHook(EVENT_SYSTEM_FOREGROUND)</c> hook (no polling).
///
/// Create it on a thread with a message loop (the WPF UI thread); out-of-context
/// callbacks are posted to that thread. Reused by H-05 (re-assert topmost),
/// H-30 (usage tracking) and H-34 (full-screen auto-hide).
/// </summary>
public sealed class ForegroundWatcher : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

    private delegate void WinEventProc(
        IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    // Kept in a field so the GC does not collect the delegate while the hook lives.
    private readonly WinEventProc _proc;
    private IntPtr _hook;

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(
        uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
        WinEventProc lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    public ForegroundWatcher()
    {
        _proc = OnWinEvent;
        _hook = SetWinEventHook(
            EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero,
            _proc, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
    }

    /// <summary>Fired with the newly-foreground window handle.</summary>
    public event EventHandler<IntPtr>? ForegroundChanged;

    private void OnWinEvent(
        IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (eventType == EVENT_SYSTEM_FOREGROUND && hwnd != IntPtr.Zero)
        {
            ForegroundChanged?.Invoke(this, hwnd);
        }
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWinEvent(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
