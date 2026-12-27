using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Halo.App.ViewModels;
using Halo.Windows.Display;
using Halo.Windows.Interop;

namespace Halo.App.Windows;

public sealed class TodoPanel;
public sealed class ClipboardPanel;
public sealed class SoundsPanel;
public sealed class WellbeingPanel;

public partial class PanelWindow : Window
{
    private readonly nint _handle;
    public nint PreviousForegroundWindow { get; private set; }
    public PixelRect Bounds => WindowPlacement.GetBounds(_handle);

    /// <summary>The shared Focus view model (H-18), set once by the OverlayController.</summary>
    public FocusViewModel? FocusViewModel { get; set; }

    public PanelWindow()
    {
        InitializeComponent();
        _handle = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(_handle)!.AddHook(HandleMessage);
        PreviewMouseDown += (_, e) =>
        {
            for (var node = e.OriginalSource as DependencyObject; node is System.Windows.Media.Visual; node = System.Windows.Media.VisualTreeHelper.GetParent(node))
            {
                if (node is not TextBox box) continue;
                if (!IsActive)
                {
                    PreviousForegroundWindow = OverlayNative.GetForegroundWindow();
                    Activate();
                }
                box.Focus();
                break;
            }
        };
    }

    private nint HandleMessage(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message == 0x21) // WM_MOUSEACTIVATE
        {
            handled = true;
            return 3; // MA_NOACTIVATE
        }
        return 0;
    }

    public void Present(WheelTool tool, PixelRect wheel)
    {
        DataContext = tool switch
        {
            WheelTool.Focus => (object?)FocusViewModel,
            WheelTool.Todo => new TodoPanel(),
            WheelTool.Clipboard => new ClipboardPanel(),
            WheelTool.Sounds => new SoundsPanel(),
            WheelTool.Wellbeing => new WellbeingPanel(),
            _ => null
        };
        if (IsVisible) return;
        var monitor = MonitorLayout.FromPoint(wheel.CenterX, wheel.CenterY) ?? MonitorLayout.GetPrimary();
        if (monitor is null) return;
        var area = monitor.WorkArea;
        double scale = monitor.Dpi / 96.0;
        Width = Math.Min(426, area.Width / scale);
        Height = Math.Min(511, area.Height / scale);
        int width = (int)Math.Round(Width * scale);
        int height = (int)Math.Round(Height * scale);
        int x = wheel.CenterX - width / 2;
        int y = wheel.CenterY - height / 2;
        if (wheel.Right + width <= area.Right) x = wheel.Right;
        else if (wheel.Left - width >= area.Left) x = wheel.Left - width;
        else if (wheel.Bottom + height <= area.Bottom) y = wheel.Bottom;
        else y = wheel.Top - height;
        x = Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - width));
        y = Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - height));
        WindowPlacement.Move(_handle, x, y);
        Surface.Background = Glass.Capture(x,y,width,height,scale,true);
        PreviousForegroundWindow = 0;
        Show();
    }

    public void Dismiss()
    {
        bool restore = OverlayNative.GetForegroundWindow() == _handle;
        Hide();
        if (restore && PreviousForegroundWindow != 0) OverlayNative.SetForegroundWindow(PreviousForegroundWindow);
    }
}
