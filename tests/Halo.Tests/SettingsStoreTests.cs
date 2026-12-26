using System.Text.Json;
using Halo.Core.Settings;

namespace Halo.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir;
    private readonly string _path;

    public SettingsStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "halo-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _path = Path.Combine(_dir, "settings.json");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch
        {
            // Ignore cleanup failures.
        }
    }

    [Fact]
    public void Defaults_MatchPrd()
    {
        var s = new HaloSettings();

        Assert.Equal("Ctrl+Alt+Space", s.Hotkey);
        Assert.Equal(0.5, s.IdleOpacity);
        Assert.Equal(4.0, s.IdleDelaySeconds);
        Assert.True(s.HideOverFullScreen);
        Assert.False(s.StartWithWindows);
        Assert.False(s.FirstRunDone);

        Assert.Equal(25, s.Focus.WorkMinutes);
        Assert.Equal(5, s.Focus.ShortBreakMinutes);
        Assert.Equal(15, s.Focus.LongBreakMinutes);
        Assert.Equal(4, s.Focus.LongBreakEvery);

        Assert.False(s.Clipboard.Paused);
        Assert.Equal(20, s.Clipboard.HistorySize);

        Assert.Equal(0, s.Sounds.SleepTimerDefaultMinutes);
        Assert.Equal(60, s.Sounds.MasterVolume);

        Assert.Equal(3, s.Slots.Length);
        Assert.All(s.Slots, slot => Assert.Null(slot));

        Assert.Empty(s.DotPositions);
    }

    [Fact]
    public void MissingFile_LoadsDefaults()
    {
        Assert.False(File.Exists(_path));

        using var store = new SettingsStore(_path);

        Assert.Equal("Ctrl+Alt+Space", store.Current.Hotkey);
        Assert.Equal(20, store.Current.Clipboard.HistorySize);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsValues()
    {
        using (var store = new SettingsStore(_path))
        {
            store.Current.IdleOpacity = 0.33;
            store.Current.FirstRunDone = true;
            store.Current.Focus.WorkMinutes = 50;
            store.Current.Clipboard.Paused = true;
            store.Current.DotPositions["monitor-1"] = new DotPosition
            {
                Edge = DotEdge.Bottom,
                Offset = 0.25,
            };
            store.Current.Slots[1] = new ShortcutAction { Kind = "OpenUrl", Data = "https://example.com" };
            store.Save();
        }

        Assert.True(File.Exists(_path));

        using var reloaded = new SettingsStore(_path);
        HaloSettings s = reloaded.Current;

        Assert.Equal(0.33, s.IdleOpacity);
        Assert.True(s.FirstRunDone);
        Assert.Equal(50, s.Focus.WorkMinutes);
        Assert.True(s.Clipboard.Paused);

        Assert.True(s.DotPositions.ContainsKey("monitor-1"));
        Assert.Equal(DotEdge.Bottom, s.DotPositions["monitor-1"].Edge);
        Assert.Equal(0.25, s.DotPositions["monitor-1"].Offset);

        Assert.Null(s.Slots[0]);
        Assert.NotNull(s.Slots[1]);
        Assert.Equal("OpenUrl", s.Slots[1]!.Kind);
        Assert.Equal("https://example.com", s.Slots[1]!.Data);
    }

    [Fact]
    public void EnumsRoundTripAsStrings()
    {
        using (var store = new SettingsStore(_path))
        {
            store.Current.DotPositions["m"] = new DotPosition { Edge = DotEdge.Top, Offset = 0.1 };
            store.Save();
        }

        string json = File.ReadAllText(_path);
        Assert.Contains("\"Top\"", json);
        Assert.DoesNotContain("\"Edge\": 2", json);
    }

    [Fact]
    public void CorruptFile_FallsBackToDefaultsAndQuarantines()
    {
        File.WriteAllText(_path, "{ this is not valid json ]]]");

        using var store = new SettingsStore(_path);

        // Defaults returned, no throw.
        Assert.Equal("Ctrl+Alt+Space", store.Current.Hotkey);

        // Original corrupt file moved aside.
        string[] quarantined = Directory.GetFiles(_dir, "settings.corrupt-*.json");
        Assert.Single(quarantined);
    }

    [Fact]
    public void UnknownFields_AreIgnored()
    {
        File.WriteAllText(
            _path,
            """
            {
              "Hotkey": "Ctrl+Shift+H",
              "SomeFutureSetting": 123,
              "Nested": { "x": true },
              "Clipboard": { "HistorySize": 7, "BrandNewFlag": "ignored" }
            }
            """);

        using var store = new SettingsStore(_path);

        Assert.Equal("Ctrl+Shift+H", store.Current.Hotkey);
        Assert.Equal(7, store.Current.Clipboard.HistorySize);
        // Absent members keep their defaults.
        Assert.Equal(0.5, store.Current.IdleOpacity);
    }

    [Fact]
    public void RequestSave_IsFlushedOnDispose()
    {
        using (var store = new SettingsStore(_path, TimeSpan.FromMinutes(5)))
        {
            store.Current.Hotkey = "Ctrl+Alt+Z";
            store.RequestSave(); // debounce is 5 min, so it will not fire on its own
            Assert.False(File.Exists(_path));
        } // Dispose flushes the pending save.

        Assert.True(File.Exists(_path));
        var loaded = JsonSerializer.Deserialize<HaloSettings>(File.ReadAllText(_path));
        Assert.Equal("Ctrl+Alt+Z", loaded!.Hotkey);
    }

    [Fact]
    public void RequestSave_WritesAfterDebounceInterval()
    {
        using var store = new SettingsStore(_path, TimeSpan.FromMilliseconds(50));
        store.Current.Hotkey = "Ctrl+Alt+Q";
        store.RequestSave();

        // Poll briefly for the background write.
        bool written = SpinUntil(() => File.Exists(_path), TimeSpan.FromSeconds(5));

        Assert.True(written);
    }

    private static bool SpinUntil(Func<bool> condition, TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return true;
            }

            Thread.Sleep(20);
        }

        return condition();
    }
}
