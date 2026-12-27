using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Halo.Core.Settings;
using Halo.Windows.Interop;
using System.Runtime.InteropServices;

namespace Halo.App;

public sealed class HotkeyPicker : TextBox
{
    public HotkeyPicker()
    {
        IsReadOnly = true;
        Text = "Press a key combination";
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape) return;
        e.Handled = true;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        try { Text = new KeyGestureConverter().ConvertToInvariantString(new KeyGesture(key, Keyboard.Modifiers)); }
        catch (NotSupportedException) { Text = "Include Ctrl or Alt"; }
    }
}

internal sealed class WheelShortcut : IDisposable
{
    private readonly HwndSource _source = new(new HwndSourceParameters("Halo shortcut") { ParentWindow = new IntPtr(-3) });

    public WheelShortcut(SettingsStore store, Action toggle)
    {
        _source.AddHook((nint hwnd, int message, nint id, nint data, ref bool handled) =>
        {
            if (message == 0x312 && id == 1) toggle();
            return 0;
        });
        if (Register(store.Current.Hotkey, out var error)) return;

        var picker = new HotkeyPicker();
        var save = new Button { Content = "Use shortcut", Margin = new Thickness(0,16,0,0) };
        var label = new TextBlock { Text = FailureMessage(error), Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0,0,0,16) };
        var dialog = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent, SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
            Content = new Border { Style = (Style)Application.Current.FindResource("GlassPanel"),
                Child = new StackPanel { Children = { label, picker, save, new Button { Content = "Cancel", IsCancel = true } } } } };
        save.Click += (_, _) =>
        {
            if (!Register(picker.Text, out error)) { label.Text = FailureMessage(error); return; }
            store.Current.Hotkey = picker.Text;
            store.Save();
            dialog.Close();
        };
        dialog.Loaded += (_, _) => picker.Focus();
        dialog.ShowDialog();
    }

    private static string FailureMessage(int error) => error switch
    {
        5 => "Windows denied shortcut registration in this launch environment.",
        1409 => "Shortcut already in use. Choose another.",
        _ => $"Shortcut registration failed (Windows error {error})."
    };

    private bool Register(string text, out int error)
    {
        error = 0;
        try
        {
            if (new KeyGestureConverter().ConvertFromInvariantString(text) is not KeyGesture gesture || gesture.Key == Key.None)
            {
                error = 87;
                return false;
            }
            bool registered = OverlayNative.RegisterHotKey(_source.Handle, 1, (uint)gesture.Modifiers | 0x4000, (uint)KeyInterop.VirtualKeyFromKey(gesture.Key));
            if (!registered) error = Marshal.GetLastWin32Error();
            return registered;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or FormatException)
        {
            error = 87;
            return false;
        }
    }

    public void Dispose()
    {
        OverlayNative.UnregisterHotKey(_source.Handle, 1);
        _source.Dispose();
    }
}
