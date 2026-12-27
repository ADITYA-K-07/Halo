using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Halo.App.ViewModels;
using Halo.Windows.Display;
using Halo.Windows.Dpi;
using Halo.Windows.Interop;

namespace Halo.App.Windows;

/// <summary>
/// The wheel (PRD 2.2 / 3): a transparent, topmost, non-activating tool window
/// with a 390 px round plate and eight 90 px slots at radius 137 from the centre,
/// placed clockwise from the top (Focus, To-do, Clipboard, Sounds, Wellbeing,
/// then three shortcut slots), with a bare ✕ at the centre.
///
/// H-08 is the static layout, tooltips and selection visual only. Opening from the
/// dot, the open/close animation, input hooks, the hotkey, the panel and the glass
/// background come in H-09..H-13.
/// </summary>
public partial class WheelWindow : Window
{
    // The wheel is built at the PRD 3 base sizes and shrunk by a single Scale
    // (owner asked for a smaller wheel). Change Scale to resize the whole wheel.
    private const double Scale = 0.65;
    private const double BaseWindow = 480;  // base window / canvas size

    private const double Center = 240;      // half of the base canvas
    private const double Radius = 137;       // wheel centre -> slot centre (base)
    private const double SlotSize = 90;      // slot diameter (base)
    private const double SlotHalf = SlotSize / 2;
    private const double IconTool = 42;      // tool-slot icon size (base)
    private const double IconShortcut = 34;  // "+" shortcut-slot icon size (base)

    // Plate inset within the window (base units), used to keep the whole plate on
    // screen: (window - plate) / 2.
    private const double PlateMargin = (BaseWindow - 390) / 2.0;   // 45

    // The resting dot is 60 DIP. The wheel's content is drawn in base units then
    // scaled by Scale, so a base size of 60/Scale renders at 60 DIP: the morph dot
    // then matches the real dot exactly and the swap at open/close is seamless.
    private const double DotDip = 60;
    private const double MorphDotBase = DotDip / Scale;

    private static readonly Duration OpenDuration = new(TimeSpan.FromMilliseconds(200));

    // Clockwise from the top. IsShortcut slots are the three "+" slots (H-33).
    private static readonly (string Label, string IconKey, WheelTool Tool, bool IsShortcut)[] SlotDefs =
    {
        ("Focus", "IconFocus", WheelTool.Focus, false),
        ("To-do", "IconTodo", WheelTool.Todo, false),
        ("Clipboard", "IconClipboard", WheelTool.Clipboard, false),
        ("Sounds", "IconSounds", WheelTool.Sounds, false),
        ("Wellbeing", "IconWellbeing", WheelTool.Wellbeing, false),
        ("Add shortcut", "IconPlus", WheelTool.None, true),
        ("Add shortcut", "IconPlus", WheelTool.None, true),
        ("Add shortcut", "IconPlus", WheelTool.None, true),
    };

    private readonly WheelViewModel _vm;
    private readonly ToolSelectedConverter _toolSelected = new();
    private readonly List<WheelSlotButton> _slots = [];

    private IntPtr _hwnd;
    private int _keyboardSlot = -1;

    // Where the real dot sits relative to the wheel centre, in base canvas units.
    // The plate grows from here and the morph dot slides to/from here.
    private double _offsetBaseX;
    private double _offsetBaseY;

    public WheelWindow()
    {
        InitializeComponent();

        // Shrink the whole wheel by Scale and size the window to match.
        Width = BaseWindow * Scale;
        Height = BaseWindow * Scale;
        RootScale.ScaleX = Scale;
        RootScale.ScaleY = Scale;

        _vm = new WheelViewModel();
        // Closing is owned by the OverlayController (H-09): surface the intent as an
        // event rather than closing the window, which is kept created and hidden.
        _vm.CloseRequested += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        DataContext = _vm;

        LayoutMorphDot();
        BuildSlots();
    }

    /// <summary>The wheel's view model, for later wiring (H-09, H-12).</summary>
    public WheelViewModel ViewModel => _vm;

    /// <summary>
    /// Raised when the wheel should close: the centre ✕ today, plus Esc and an
    /// outside click (H-10) and the hotkey (H-11) later. The OverlayController
    /// handles it (the window stays created and hidden between opens).
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>The window rectangle in physical screen pixels.</summary>
    public PixelRect GetScreenBounds() => WindowPlacement.GetBounds(_hwnd);

