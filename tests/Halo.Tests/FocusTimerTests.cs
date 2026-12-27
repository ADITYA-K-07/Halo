using Halo.Core.Focus;

namespace Halo.Tests;

public sealed class FocusTimerTests
{
    private sealed class TestDurations : IFocusDurations
    {
        public TimeSpan Work { get; set; } = TimeSpan.FromMinutes(25);
        public TimeSpan ShortBreak { get; set; } = TimeSpan.FromMinutes(5);
        public TimeSpan LongBreak { get; set; } = TimeSpan.FromMinutes(15);
        public int LongBreakEvery { get; set; } = 4;
    }

    private readonly TestClock _clock = new();
    private readonly TestDurations _durations = new();

    private FocusTimer New() => new(_durations, _clock);

    [Fact]
    public void Initial_IsIdleWorkWithFullTime()
    {
        var t = New();

        Assert.Equal(TimerState.Idle, t.State);
        Assert.Equal(TimerPhase.Work, t.CurrentPhase);
        Assert.Equal(TimeSpan.Zero, t.Elapsed);
        Assert.Equal(_durations.Work, t.Remaining);
        Assert.Equal(1500, t.RemainingSeconds);
        Assert.Equal(0, t.CompletedWorkSessions);
    }

    [Fact]
    public void Start_RunsAndCountsDownFromTimestamps()
    {
        var t = New();
        t.Start();
        Assert.Equal(TimerState.Running, t.State);

        _clock.Advance(TimeSpan.FromSeconds(90));

        Assert.Equal(TimeSpan.FromSeconds(90), t.Elapsed);
        Assert.Equal(TimeSpan.FromSeconds(1410), t.Remaining);
    }

    [Fact]
    public void Start_IgnoredWhenNotIdle()
    {
        var t = New();
        t.Start();
        _clock.Advance(TimeSpan.FromSeconds(30));
        t.Start(); // should be a no-op, not restart

        Assert.Equal(TimeSpan.FromSeconds(30), t.Elapsed);
    }

    [Fact]
    public void Pause_FreezesElapsed_ResumeContinues()
    {
        var t = New();
        t.Start();
        _clock.Advance(TimeSpan.FromSeconds(60));

        t.Pause();
        Assert.Equal(TimerState.Paused, t.State);
        _clock.Advance(TimeSpan.FromSeconds(120)); // paused time must not count

        Assert.Equal(TimeSpan.FromSeconds(60), t.Elapsed);

        t.Resume();
        Assert.Equal(TimerState.Running, t.State);
        _clock.Advance(TimeSpan.FromSeconds(60));

        Assert.Equal(TimeSpan.FromSeconds(120), t.Elapsed);
    }

    [Fact]
    public void Pause_IgnoredWhenNotRunning()
    {
        var t = New();
        t.Pause(); // from Idle
        Assert.Equal(TimerState.Idle, t.State);
    }

    [Fact]
    public void WorkCompletes_StartsBreakOnItsOwn()
    {
        var t = New();
        PhaseCompletedEventArgs? completed = null;
        t.PhaseCompleted += (_, e) => completed = e;

        t.Start();
        _clock.Advance(_durations.Work);
        t.Tick();

        Assert.NotNull(completed);
        Assert.Equal(TimerPhase.Work, completed!.Phase);
        Assert.True(completed.Completed);
        Assert.Equal(1500, completed.SecondsFocused);

        // Break is now running without the user doing anything (D5).
        Assert.Equal(TimerPhase.ShortBreak, t.CurrentPhase);
        Assert.Equal(TimerState.Running, t.State);
        Assert.Equal(1, t.CompletedWorkSessions);
    }

    [Fact]
    public void PhaseCompleted_ReportsPhaseStart_UnaffectedByPauses()
    {
        var t = New();
        DateTime start = _clock.UtcNow;
        PhaseCompletedEventArgs? completed = null;
        t.PhaseCompleted += (_, e) => completed = e;

        t.Start();
        _clock.Advance(TimeSpan.FromSeconds(600));
        t.Pause();
        _clock.Advance(TimeSpan.FromMinutes(10)); // paused: must not shift the start
        t.Resume();
        _clock.Advance(TimeSpan.FromSeconds(900));
        t.Tick();

        Assert.NotNull(completed);
        Assert.Equal(start, completed!.StartedAtUtc);
    }

    [Fact]
    public void BreakCompletes_ReturnsToIdleWork()
    {
        var t = New();
        t.Start();
        _clock.Advance(_durations.Work);
        t.Tick(); // work -> short break (running)

        _clock.Advance(_durations.ShortBreak);
        t.Tick(); // break -> idle work

        Assert.Equal(TimerPhase.Work, t.CurrentPhase);
        Assert.Equal(TimerState.Idle, t.State);
    }

