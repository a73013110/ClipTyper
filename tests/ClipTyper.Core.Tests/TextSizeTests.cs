using ClipTyper.Core.Text;

namespace ClipTyper.Core.Tests;

public sealed class TextSizeTests
{
    [Theory]
    [InlineData("", 0, 0)]
    [InlineData("abc", 3, 1)]
    [InlineData("a\nb", 3, 2)]
    [InlineData("a\r\nb", 3, 2)]
    [InlineData("a\rb\rc", 5, 3)]
    [InlineData("a\r\n\r\n", 3, 3)]
    public void A_line_break_counts_once_however_it_is_written(string text, int characters, int lines)
    {
        Assert.Equal(characters, TextSize.Characters(text));
        Assert.Equal(lines, TextSize.Lines(text));
    }
}
