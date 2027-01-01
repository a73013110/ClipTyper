using System.Collections.Concurrent;
using Microsoft.UI.Xaml.Data;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Passes a value on unchanged, so that a compiled binding (<c>x:Bind</c>) can go both ways between a property of type
/// <see cref="object"/>, such as <see cref="SegmentedControl.SelectedValue"/>, and a typed one, which it refuses without a
/// converter.
/// </summary>
/// <remarks>
/// A value such as an enum arrives in a new box each time, which a property of type <see cref="object"/> would take for a
/// change and pass back to the source, which raises its change again, and so on without end. So each value comes in one box.
/// </remarks>
public sealed partial class AsIs : IValueConverter
{
    private static readonly ConcurrentDictionary<object, object> Boxes = new();

    public object? Convert(object? value, Type targetType, object? parameter, string language) =>
        value is not null && value.GetType().IsValueType ? Boxes.GetOrAdd(value, value) : value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, string language) =>
        // An enum can come back as its number when it has been through WinUI.
        targetType is { IsEnum: true } && value is not null && value.GetType() != targetType ? Enum.ToObject(targetType, value) : value;
}
