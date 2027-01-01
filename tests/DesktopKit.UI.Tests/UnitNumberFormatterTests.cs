using DesktopKit.UI.Controls;

namespace DesktopKit.UI.Tests;

public sealed class UnitNumberFormatterTests
{
    [Theory]
    [InlineData("ms", "15 ms")]
    [InlineData("字", "15 字")]
    [InlineData(null, "15")]
    public void Shows_the_number_with_its_unit(string? unit, string expected) =>
        Assert.Equal(expected, new UnitNumberFormatter(unit).FormatDouble(15));

    [Theory]
    [InlineData("20 ms", 20d)]
    [InlineData("20ms", 20d)]
    [InlineData(" 20 MS ", 20d)]
    [InlineData("20", 20d)]
    [InlineData("ms", null)]
    [InlineData("20 s", null)]
    [InlineData("", null)]
    public void Reads_a_number_with_or_without_its_unit(string text, double? expected) =>
        Assert.Equal(expected, new UnitNumberFormatter("ms").ParseDouble(text));
}
