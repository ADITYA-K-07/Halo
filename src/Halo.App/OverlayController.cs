using System;
using System.Windows.Threading;
using Halo.App.ViewModels;
using Halo.App.Windows;
using Halo.Windows.Display;
using Halo.Windows.Input;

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
    private readonly GlobalInputHooks _inputHooks = new();
    private readonly PanelWindow _panel = new();
    public IntPtr PreviousForegroundWindow => _panel.PreviousForegroundWindow;

    private Func<PixelRect?> _panelBounds = static () => null;
    private Func<bool> _panelHasKeyboardFocus = static () => false;

    private bool _isOpen;

    // True while the close animation is running, so a second trigger can't race
    // it (e.g. a hotkey press during the ~200 ms close).
    private bool _closing;

    public OverlayController(DotWindow dot, WheelWindow wheel, FocusViewModel? focus = null)
    {
        _dot = dot ?? throw new ArgumentNullException(nameof(dot));
        _wheel = wheel ?? throw new ArgumentNullException(nameof(wheel));

        _panel.FocusViewModel = focus;
        _dot.Clicked += OnDotClicked;
        ConfigurePanelInput(() => _panel.IsVisible ? _panel.Bounds : null, () => _panel.IsKeyboardFocusWithin);
        _wheel.ViewModel.PropertyChanged += OnToolChanged;
        _wheel.CloseRequested += OnWheelCloseRequested;
        _inputHooks.MouseButtonDown += OnGlobalMouseButtonDown;
        _inputHooks.KeyboardEvent += OnGlobalKeyboardEvent;
    }

    /// <summary>True while the wheel (and later the panel) is open.</summary>
    public bool IsOpen => _isOpen;

    /// <summary>
    /// Supplies the panel state once H-12 creates it. Keys other than Esc pass
    /// through while the panel owns keyboard focus, and clicks within its bounds
    /// do not close the overlay.
    /// </summary>
    public void ConfigurePanelInput(
        Func<PixelRect?> boundsProvider,
        Func<bool> keyboardFocusProvider)
    {
        _panelBounds = boundsProvider ?? throw new ArgumentNullException(nameof(boundsProvider));
        _panelHasKeyboardFocus = keyboardFocusProvider ?? throw new ArgumentNullException(nameof(keyboardFocusProvider));
    }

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

        // Install first so a visible wheel is never left without its required
        // input handling if Windows refuses one of the hooks.
        _inputHooks.Install();
        try
        {
            // Keep the resting dot out of the desktop sample.
            _dot.HideForWheel();
            _wheel.ShowFromDot(cx, cy);
            _isOpen = true;
        }
        catch
        {
            _inputHooks.Uninstall();
            _dot.ShowAfterWheel();
            throw;
        }
    }

    /// <summary>Closes the wheel, reversing the animation so the ✕ turns back into the dot.</summary>
    public void Close()
    {
        if (!_isOpen || _closing)
        {
            return;
        }

        _closing = true;
        _panel.Dismiss();
        _wheel.HideToDot(() =>
        {
            _inputHooks.Uninstall();
            _wheel.ClearKeyboardFocus();
            _dot.ShowAfterWheel();
            _isOpen = false;
            _closing = false;
        });
    }

    private void OnDotClicked(object? sender, EventArgs e) => Open();

    private void OnToolChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_isOpen && !_closing && e.PropertyName == nameof(_wheel.ViewModel.ActiveTool))
            _panel.Present(_wheel.ViewModel.ActiveTool, _wheel.GetScreenBounds());
    }

    private void OnWheelCloseRequested(object? sender, EventArgs e) => Close();

    private void OnGlobalMouseButtonDown(object? sender, GlobalMouseButtonDownEventArgs e)
    {
        if (!_isOpen || _wheel.GetScreenBounds().Contains(e.X, e.Y))
        {
            return;
        }

        PixelRect? panel = _panelBounds();
        if (panel is not null && panel.Value.Contains(e.X, e.Y))
        {
            return;
        }

        // Never close or animate inside the low-level hook callback. Queue the
        // work and return immediately so the original click reaches the app below.
        _wheel.Dispatcher.BeginInvoke(Close, DispatcherPriority.Input);
    }

    private void OnGlobalKeyboardEvent(object? sender, GlobalKeyboardEventArgs e)
    {
        const int vkTab = 0x09;
        const int vkEnter = 0x0D;
        const int vkEscape = 0x1B;
        const int vkLeft = 0x25;
        const int vkUp = 0x26;
        const int vkRight = 0x27;
        const int vkDown = 0x28;

        if (!_isOpen)
        {
            return;
        }

        if (e.VirtualKey == vkEscape)
        {
            e.Handled = true;
            if (e.IsKeyDown)
            {
                _wheel.Dispatcher.BeginInvoke(Close, DispatcherPriority.Input);
            }

            return;
        }

        // H-12 activates the panel only for text entry. Once it does, normal
        // typing and navigation belong to the panel; Esc remains global above.
        if (_panelHasKeyboardFocus())
        {
            return;
        }

        int direction = e.VirtualKey switch
        {
            vkLeft or vkUp => -1,
            vkRight or vkDown => 1,
            vkTab => e.IsShiftDown ? -1 : 1,
            _ => 0,
        };

        if (direction != 0)
        {
            e.Handled = true;
            if (e.IsKeyDown)
            {
                _wheel.Dispatcher.BeginInvoke(
                    () => _wheel.MoveKeyboardFocus(direction),
                    DispatcherPriority.Input);
            }

            return;
        }

        if (e.VirtualKey == vkEnter)
        {
            e.Handled = true;
            if (e.IsKeyDown)
            {
                _wheel.Dispatcher.BeginInvoke(
                    _wheel.ActivateKeyboardFocusedSlot,
                    DispatcherPriority.Input);
            }
        }
    }

    public void Dispose()
    {
        _dot.Clicked -= OnDotClicked;
        _wheel.ViewModel.PropertyChanged -= OnToolChanged;
        _panel.Close();
        _wheel.CloseRequested -= OnWheelCloseRequested;
        _inputHooks.MouseButtonDown -= OnGlobalMouseButtonDown;
        _inputHooks.KeyboardEvent -= OnGlobalKeyboardEvent;
        _inputHooks.Dispose();
    }
}
