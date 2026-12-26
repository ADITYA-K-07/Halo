using System.Text.Json;
using System.Text.Json.Serialization;

namespace Halo.Core.Settings;

/// <summary>
/// Loads and saves <see cref="HaloSettings"/> as <c>settings.json</c> in the
/// Halo data directory. Saving is atomic (write a temp file, then replace) and
/// debounced so that, for example, dragging the dot does not write constantly.
///
/// Loading never throws: a missing or empty file yields defaults, and a corrupt
/// file is moved aside to <c>settings.corrupt-&lt;timestamp&gt;.json</c> before
/// defaults are returned.
/// </summary>
public sealed class SettingsStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter() },
        // Unknown members are ignored by default (UnmappedMemberHandling.Skip),
        // which is what PRD "unknown fields ignored" requires.
    };

    private readonly string _path;
    private readonly TimeSpan _debounceInterval;
    private readonly object _gate = new();
    private readonly object _writeLock = new();
    private readonly Timer _debounceTimer;

    private bool _savePending;
    private bool _disposed;

    /// <summary>
    /// Creates a store.
    /// </summary>
    /// <param name="filePath">
    /// Path of the settings file. Defaults to <c>settings.json</c> in the Halo
    /// data directory.
    /// </param>
    /// <param name="debounceInterval">
    /// How long to coalesce debounced saves. Defaults to 500 ms.
    /// </param>
    public SettingsStore(string? filePath = null, TimeSpan? debounceInterval = null)
    {
        _path = filePath ?? AppPaths.GetFilePath("settings.json");
        _debounceInterval = debounceInterval ?? TimeSpan.FromMilliseconds(500);
        _debounceTimer = new Timer(_ => OnDebounceElapsed(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        Current = LoadFromDisk();
    }

    /// <summary>The current, in-memory settings. Mutate this, then call a save method.</summary>
    public HaloSettings Current { get; private set; }

    /// <summary>Re-reads the file into <see cref="Current"/> and returns it. Never throws.</summary>
    public HaloSettings Load()
    {
        lock (_gate)
        {
            Current = LoadFromDisk();
            return Current;
        }
    }

    /// <summary>Writes <see cref="Current"/> to disk immediately, atomically.</summary>
    public void Save()
    {
        HaloSettings snapshot;
        lock (_gate)
        {
            _savePending = false;
            _debounceTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            snapshot = Current;
        }

        WriteAtomic(snapshot);
    }

    /// <summary>Replaces <see cref="Current"/> and writes it immediately, atomically.</summary>
    public void Save(HaloSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        lock (_gate)
        {
            Current = settings;
        }

        Save();
    }

    /// <summary>
    /// Schedules a save of <see cref="Current"/> after the debounce interval.
    /// Repeated calls within the interval collapse into a single write.
    /// </summary>
    public void RequestSave()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _savePending = true;
            _debounceTimer.Change(_debounceInterval, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Writes any pending debounced save now and disposes the timer.</summary>
    public void Dispose()
    {
        bool flush;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            flush = _savePending;
            _savePending = false;
        }

        if (flush)
        {
            WriteAtomic(Current);
        }

        _debounceTimer.Dispose();
    }

    private void OnDebounceElapsed()
    {
        HaloSettings snapshot;
        lock (_gate)
        {
            if (!_savePending || _disposed)
            {
                return;
            }

            _savePending = false;
            snapshot = Current;
        }

        try
        {
            WriteAtomic(snapshot);
        }
        catch
        {
            // A failed background save must not crash the app; the next save retries.
        }
    }

    private HaloSettings LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return new HaloSettings();
            }

            string json = File.ReadAllText(_path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new HaloSettings();
            }

            return JsonSerializer.Deserialize<HaloSettings>(json, JsonOptions) ?? new HaloSettings();
        }
        catch
        {
            // Corrupt or unreadable: quarantine it and fall back to defaults.
            // Startup must never fail because of settings.
            TryQuarantineCorruptFile();
            return new HaloSettings();
        }
    }

    private void TryQuarantineCorruptFile()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            string dir = Path.GetDirectoryName(_path) ?? ".";
            string stem = Path.GetFileNameWithoutExtension(_path);
            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
            string target = Path.Combine(dir, $"{stem}.corrupt-{timestamp}.json");
            File.Move(_path, target);
        }
        catch
        {
            // Best effort. If we cannot move it, a later save overwrites it anyway.
        }
    }

    private void WriteAtomic(HaloSettings settings)
    {
        lock (_writeLock)
        {
            string dir = Path.GetDirectoryName(_path) ?? ".";
            Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(settings, JsonOptions);

            // Unique temp name in the same directory so File.Replace/Move stays
            // on the same volume and two writers never collide.
            string temp = Path.Combine(dir, $"{Path.GetFileName(_path)}.{Guid.NewGuid():N}.tmp");
            File.WriteAllText(temp, json);

            try
            {
                if (File.Exists(_path))
                {
                    File.Replace(temp, _path, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(temp, _path);
                }
            }
            catch
            {
                TryDelete(temp);
                throw;
            }
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore: a stray temp file is harmless.
        }
    }
}
