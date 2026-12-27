using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Halo.App.Windows;

/// <summary>
/// One wheel slot (PRD 2.2 / 3): a round 90 px button showing an icon, with a
/// tooltip above it on hover or keyboard focus, a hover/focus highlight, and a
/// selected state (white fill, ink icon). The visual is defined by the
/// <see cref="WheelSlotButton"/> style in WheelWindow.xaml.
/// </summary>
public class WheelSlotButton : Button
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(WheelSlotButton));

    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(WheelSlotButton), new PropertyMetadata(string.Empty));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(
        nameof(IconSize), typeof(double), typeof(WheelSlotButton), new PropertyMetadata(42.0));

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(WheelSlotButton), new PropertyMetadata(false));

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Simulated focus for the non-activating wheel. The foreground app keeps
    /// real keyboard focus, so the low-level keyboard hook moves this state.
    /// </summary>
    public static readonly DependencyProperty IsKeyboardNavigatedProperty = DependencyProperty.Register(
        nameof(IsKeyboardNavigated), typeof(bool), typeof(WheelSlotButton), new PropertyMetadata(false));

    public bool IsKeyboardNavigated
    {
        get => (bool)GetValue(IsKeyboardNavigatedProperty);
        set => SetValue(IsKeyboardNavigatedProperty, value);
    }

    /// <summary>Debug only: force the tooltip visible (used by --wheel-shot).</summary>
    public static readonly DependencyProperty ShowTipProperty = DependencyProperty.Register(
        nameof(ShowTip), typeof(bool), typeof(WheelSlotButton), new PropertyMetadata(false));

    public bool ShowTip
    {
        get => (bool)GetValue(ShowTipProperty);
        set => SetValue(ShowTipProperty, value);
    }

    /// <summary>
    /// Centres the tooltip Popup horizontally above the slot. The Popup lives in its
    /// own window (so it is never clipped by the wheel or the screen); the
    /// <see cref="PopupPrimaryAxis.Horizontal"/> hint lets WPF slide it sideways to
    /// stay on the monitor when the slot sits near an edge.
    /// </summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("Tip") is Popup tip)
        {
            tip.CustomPopupPlacementCallback = PlaceTipAbove;
        }
    }

    private static CustomPopupPlacement[] PlaceTipAbove(Size popupSize, Size targetSize, Point offset) =>
        [
            new CustomPopupPlacement(
                new Point((targetSize.Width - popupSize.Width) / 2, -popupSize.Height),
                PopupPrimaryAxis.Horizontal),
        ];
}
