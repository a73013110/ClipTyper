using ClipTyper.Core.Text;

namespace ClipTyper.Core.Tests;

public class TextNormalizerTests
{
    private static readonly TextOptions Exact = new() { TrimTrailingNewlines = false, ReplaceNonBreakingSpaces = false };

    [Theory]
    [InlineData("a\r\nb", "a\nb")]
    [InlineData("a\rb", "a\nb")]
    [InlineData("a\nb", "a\nb")]
    [InlineData("a\r\n\r\nb", "a\n\nb")]
    [InlineData("a\n\rb", "a\n\nb")]
    public void Line_breaks_become_a_single_newline(string input, string expected) =>
        Assert.Equal(expected, TextNormalizer.Normalize(input, Exact));

    [Fact]
    public void Unicode_line_separators_become_newlines()
    {
        var input = $"a{(char)0x2028}b{(char)0x2029}c{(char)0x0085}d";
        Assert.Equal("a\nb\nc\nd", TextNormalizer.Normalize(input, Exact));
    }

    [Fact]
    public void Control_characters_and_byte_order_marks_are_removed()
    {
        var input = $"{(char)0xFEFF}SE\0LE{(char)0x7}CT\f 1{(char)0x7F}";
        Assert.Equal("SELECT 1", TextNormalizer.Normalize(input, Exact));
    }

    [Fact]
    public void Tabs_are_kept_by_default() =>
        Assert.Equal("a\tb", TextNormalizer.Normalize("a\tb", new TextOptions()));

    [Theory]
    [InlineData("\tx", "    x")]
    [InlineData("ab\tx", "ab  x")]
    [InlineData("abcd\tx", "abcd    x")]
    [InlineData("a\n\tx", "a\n    x")]
    public void Tabs_expand_to_the_next_tab_stop(string input, string expected) =>
        Assert.Equal(expected, TextNormalizer.Normalize(input, new TextOptions { ConvertTabsToSpaces = true, TabWidth = 4 }));

    [Fact]
    public void Leading_indentation_can_be_stripped()
    {
        var options = new TextOptions { StripLeadingIndentation = true };
        Assert.Equal("SELECT\na,\nb  c", TextNormalizer.Normalize("SELECT\n    a,\n\t\tb  c", options));
    }

    [Fact]
    public void Trailing_whitespace_can_be_trimmed()
    {
        var options = new TextOptions { TrimTrailingWhitespace = true, TrimTrailingNewlines = false };
        Assert.Equal("a\nb\n", TextNormalizer.Normalize("a  \t\nb \n", options));
    }

    [Theory]
    [InlineData("SELECT 1\n", "SELECT 1")]
    [InlineData("SELECT 1\r\n\r\n  \n\t", "SELECT 1")]
    [InlineData("SELECT 1  ", "SELECT 1  ")]
    [InlineData("\n\n", "")]
    [InlineData("a\n\nb", "a\n\nb")]
    public void Trailing_blank_lines_are_removed_by_default(string input, string expected) =>
        Assert.Equal(expected, TextNormalizer.Normalize(input, new TextOptions()));

    [Fact]
    public void Non_breaking_spaces_become_spaces_by_default()
    {
        var input = $"SELECT{(char)0xA0}1";
        Assert.Equal("SELECT 1", TextNormalizer.Normalize(input, new TextOptions()));
        Assert.Equal(input, TextNormalizer.Normalize(input, Exact));
    }

    [Fact]
    public void Surrogate_pairs_and_cjk_are_preserved()
    {
        var input = "查詢 " + char.ConvertFromUtf32(0x1F600);
        Assert.Equal(input, TextNormalizer.Normalize(input, Exact));
    }

    [Fact]
    public void Tab_width_is_clamped()
    {
        var options = new TextOptions { ConvertTabsToSpaces = true, TabWidth = 0 };
        Assert.Equal(" x", TextNormalizer.Normalize("\tx", options));
    }
}