    /// <summary>
    /// Moves the simulated keyboard focus clockwise or anticlockwise. The wheel
    /// remains non-activating, so the foreground application keeps real focus.
    /// </summary>
    public void MoveKeyboardFocus(int direction)
    {
        if (_slots.Count == 0 || direction == 0)
        {
            return;
        }

        int next = _keyboardSlot < 0
            ? (direction > 0 ? 0 : _slots.Count - 1)
            : (_keyboardSlot + Math.Sign(direction) + _slots.Count) % _slots.Count;

        SetKeyboardSlot(next);
    }

    /// <summary>Invokes the slot currently selected by keyboard navigation.</summary>
    public void ActivateKeyboardFocusedSlot()
    {
        if (_keyboardSlot >= 0 && _keyboardSlot < _slots.Count)
        {
            var slot = _slots[_keyboardSlot];
            if (slot.Command?.CanExecute(slot.CommandParameter) == true)
                slot.Command.Execute(slot.CommandParameter);
        }
    }

    public void ClearKeyboardFocus() => SetKeyboardSlot(-1);

    /// <summary>Debug only: force a slot's tooltip visible (used by --wheel-shot).</summary>
    public void DebugForceTooltip(string label)
    {
        foreach (var child in GrowLayer.Children)
        {
            if (child is WheelSlotButton slot && slot.Label == label)
            {
                slot.ShowTip = true;
                return;
            }
        }
    }

