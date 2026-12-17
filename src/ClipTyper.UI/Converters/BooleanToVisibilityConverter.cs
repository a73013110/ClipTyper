using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ClipTyper.UI.Converters;

/// <summary>Shows an element when a boolean is <see langword="true"/> (or <see langword="false"/> with <see cref="Invert"/>).</summary>
public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true != Invert ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
