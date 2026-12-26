using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Halo.Core.Settings;
using Halo.Windows.Interop;

namespace Halo.App.Windows;

/// <summary>
/// The resting floating dot (PRD 2.1). A transparent, topmost, non-activating
/// tool window that shows the concentric-ring dot and fades to a low opacity
/// when the pointer has been away for a while.
///
/// This issue (H-03) covers the look, the idle fade and a temporary position.
/// Dragging and edge snapping are added in H-04, which also writes the position
/// back to settings.
/// </summary>
public partial class DotWindow : Window
{
    // Window/dot geometry; kept in sync with DotWindow.xaml.
    private const double WindowSize = 140;
    private const double DotSize = 60;
    private const double ShadowPadding = (WindowSize - DotSize) / 2; // 40
    private const double EdgeInset = 8;

    private static readonly Duration FadeDuration = new(TimeSpan.FromMilliseconds(150));

    private readonly double _idleOpacity;
    private readonly DispatcherTimer _idleTimer;

    public DotWindow(HaloSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        InitializeComponent();

        _idleOpacity = settings.IdleOpacity;
        _idleTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(settings.IdleDelaySeconds),
        };
        _idleTimer.Tick += OnIdleElapsed;

        Opacity = 1.0;
        MouseEnter += OnDotMouseEnter;
        MouseLeave += OnDotMouseLeave;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        WindowInterop.MakeNonActivatingToolWindow(hwnd);

        PositionAtPrimaryRightEdge();

        // Begin the idle countdown; the dot fades if the pointer stays away.
        _idleTimer.Start();
    }

    /// <summary>
    /// Temporary placement: 8 px inside the right edge of the primary monitor's
    /// work area, vertically centred. H-04 replaces this with the saved,
    /// per-monitor snapped position.
    /// </summary>
    private void PositionAtPrimaryRightEdge()
    {
        Rect workArea = SystemParameters.WorkArea; // DIPs, primary monitor

        // Dot right edge within the window is at ShadowPadding + DotSize.
        Left = workArea.Right - EdgeInset - (ShadowPadding + DotSize);
        Top = workArea.Top + (workArea.Height / 2) - (ShadowPadding + (DotSize / 2));
    }

    private void OnDotMouseEnter(object sender, RoutedEventArgs e)
    {
        _idleTimer.Stop();
        FadeTo(1.0);
    }

    private void OnDotMouseLeave(object sender, RoutedEventArgs e)
    {
        // Stay at full opacity; restart the countdown and fade only if the
        // pointer stays away for the idle delay.
        _idleTimer.Stop();
        _idleTimer.Start();
    }

    private void OnIdleElapsed(object? sender, EventArgs e)
    {
        _idleTimer.Stop();
        FadeTo(_idleOpacity);
    }

    private void FadeTo(double targetOpacity)
    {
        var animation = new DoubleAnimation(targetOpacity, FadeDuration)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        BeginAnimation(OpacityProperty, animation);
    }
}
