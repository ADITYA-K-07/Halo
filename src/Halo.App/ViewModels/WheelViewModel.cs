using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Halo.App.ViewModels;

/// <summary>The five tools on the wheel, plus None for "nothing selected".</summary>
public enum WheelTool
{
    None,
    Focus,
    Todo,
    Clipboard,
    Sounds,
    Wellbeing,
}

/// <summary>
/// View model for the wheel (PRD 2.2). Holds the selected tool and the commands
/// each slot raises. In H-08 selecting a tool only updates <see cref="ActiveTool"/>
/// (which drives the selected-slot visual); opening a panel is H-12, and the
/// shortcut slots are filled in H-33. Closing is surfaced as an event so the view
/// (and later the OverlayController, H-09) decides what "close" means.
/// </summary>
public partial class WheelViewModel : ObservableObject
{
    [ObservableProperty]
    private WheelTool _activeTool = WheelTool.None;

    /// <summary>Raised when the centre ✕ is clicked.</summary>
    public event EventHandler? CloseRequested;

    [RelayCommand]
    private void SelectTool(WheelTool tool) => ActiveTool = tool;

    [RelayCommand]
    private void AddShortcut(int slot)
    {
        // Placeholder: the shortcut picker is H-33. The slot (1..3) is passed so
        // that issue can act on the right slot.
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);
}
