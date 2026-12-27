using System;
using System.Media;
using System.Windows;
using Halo.App.Tray;
using Halo.Core.Focus;

namespace Halo.App.Focus;

/// <summary>
/// Announces the end of each focus phase (PRD 4.1): a Windows notification plus a
/// soft bundled chime. Work ending → "Time for a break"; a break ending →
/// "Break's over". Reset (an incomplete Work phase) is not announced.
/// </summary>
public sealed class FocusNotifier : IDisposable
{
    private readonly FocusTimer _timer;
    private readonly HaloTrayIcon _tray;
    private SoundPlayer? _chime;

    public FocusNotifier(FocusTimer timer, HaloTrayIcon tray)
    {
        ArgumentNullException.ThrowIfNull(timer);
        ArgumentNullException.ThrowIfNull(tray);
        _timer = timer;
        _tray = tray;
        _timer.PhaseCompleted += OnPhaseCompleted;
    }

    private void OnPhaseCompleted(object? sender, PhaseCompletedEventArgs e)
    {
        // Only announce phases that ran to their end, not a Reset.
        if (!e.Completed)
        {
            return;
        }

        (string title, string message) = e.Phase == TimerPhase.Work
            ? ("Time for a break", "Nice focus — your break has started.")
            : ("Break's over", "Ready when you are. Press Start for the next session.");

        _tray.ShowNotification(title, message);
        PlayChime();
    }

    private void PlayChime()
    {
        try
        {
            if (_chime is null)
            {
                var uri = new Uri("pack://application:,,,/Assets/Sounds/chime.wav");
                System.Windows.Resources.StreamResourceInfo? res = Application.GetResourceStream(uri);
                if (res is null)
                {
                    return;
                }

                _chime = new SoundPlayer(res.Stream);
                _chime.Load();
            }

            _chime.Play();
        }
        catch
        {
            // A missing or unplayable chime must never crash the timer.
        }
    }

    public void Dispose()
    {
        _timer.PhaseCompleted -= OnPhaseCompleted;
        _chime?.Dispose();
    }
}
