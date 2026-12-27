using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using Halo.Core.Settings;
using Halo.Windows.Display;
using Halo.Windows.Dpi;
using Halo.Windows.Interop;

namespace Halo.App.Windows;

/// <summary>
/// The resting floating dot (PRD 2.1): a transparent, topmost, non-activating
/// tool window showing the concentric-ring dot. It fades when idle, can be
/// dragged anywhere (across monitors), snaps to the nearest work-area edge on
/// release, and remembers its position per monitor.
///
/// Positioning is done in physical pixels via <see cref="WindowPlacement"/> so it
/// is correct across monitors of different DPI; the pixel/DIP maths goes through
/// <see cref="DpiHelper"/>.
/// </summary>
public partial class DotWindow : Window
{
    // Dot geometry in DIPs; kept in sync with DotWindow.xaml.
    private const double DotRadiusDip = 30;
    private const double EdgeInsetDip = 8;
    private const double DragThresholdDip = 4;

    private static readonly Duration FadeDuration = new(TimeSpan.FromMilliseconds(150));
    private static readonly TimeSpan SnapDuration = TimeSpan.FromMilliseconds(200);

    private readonly SettingsStore _settings;
    private readonly double _idleOpacity;
    private readonly DispatcherTimer _idleTimer;

    private IntPtr _hwnd;
    private HwndSource? _source;

    // Drag state.
    private bool _pointerDown;
    private bool _dragging;
    private double _dragThresholdPx = DragThresholdDip;
    private (int X, int Y) _cursorStart;
    private (int X, int Y) _windowStart;

    // Snap animation state.
    private bool _animating;
    private Stopwatch? _snapClock;
    private (double X, double Y) _snapFrom;
    private (double X, double Y) _snapTo;

    /// <summary>Raised when the dot is clicked (not dragged). The wheel uses this (H-09).</summary>
    public event EventHandler? Clicked;

    public DotWindow(SettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        InitializeComponent();

        _settings = settings;
        _idleOpacity = settings.Current.IdleOpacity;
        _idleTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(settings.Current.IdleDelaySeconds),
        };
        _idleTimer.Tick += OnIdleElapsed;

        Opacity = 1.0;
        MouseEnter += OnDotMouseEnter;
        MouseLeave += OnDotMouseLeave;
        MouseLeftButtonDown += OnDotMouseDown;
        MouseMove += OnDotMouseMove;
        MouseLeftButtonUp += OnDotMouseUp;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwnd = new WindowInteropHelper(this).Handle;
        WindowInterop.MakeNonActivatingToolWindow(_hwnd);

        RestorePosition();

        // React to monitor layout, resolution and DPI changes (H-05). No polling.
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(WndProc);
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Closed += OnClosed;

