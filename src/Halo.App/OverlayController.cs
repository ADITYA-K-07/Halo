using System;
using Halo.App.Windows;

namespace Halo.App;

/// <summary>
/// Owns the open/close state of the overlay (dot, wheel and — from H-12 — the
/// panel). Every open and close path goes through here: a dot click, the centre
/// ✕, and later Esc, an outside click (H-10) and the hotkey (H-11). Keeping one
/// owner means the dot-to-✕ animation and the "only one thing open at a time"
/// rule live in a single place.
/// </summary>
public sealed class OverlayController : IDisposable
{
    private readonly DotWindow _dot;
    private readonly WheelWindow _wheel;

    private bool _isOpen;

    // True while the close animation is running, so a second trigger can't race
    // it (e.g. a hotkey press during the ~200 ms close).
    private bool _closing;

    public OverlayController(DotWindow dot, WheelWindow wheel)
    {
        _dot = dot ?? throw new ArgumentNullException(nameof(dot));
        _wheel = wheel ?? throw new ArgumentNullException(nameof(wheel));

        _dot.Clicked += OnDotClicked;
        _wheel.CloseRequested += OnWheelCloseRequested;
    }

    /// <summary>True while the wheel (and later the panel) is open.</summary>
    public bool IsOpen => _isOpen;

    /// <summary>Opens the wheel at the dot if closed, closes it if open. The hotkey (H-11) uses this.</summary>
    public void Toggle()
    {
        if (_isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>Opens the wheel, growing it from the dot and morphing the dot into the ✕.</summary>
    public void Open()
    {
        if (_isOpen || _closing)
        {
            return;
        }

        (int cx, int cy) = _dot.GetCenterScreen();

        // Show the wheel first (its morph dot sits exactly over the real dot at the
        // same size), then hide the real dot: the swap is seamless.
        _wheel.ShowFromDot(cx, cy);
        _dot.HideForWheel();
        _isOpen = true;
    }

    /// <summary>Closes the wheel, reversing the animation so the ✕ turns back into the dot.</summary>
    public void Close()
    {
        if (!_isOpen || _closing)
        {
            return;
        }

        _closing = true;
        _wheel.HideToDot(() =>
        {
            _dot.ShowAfterWheel();
            _isOpen = false;
            _closing = false;
        });
    }

    private void OnDotClicked(object? sender, EventArgs e) => Open();

    private void OnWheelCloseRequested(object? sender, EventArgs e) => Close();

    public void Dispose()
    {
        _dot.Clicked -= OnDotClicked;
        _wheel.CloseRequested -= OnWheelCloseRequested;
    }
}
