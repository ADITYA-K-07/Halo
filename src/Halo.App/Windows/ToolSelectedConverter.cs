using System;
using System.Globalization;
using System.Windows.Data;
using Halo.App.ViewModels;

namespace Halo.App.Windows;

/// <summary>
/// True when the bound <see cref="WheelTool"/> equals the tool passed as the
/// converter parameter. Used to drive a slot's selected visual from
/// <see cref="WheelViewModel.ActiveTool"/>.
/// </summary>
public sealed class ToolSelectedConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is WheelTool current && parameter is WheelTool slot && current == slot;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