        _idleTimer.Start();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _source?.RemoveHook(WndProc);
        StopSnapAnimation();
    }

    /// <summary>
    /// Re-asserts the dot as topmost. Called when the foreground window changes
    /// (H-05), in case another topmost window was placed above it.
    /// </summary>
    public void ReassertTopmost()
    {
        if (_hwnd != IntPtr.Zero)
        {
            WindowPlacement.SetTopmost(_hwnd);
        }
    }

    /// <summary>
    /// The dot's centre in physical screen pixels. The wheel (H-09) opens centred
    /// here and the open/close animation slides between here and the wheel centre.
    /// </summary>
    public (int X, int Y) GetCenterScreen()
    {
        PixelRect b = WindowPlacement.GetBounds(_hwnd);
        return (b.CenterX, b.CenterY);
    }

    /// <summary>
    /// Shows a thin progress arc around the dot during a focus session (PRD 2.1).
    /// <paramref name="fraction"/> is the remaining-time fraction (1 = full); the
    /// arc is hidden when <paramref name="active"/> is false (Idle).
    /// </summary>
    public void SetFocusProgress(double fraction, bool active)
    {
        if (!active || fraction <= 0)
        {
            FocusArc.Visibility = Visibility.Collapsed;
            return;
        }

        FocusArc.Data = BuildArc(Math.Clamp(fraction, 0, 1));
        FocusArc.Visibility = Visibility.Visible;
    }

    // Arc centred in the 140x140 window, just outside the 60 px dot.
    private const double ArcCenter = 70;
    private const double ArcRadius = 35;

    private static Geometry BuildArc(double fraction)
    {
        if (fraction >= 1)
        {
            var full = new EllipseGeometry(new Point(ArcCenter, ArcCenter), ArcRadius, ArcRadius);
            full.Freeze();
            return full;
        }

        double angle = 2 * Math.PI * fraction;
        var start = new Point(ArcCenter, ArcCenter - ArcRadius);
        var end = new Point(
            ArcCenter + (ArcRadius * Math.Sin(angle)),
            ArcCenter - (ArcRadius * Math.Cos(angle)));

        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(start, isFilled: false, isClosed: false);
            ctx.ArcTo(end, new Size(ArcRadius, ArcRadius), 0, fraction > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Hides the dot while the wheel is open (the morph dot stands in for it).</summary>
    public void HideForWheel() => Hide();

    /// <summary>Shows the dot again when the wheel closes, keeping it on top.</summary>
    public void ShowAfterWheel()
    {
        Show();
        ReassertTopmost();
    }

    // --- Display changes (H-05) ---

    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int WM_DPICHANGED = 0x02E0;

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // SystemEvents fires on its own thread; marshal to the UI thread.
        Dispatcher.BeginInvoke(ReconcileDisplay);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_DISPLAYCHANGE || msg == WM_DPICHANGED)
        {
            // Let WPF finish handling the DPI change (window resize), then reconcile.
            Dispatcher.BeginInvoke(ReconcileDisplay);
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Keeps the dot on a real monitor and at its edge after a display change. If
    /// the monitor it was on is gone, moves it to the nearest remaining monitor.
    /// </summary>
    private void ReconcileDisplay()
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        PixelRect bounds = WindowPlacement.GetBounds(_hwnd);
        int winW = bounds.Width;
        int winH = bounds.Height;

        HaloSettings s = _settings.Current;
        MonitorInfo? mon = s.ActiveDotMonitorId is null ? null : MonitorLayout.FromId(s.ActiveDotMonitorId);

        DotEdge edge = DotEdge.Right;
        double offset = 0.5;
        bool save = false;

        if (mon is not null &&
            s.ActiveDotMonitorId is not null &&
            s.DotPositions.TryGetValue(s.ActiveDotMonitorId, out DotPosition? saved))
        {
            edge = saved.Edge;
            offset = saved.Offset;
        }
        else
        {
            // The dot's monitor is gone: move it to the monitor nearest its current
            // position (the remaining monitor), remembering it there.
            mon = MonitorLayout.FromPoint(bounds.CenterX, bounds.CenterY) ?? MonitorLayout.GetPrimary();
            if (mon is not null)
            {
                if (s.DotPositions.TryGetValue(mon.Id, out DotPosition? existing))
                {
                    edge = existing.Edge;
                    offset = existing.Offset;
                }

                s.ActiveDotMonitorId = mon.Id;
                s.DotPositions[mon.Id] = new DotPosition { Edge = edge, Offset = offset };
                save = true;
            }
        }

        if (mon is null)
        {
            return;
        }

        (int left, int top) = ComputePlacement(mon, edge, offset, winW, winH);
        StopSnapAnimation();
        WindowPlacement.Move(_hwnd, left, top);

        if (save)
        {
            _settings.Save();
        }
    }

    // --- Idle fade ---

    private void OnDotMouseEnter(object sender, RoutedEventArgs e)
    {
        _idleTimer.Stop();
        FadeTo(1.0);
    }

    private void OnDotMouseLeave(object sender, RoutedEventArgs e)
    {
        if (_pointerDown)
        {
            return;
        }

        RestartIdleCountdown();
    }

    private void OnIdleElapsed(object? sender, EventArgs e)
    {
        _idleTimer.Stop();
        FadeTo(_idleOpacity);
    }

    private void RestartIdleCountdown()
    {
        _idleTimer.Stop();
        _idleTimer.Start();
    }

    private void FadeTo(double targetOpacity)
    {
        var animation = new DoubleAnimation(targetOpacity, FadeDuration)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        BeginAnimation(OpacityProperty, animation);
    }

    // --- Drag and click ---

    private void OnDotMouseDown(object sender, MouseButtonEventArgs e)
    {
        _pointerDown = true;
        _dragging = false;
        _cursorStart = WindowPlacement.GetCursorPosition();

        PixelRect bounds = WindowPlacement.GetBounds(_hwnd);
        _windowStart = (bounds.Left, bounds.Top);

        // 4 DIP threshold, in physical pixels for the monitor under the cursor.
        MonitorInfo? mon = MonitorLayout.FromPoint(_cursorStart.X, _cursorStart.Y);
        double dpi = mon?.Dpi ?? DpiHelper.DefaultDpi;
        _dragThresholdPx = DpiHelper.DipsToPixels(DragThresholdDip, dpi);

        _idleTimer.Stop();
        FadeTo(1.0);
        CaptureMouse();
        e.Handled = true;
    }

    private void OnDotMouseMove(object sender, MouseEventArgs e)
    {
        if (!_pointerDown)
        {
            return;
        }

        (int cx, int cy) = WindowPlacement.GetCursorPosition();
        int dx = cx - _cursorStart.X;
        int dy = cy - _cursorStart.Y;

        if (!_dragging)
        {
            if (Math.Abs(dx) <= _dragThresholdPx && Math.Abs(dy) <= _dragThresholdPx)
            {
                return;
            }

            _dragging = true;
            StopSnapAnimation();
        }

        WindowPlacement.Move(_hwnd, _windowStart.X + dx, _windowStart.Y + dy);
    }

    private void OnDotMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pointerDown)
        {
            return;
        }

        _pointerDown = false;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        if (_dragging)
        {
            _dragging = false;
            SnapToNearestEdge();
        }
        else
        {
            Clicked?.Invoke(this, EventArgs.Empty);
        }

        RestartIdleCountdown();
        e.Handled = true;
    }

    // --- Snapping and placement ---

    private void SnapToNearestEdge()
    {
        PixelRect bounds = WindowPlacement.GetBounds(_hwnd);
        int winW = bounds.Width;
        int winH = bounds.Height;
        int cx = bounds.CenterX;
        int cy = bounds.CenterY;

        MonitorInfo? mon = MonitorLayout.FromPoint(cx, cy) ?? MonitorLayout.GetPrimary();
        if (mon is null)
        {
            return;
        }

        PixelRect wa = mon.WorkArea;
        double dotR = DpiHelper.DipsToPixels(DotRadiusDip, mon.Dpi);

        double distLeft = cx - wa.Left;
        double distRight = wa.Right - cx;
        double distTop = cy - wa.Top;
        double distBottom = wa.Bottom - cy;
        double nearest = Math.Min(Math.Min(distLeft, distRight), Math.Min(distTop, distBottom));

        DotEdge edge;
        double offset;
        if (nearest == distLeft || nearest == distRight)
        {
            edge = nearest == distLeft ? DotEdge.Left : DotEdge.Right;
            double cyClamped = Math.Clamp(cy, wa.Top + dotR, wa.Bottom - dotR);
            offset = (cyClamped - wa.Top) / wa.Height;
        }
        else
        {
            edge = nearest == distTop ? DotEdge.Top : DotEdge.Bottom;
            double cxClamped = Math.Clamp(cx, wa.Left + dotR, wa.Right - dotR);
            offset = (cxClamped - wa.Left) / wa.Width;
        }

        offset = Math.Clamp(offset, 0, 1);

        (int left, int top) = ComputePlacement(mon, edge, offset, winW, winH);
        AnimateMoveTo(left, top);

        _settings.Current.DotPositions[mon.Id] = new DotPosition { Edge = edge, Offset = offset };
        _settings.Current.ActiveDotMonitorId = mon.Id;
        _settings.Save();
    }

    private void RestorePosition()
    {
        PixelRect bounds = WindowPlacement.GetBounds(_hwnd);
        int winW = bounds.Width;
        int winH = bounds.Height;

        HaloSettings s = _settings.Current;
        MonitorInfo? mon = s.ActiveDotMonitorId is null ? null : MonitorLayout.FromId(s.ActiveDotMonitorId);

        DotEdge edge = DotEdge.Right;
        double offset = 0.5;

        if (mon is not null &&
            s.ActiveDotMonitorId is not null &&
            s.DotPositions.TryGetValue(s.ActiveDotMonitorId, out DotPosition? saved))
        {
            edge = saved.Edge;
            offset = saved.Offset;
        }
        else
        {
            // Saved monitor gone (or never set): fall back to the primary, reusing
            // its own saved position if we have one.
            mon = MonitorLayout.GetPrimary();
            if (mon is not null && s.DotPositions.TryGetValue(mon.Id, out DotPosition? primarySaved))
            {
                edge = primarySaved.Edge;
                offset = primarySaved.Offset;
            }
        }

        if (mon is null)
        {
            return;
        }

        (int left, int top) = ComputePlacement(mon, edge, offset, winW, winH);
        WindowPlacement.Move(_hwnd, left, top);
    }

    /// <summary>
    /// Top-left window position (physical px) that places the dot <see cref="EdgeInsetDip"/>
    /// inside the given edge, at <paramref name="offset"/> (0..1) along it.
    /// </summary>
    private static (int Left, int Top) ComputePlacement(MonitorInfo mon, DotEdge edge, double offset, int winW, int winH)
    {
        PixelRect wa = mon.WorkArea;
        double dotR = DpiHelper.DipsToPixels(DotRadiusDip, mon.Dpi);
        double inset = DpiHelper.DipsToPixels(EdgeInsetDip, mon.Dpi);

        double cx;
        double cy;
        switch (edge)
        {
            case DotEdge.Left:
                cx = wa.Left + inset + dotR;
                cy = Math.Clamp(wa.Top + (offset * wa.Height), wa.Top + dotR, wa.Bottom - dotR);
                break;
            case DotEdge.Top:
                cy = wa.Top + inset + dotR;
                cx = Math.Clamp(wa.Left + (offset * wa.Width), wa.Left + dotR, wa.Right - dotR);
                break;
            case DotEdge.Bottom:
                cy = wa.Bottom - inset - dotR;
                cx = Math.Clamp(wa.Left + (offset * wa.Width), wa.Left + dotR, wa.Right - dotR);
                break;
            default: // Right
                cx = wa.Right - inset - dotR;
                cy = Math.Clamp(wa.Top + (offset * wa.Height), wa.Top + dotR, wa.Bottom - dotR);
                break;
        }

        int left = (int)Math.Round(cx - (winW / 2.0));
        int top = (int)Math.Round(cy - (winH / 2.0));
        return (left, top);
    }

    private void AnimateMoveTo(int left, int top)
    {
        // Respect the Windows "reduce animations" setting.
        if (!SystemParameters.ClientAreaAnimation)
        {
            StopSnapAnimation();
            WindowPlacement.Move(_hwnd, left, top);
            return;
        }

        PixelRect bounds = WindowPlacement.GetBounds(_hwnd);
        _snapFrom = (bounds.Left, bounds.Top);
        _snapTo = (left, top);
        _snapClock = Stopwatch.StartNew();

        if (!_animating)
        {
            _animating = true;
            CompositionTarget.Rendering += OnSnapTick;
        }
    }

    private void OnSnapTick(object? sender, EventArgs e)
    {
        double elapsed = _snapClock?.Elapsed.TotalMilliseconds ?? SnapDuration.TotalMilliseconds;
        double t = Math.Clamp(elapsed / SnapDuration.TotalMilliseconds, 0, 1);
        double eased = EaseOutCubic(t);

        int x = (int)Math.Round(_snapFrom.X + ((_snapTo.X - _snapFrom.X) * eased));
        int y = (int)Math.Round(_snapFrom.Y + ((_snapTo.Y - _snapFrom.Y) * eased));
        WindowPlacement.Move(_hwnd, x, y);

        if (t >= 1.0)
        {
            StopSnapAnimation();
        }
    }

    private void StopSnapAnimation()
    {
        if (_animating)
        {
            CompositionTarget.Rendering -= OnSnapTick;
            _animating = false;
        }

        _snapClock = null;
    }

    private static double EaseOutCubic(double t)
    {
        double inv = 1 - t;
        return 1 - (inv * inv * inv);
    }
}
