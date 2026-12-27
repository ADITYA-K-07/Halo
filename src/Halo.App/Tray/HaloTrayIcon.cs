using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;

namespace Halo.App.Tray;

/// <summary>
/// The system-tray icon and its menu (PRD 2.4): Show/Hide dot, Settings (disabled
/// until H-35) and Quit. Owns an <see cref="TaskbarIcon"/> created in code.
/// </summary>
public sealed class HaloTrayIcon : IDisposable
{
    private readonly TaskbarIcon _tray;
    private readonly MenuItem _showHideItem;

    public HaloTrayIcon()
    {
        _showHideItem = new MenuItem { Header = "Hide dot" };
        _showHideItem.Click += (_, _) => ShowHideRequested?.Invoke();

        var settingsItem = new MenuItem { Header = "Settings", IsEnabled = false };

        var quitItem = new MenuItem { Header = "Quit" };
        quitItem.Click += (_, _) => QuitRequested?.Invoke();

        var menu = new ContextMenu();
        menu.Items.Add(_showHideItem);
        menu.Items.Add(settingsItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(quitItem);

        _tray = new TaskbarIcon
        {
            ToolTipText = "Halo",
            ContextMenu = menu,
        };

        var iconUri = new Uri("pack://application:,,,/Assets/halo.ico");
        System.Windows.Resources.StreamResourceInfo? res = Application.GetResourceStream(iconUri);
        if (res is not null)
        {
            _tray.Icon = new System.Drawing.Icon(res.Stream);
        }

        _tray.ForceCreate();
    }

    /// <summary>Raised when the user picks Show/Hide dot.</summary>
    public event Action? ShowHideRequested;

    /// <summary>Raised when the user picks Quit.</summary>
    public event Action? QuitRequested;

    /// <summary>Updates the toggle item to reflect whether the dot is currently shown.</summary>
    public void SetDotVisible(bool visible)
    {
        _showHideItem.Header = visible ? "Hide dot" : "Show dot";
    }

    /// <summary>
    /// Shows a Windows notification from the tray icon (PRD 4.1). Uses the tray
    /// balloon (Shell_NotifyIcon), which needs no AUMID or shortcut and works
    /// unpackaged. The system sound is suppressed so Halo's own chime plays alone.
    /// </summary>
    public void ShowNotification(string title, string message)
    {
        _tray.ShowNotification(title, message, NotificationIcon.Info, sound: false);
    }

    public void Dispose() => _tray.Dispose();
}
