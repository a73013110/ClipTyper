using System.Globalization;
using System.Windows;
using ClipTyper.UI.Converters;

namespace ClipTyper.UI.Tests;

public sealed class BooleanToVisibilityConverterTests
{
    [Theory]
    [InlineData(true, false, Visibility.Visible)]
    [InlineData(false, false, Visibility.Collapsed)]
    [InlineData(true, true, Visibility.Collapsed)]
    [InlineData(false, true, Visibility.Visible)]
    public void Converts_by_the_value_and_the_invert_flag(bool value, bool invert, Visibility expected) =>
        Assert.Equal(expected, new BooleanToVisibilityConverter { Invert = invert }.Convert(value, typeof(Visibility), null, CultureInfo.InvariantCulture));

    [Fact]
    public void Is_one_way() =>
        Assert.Throws<NotSupportedException>(() => new BooleanToVisibilityConverter().ConvertBack(Visibility.Visible, typeof(bool), null, CultureInfo.InvariantCulture));
}