    [Fact]
    public void EveryFourthBreakIsLong()
    {
        var t = New();

        Assert.Equal(TimerPhase.ShortBreak, RunWorkToBreak(t)); // 1
        CompleteBreak(t);
        Assert.Equal(TimerPhase.ShortBreak, RunWorkToBreak(t)); // 2
        CompleteBreak(t);
        Assert.Equal(TimerPhase.ShortBreak, RunWorkToBreak(t)); // 3
        CompleteBreak(t);
        Assert.Equal(TimerPhase.LongBreak, RunWorkToBreak(t)); // 4
        CompleteBreak(t);
        Assert.Equal(TimerPhase.ShortBreak, RunWorkToBreak(t)); // 5
    }

    [Fact]
    public void Reset_DuringWork_RecordsPartialAndReturnsToIdle()
    {
        var t = New();
        PhaseCompletedEventArgs? completed = null;
        t.PhaseCompleted += (_, e) => completed = e;

        t.Start();
        _clock.Advance(TimeSpan.FromSeconds(120));
        t.Reset();

        Assert.NotNull(completed);
        Assert.Equal(TimerPhase.Work, completed!.Phase);
        Assert.False(completed.Completed);
        Assert.Equal(120, completed.SecondsFocused);

        Assert.Equal(TimerState.Idle, t.State);
        Assert.Equal(TimerPhase.Work, t.CurrentPhase);
        Assert.Equal(TimeSpan.Zero, t.Elapsed);
    }

    [Fact]
    public void Reset_WithNoTime_DoesNotRecord()
    {
        var t = New();
        int raised = 0;
        t.PhaseCompleted += (_, _) => raised++;

        t.Start();
        t.Reset(); // no time elapsed

        Assert.Equal(0, raised);
        Assert.Equal(TimerState.Idle, t.State);
    }

    [Fact]
    public void Reset_KeepsLongBreakCadence()
    {
        var t = New();
        RunWorkToBreak(t); // completed work #1
        CompleteBreak(t);
        RunWorkToBreak(t); // completed work #2
        CompleteBreak(t);
        RunWorkToBreak(t); // completed work #3
        CompleteBreak(t);

        // Start a 4th work, reset it partway — it must not count.
        t.Start();
        _clock.Advance(TimeSpan.FromSeconds(30));
        t.Reset();
        Assert.Equal(3, t.CompletedWorkSessions);

        // The next completed work is the 4th and gets the long break.
        Assert.Equal(TimerPhase.LongBreak, RunWorkToBreak(t));
    }

    [Fact]
    public void SuspendWhileRunning_Pauses_AndTimeIsNotCounted()
    {
        var t = New();
        t.Start();
        _clock.Advance(TimeSpan.FromSeconds(60));

        t.SuspendForSystem();
        Assert.Equal(TimerState.Paused, t.State);
        Assert.True(t.PausedBySystem);

        _clock.Advance(TimeSpan.FromMinutes(30)); // asleep: not counted

        t.ResumeFromSystem();
        Assert.Equal(TimerState.Paused, t.State); // stays paused until user resumes (D4)
        Assert.Equal(TimeSpan.FromSeconds(60), t.Elapsed);

        t.Resume();
        Assert.False(t.PausedBySystem);
        _clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(TimeSpan.FromSeconds(120), t.Elapsed);
    }

    [Fact]
    public void SuspendWhenIdle_DoesNothing()
    {
        var t = New();
        t.SuspendForSystem();
        Assert.Equal(TimerState.Idle, t.State);
        Assert.False(t.PausedBySystem);
    }

    [Fact]
    public void Tick_RaisesTickedEvent()
    {
        var t = New();
        int ticks = 0;
        t.Ticked += (_, _) => ticks++;

        t.Start();
        t.Tick();
        t.Tick();

        Assert.Equal(2, ticks);
    }

    [Fact]
    public void StateChanged_FiresOnStartPauseResume()
    {
        var t = New();
        int changes = 0;
        t.StateChanged += (_, _) => changes++;

        t.Start();   // 1
        t.Pause();   // 2
        t.Resume();  // 3

        Assert.Equal(3, changes);
    }

    // Completes a Work phase and returns the break phase that auto-started.
    private TimerPhase RunWorkToBreak(FocusTimer t)
    {
        t.Start();
        _clock.Advance(_durations.Work);
        t.Tick();
        return t.CurrentPhase;
    }

    // Completes the currently running break, returning the timer to Idle Work.
    private void CompleteBreak(FocusTimer t)
    {
        TimeSpan breakLen = t.CurrentPhase == TimerPhase.LongBreak ? _durations.LongBreak : _durations.ShortBreak;
        _clock.Advance(breakLen);
        t.Tick();
    }
}
