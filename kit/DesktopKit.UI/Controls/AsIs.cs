using Microsoft.UI.Xaml.Data;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Passes a value on unchanged, so that a compiled binding (<c>x:Bind</c>) can go both ways between a property of type
/// <see cref="object"/>, such as <see cref="SegmentedControl.SelectedValue"/>, and a typed one, which it refuses without a
/// converter.
/// </summary>
public sealed partial class AsIs : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, string language) => value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, string language) =>
        // An enum can come back as its number when it has been through WinUI.
        targetType is { IsEnum: true } && value is not null && value.GetType() != targetType ? Enum.ToObject(targetType, value) : value;
}
