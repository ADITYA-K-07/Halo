using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Halo.App.ViewModels;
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

    public WheelWindow()
    {
        InitializeComponent();

        // Shrink the whole wheel by Scale and size the window to match.
        Width = BaseWindow * Scale;
        Height = BaseWindow * Scale;
        RootScale.ScaleX = Scale;
        RootScale.ScaleY = Scale;

        _vm = new WheelViewModel();
        _vm.CloseRequested += (_, _) => Close();
        DataContext = _vm;

        BuildSlots();
    }

    /// <summary>The wheel's view model, for later wiring (H-09, H-12).</summary>
    public WheelViewModel ViewModel => _vm;

    /// <summary>Debug only: force a slot's tooltip visible (used by --wheel-shot).</summary>
    public void DebugForceTooltip(string label)
    {
        foreach (var child in Root.Children)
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
        var hwnd = new WindowInteropHelper(this).Handle;
        WindowInterop.MakeNonActivatingToolWindow(hwnd);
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
            Root.Children.Add(button);
        }
    }
}
