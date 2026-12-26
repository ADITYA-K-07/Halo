using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;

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

    public void Dispose() => _tray.Dispose();
}
