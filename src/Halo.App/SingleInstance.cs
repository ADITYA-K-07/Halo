using System.Threading;

namespace Halo.App;

/// <summary>
/// Ensures only one Halo runs per user. The first instance owns a named mutex and
/// listens on a named event; a later launch sets that event (asking the first to
/// show its dot) and then exits (PRD 2.4).
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly string _eventName;
    private readonly Mutex _mutex;

    private EventWaitHandle? _signal;
    private Thread? _listener;
    private volatile bool _running;

    public SingleInstance(string name)
    {
        _eventName = name + ".show";
        _mutex = new Mutex(initiallyOwned: true, name + ".mutex", out bool createdNew);
        IsFirstInstance = createdNew;
    }

    /// <summary>True if this is the first (and only) running instance.</summary>
    public bool IsFirstInstance { get; }

    /// <summary>Raised (on a background thread) when another launch asks us to show the dot.</summary>
    public event Action? ShowRequested;

    /// <summary>First instance: begin listening for later launches.</summary>
    public void StartListening()
    {
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, _eventName);
        _running = true;
        _listener = new Thread(ListenLoop)
        {
            IsBackground = true,
            Name = "Halo single-instance listener",
        };
        _listener.Start();
    }

    /// <summary>Later instance: ask the first instance to show its dot.</summary>
    public void SignalFirstInstance()
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting(_eventName, out EventWaitHandle? handle))
            {
                handle.Set();
                handle.Dispose();
            }
        }
        catch
        {
            // If signalling fails the user can still click the dot; do not crash.
        }
    }

    private void ListenLoop()
    {
        while (_running && _signal is not null)
        {
            if (_signal.WaitOne(500))
            {
                ShowRequested?.Invoke();
            }
        }
    }

    public void Dispose()
    {
        _running = false;
        _listener?.Join(600);
        _signal?.Dispose();

        if (IsFirstInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch
            {
                // Not owned (e.g. never acquired); ignore.
            }
        }

        _mutex.Dispose();
    }
}