    /// <summary>
    /// Debug helper: composite the wheel over navy and save it as a PNG, so the
    /// layout can be verified without a screen capture. Call after layout.
    /// </summary>
    public void RenderToPng(string path)
    {
        var size = (int)Math.Ceiling(BaseWindow * Scale);
        var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            // Split backdrop (white left, dark right) to check the plate reads on
            // both light and dark backgrounds.
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, size / 2.0, size));
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)), null,
                new Rect(size / 2.0, 0, size / 2.0, size));
            dc.DrawRectangle(new VisualBrush(Root) { Stretch = Stretch.Uniform }, null,
                new Rect(0, 0, size, size));
        }

        rtb.Render(dv);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        encoder.Save(fs);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Never take keyboard focus from the app underneath (PRD 2.2 / 7).
        _hwnd = new WindowInteropHelper(this).Handle;
        WindowInterop.MakeNonActivatingToolWindow(_hwnd);
    }

    private void BuildSlots()
    {
        var shortcutIndex = 0;

        for (var i = 0; i < SlotDefs.Length; i++)
        {
            var (label, iconKey, tool, isShortcut) = SlotDefs[i];
            var angle = i * 45 * Math.PI / 180.0;   // 45° steps clockwise from top

            var button = new WheelSlotButton
            {
                Icon = (Geometry)FindResource(iconKey),
                Label = label,
                Width = SlotSize,
                Height = SlotSize,
                IconSize = isShortcut ? IconShortcut : IconTool,
            };

            if (isShortcut)
            {
                shortcutIndex++;
                AutomationProperties.SetName(button, $"Add shortcut {shortcutIndex}");
                button.Command = _vm.AddShortcutCommand;
                button.CommandParameter = shortcutIndex;
            }
            else
            {
                AutomationProperties.SetName(button, label);
                button.Command = _vm.SelectToolCommand;
                button.CommandParameter = tool;

                // Selected visual follows ActiveTool == this slot's tool.
                button.SetBinding(WheelSlotButton.IsSelectedProperty, new Binding(nameof(WheelViewModel.ActiveTool))
                {
                    Source = _vm,
                    Converter = _toolSelected,
                    ConverterParameter = tool,
                });
            }

            // Slot centre at (Center + R·sinθ, Center − R·cosθ); offset by half the
            // slot to get the top-left for the Canvas.
            Canvas.SetLeft(button, Center + Radius * Math.Sin(angle) - SlotHalf);
            Canvas.SetTop(button, Center - Radius * Math.Cos(angle) - SlotHalf);
            _slots.Add(button);
            GrowLayer.Children.Add(button);
        }
    }

    private void SetKeyboardSlot(int index)
    {
        if (_keyboardSlot >= 0 && _keyboardSlot < _slots.Count)
        {
            _slots[_keyboardSlot].IsKeyboardNavigated = false;
        }

        _keyboardSlot = index;
        if (_keyboardSlot >= 0 && _keyboardSlot < _slots.Count)
        {
            _slots[_keyboardSlot].IsKeyboardNavigated = true;
        }
    }

    // --- Open / close animation (H-09) ---

    /// <summary>
    /// Positions and shows the wheel for a dot whose centre is at
    /// (<paramref name="dotCx"/>, <paramref name="dotCy"/>) in physical pixels, then
    /// plays the open animation: the plate grows from the dot and the dot slides to
    /// the centre and turns into the ✕. Every open starts with no selected slot.
    /// </summary>
    public void ShowFromDot(int dotCx, int dotCy)
    {
        PositionForDot(dotCx, dotCy);
        _vm.ActiveTool = WheelTool.None;
        ClearKeyboardFocus();

        if (SystemParameters.ClientAreaAnimation)
        {
            SetOpenStartState();
            Show();
            PlayOpen();
        }
        else
        {
            // "Reduce animations" is on: jump straight to the open end state.
            ClearAnimations();
            SetOpenEndState();
            Show();
        }
    }

    /// <summary>
    /// Plays the close animation (the ✕ turns back into the dot and slides to its
    /// edge), then hides the wheel and calls <paramref name="onComplete"/>. The
    /// window is hidden, not closed, so the next open is instant.
    /// </summary>
    public void HideToDot(Action onComplete)
    {
        ArgumentNullException.ThrowIfNull(onComplete);

        if (!SystemParameters.ClientAreaAnimation)
        {
            ClearAnimations();
            SetCloseEndState();
            Hide();
            onComplete();
            return;
        }

        SetCloseStartState();
        PlayClose(onComplete);
    }

    /// <summary>
    /// Places the wheel window centred on the dot, then shifts it inward so the
    /// whole plate is within the dot monitor's work area, and records where the dot
    /// sits relative to the wheel centre (for the animation).
    /// </summary>
    private void PositionForDot(int dotCx, int dotCy)
    {
        MonitorInfo? mon = MonitorLayout.FromPoint(dotCx, dotCy) ?? MonitorLayout.GetPrimary();
        double dpi = mon?.Dpi ?? DpiHelper.DefaultDpi;
        double scalePx = Scale * (dpi / DpiHelper.DefaultDpi);   // base unit -> physical px

        int winW = (int)Math.Round(BaseWindow * scalePx);
        int winH = winW;

        // Centre the window on the dot, then shift inward to fit the plate.
        int left = dotCx - (winW / 2);
        int top = dotCy - (winH / 2);

        if (mon is not null)
        {
            PixelRect wa = mon.WorkArea;
            double marginPx = PlateMargin * scalePx;
            double plateLeft = left + marginPx;
            double plateTop = top + marginPx;
            double plateRight = left + winW - marginPx;
            double plateBottom = top + winH - marginPx;

            if (plateLeft < wa.Left)
            {
                left += (int)Math.Ceiling(wa.Left - plateLeft);
            }
            else if (plateRight > wa.Right)
            {
                left -= (int)Math.Ceiling(plateRight - wa.Right);
            }

            if (plateTop < wa.Top)
            {
                top += (int)Math.Ceiling(wa.Top - plateTop);
            }
            else if (plateBottom > wa.Bottom)
            {
                top -= (int)Math.Ceiling(plateBottom - wa.Bottom);
            }
        }

        WindowPlacement.Move(_hwnd, left, top);
        int inset = (int)Math.Round(PlateMargin * scalePx);
        Plate.Fill = Glass.Capture(left + inset, top + inset, winW - 2 * inset, winW - 2 * inset, dpi / 96, false);

        int wheelCx = left + (winW / 2);
        int wheelCy = top + (winH / 2);
        _offsetBaseX = (dotCx - wheelCx) / scalePx;
        _offsetBaseY = (dotCy - wheelCy) / scalePx;
    }

    /// <summary>Sizes and centres the morph dot's rings in the base canvas.</summary>
    private void LayoutMorphDot()
    {
        MorphDot.Width = MorphDotBase;
        MorphDot.Height = MorphDotBase;
        Canvas.SetLeft(MorphDot, Center - (MorphDotBase / 2));
        Canvas.SetTop(MorphDot, Center - (MorphDotBase / 2));

        // Inner rings as fractions of the outer radius: 0.75, 0.65, 0.50.
        MorphRing2.Width = MorphRing2.Height = MorphDotBase * 0.75;
        MorphRing3.Width = MorphRing3.Height = MorphDotBase * 0.65;
        MorphRing4.Width = MorphRing4.Height = MorphDotBase * 0.50;
    }

    private void SetOpenStartState()
    {
        ClearAnimations();
        GrowScale.CenterX = Center + _offsetBaseX;
        GrowScale.CenterY = Center + _offsetBaseY;
        GrowScale.ScaleX = 0;
        GrowScale.ScaleY = 0;
        CloseButton.Opacity = 0;
        MorphTranslate.X = _offsetBaseX;
        MorphTranslate.Y = _offsetBaseY;
        MorphDot.Opacity = 1;
        MorphDot.Visibility = Visibility.Visible;
    }

    private void SetOpenEndState()
    {
        GrowScale.ScaleX = 1;
        GrowScale.ScaleY = 1;
        CloseButton.Opacity = 1;
        MorphTranslate.X = 0;
        MorphTranslate.Y = 0;
        MorphDot.Opacity = 0;
        MorphDot.Visibility = Visibility.Collapsed;
    }

    private void SetCloseStartState()
    {
        ClearAnimations();
        GrowScale.CenterX = Center + _offsetBaseX;
        GrowScale.CenterY = Center + _offsetBaseY;
        GrowScale.ScaleX = 1;
        GrowScale.ScaleY = 1;
        CloseButton.Opacity = 1;
        MorphTranslate.X = 0;
        MorphTranslate.Y = 0;
        MorphDot.Opacity = 0;
        MorphDot.Visibility = Visibility.Visible;
    }

    private void SetCloseEndState()
    {
        GrowScale.ScaleX = 0;
        GrowScale.ScaleY = 0;
        CloseButton.Opacity = 0;
        MorphTranslate.X = _offsetBaseX;
        MorphTranslate.Y = _offsetBaseY;
        MorphDot.Opacity = 1;
        MorphDot.Visibility = Visibility.Collapsed;
    }

    private void PlayOpen()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fast = new Duration(TimeSpan.FromMilliseconds(130));

        GrowScale.BeginAnimation(ScaleTransform.ScaleXProperty, Tween(0, 1, OpenDuration, ease));
        var grow = Tween(0, 1, OpenDuration, ease);
        grow.Completed += (_, _) => MorphDot.Visibility = Visibility.Collapsed;
        GrowScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);

        MorphTranslate.BeginAnimation(TranslateTransform.XProperty, Tween(_offsetBaseX, 0, OpenDuration, ease));
        MorphTranslate.BeginAnimation(TranslateTransform.YProperty, Tween(_offsetBaseY, 0, OpenDuration, ease));

        // The dot fades out a touch faster than the ✕ fades in, for a clean swap.
        MorphDot.BeginAnimation(OpacityProperty, Tween(1, 0, fast, ease));
        CloseButton.BeginAnimation(OpacityProperty,
            Tween(0, 1, OpenDuration, ease, TimeSpan.FromMilliseconds(60)));
    }

    private void PlayClose(Action onComplete)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };

        GrowScale.BeginAnimation(ScaleTransform.ScaleXProperty, Tween(1, 0, OpenDuration, ease));
        var grow = Tween(1, 0, OpenDuration, ease);
        grow.Completed += (_, _) =>
        {
            MorphDot.Visibility = Visibility.Collapsed;
            Hide();
            onComplete();
        };
        GrowScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);

        MorphTranslate.BeginAnimation(TranslateTransform.XProperty, Tween(0, _offsetBaseX, OpenDuration, ease));
        MorphTranslate.BeginAnimation(TranslateTransform.YProperty, Tween(0, _offsetBaseY, OpenDuration, ease));

        MorphDot.BeginAnimation(OpacityProperty,
            Tween(0, 1, OpenDuration, ease, TimeSpan.FromMilliseconds(40)));
        CloseButton.BeginAnimation(OpacityProperty, Tween(1, 0, new Duration(TimeSpan.FromMilliseconds(120)), ease));
    }

    /// <summary>
    /// Stops the held animations and restores plain property values, so the next
    /// phase can set a fresh start state (a held animation would otherwise mask it).
    /// </summary>
    private void ClearAnimations()
    {
        GrowScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        GrowScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        MorphTranslate.BeginAnimation(TranslateTransform.XProperty, null);
        MorphTranslate.BeginAnimation(TranslateTransform.YProperty, null);
        MorphDot.BeginAnimation(OpacityProperty, null);
        CloseButton.BeginAnimation(OpacityProperty, null);
    }

    private static DoubleAnimation Tween(double from, double to, Duration duration,
        IEasingFunction ease, TimeSpan? beginTime = null)
    {
        var a = new DoubleAnimation(from, to, duration) { FillBehavior = FillBehavior.HoldEnd, EasingFunction = ease };
        if (beginTime is not null)
        {
            a.BeginTime = beginTime;
        }

        return a;
    }
}
