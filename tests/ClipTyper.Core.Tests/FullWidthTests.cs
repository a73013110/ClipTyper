using ClipTyper.Core.Text;

namespace ClipTyper.Core.Tests;

public class FullWidthTests
{
    private static readonly TextOptions HalfWidth = new() { ConvertFullWidthToHalfWidth = true };

    [Theory]
    [InlineData('（', '(')]
    [InlineData('）', ')')]
    [InlineData('，', ',')]
    [InlineData('：', ':')]
    [InlineData('；', ';')]
    [InlineData('？', '?')]
    [InlineData('！', '!')]
    [InlineData('＃', '#')]
    [InlineData('～', '~')]
    [InlineData('Ａ', 'A')]
    [InlineData('ｚ', 'z')]
    [InlineData('１', '1')]
    [InlineData('、', ',')]
    [InlineData('。', '.')]
    [InlineData('「', '"')]
    [InlineData('』', '"')]
    [InlineData('【', '[')]
    [InlineData('〕', ']')]
    [InlineData('〈', '<')]
    [InlineData('〉', '>')]
    [InlineData('　', ' ')]
    public void Full_width_characters_map_to_half_width(char fullWidth, char halfWidth) =>
        Assert.Equal(halfWidth, FullWidth.ToHalfWidth(fullWidth));

    [Theory]
    [InlineData('a')]
    [InlineData('(')]
    [InlineData('中')]
    [InlineData('案')]
    [InlineData('ㄅ')]
    [InlineData('｟')]
    [InlineData('＀')]
    public void Other_characters_are_unchanged(char c) => Assert.Equal(c, FullWidth.ToHalfWidth(c));

    [Fact]
    public void Full_width_text_is_kept_by_default() =>
        Assert.Equal("要結案的案件（同 SP 的 #FinishCases）", TextNormalizer.Normalize("要結案的案件（同 SP 的 #FinishCases）", new TextOptions()));

    [Fact]
    public void Full_width_punctuation_can_be_typed_as_half_width()
    {
        const string input = "-- 1. 要結案的案件（同 SP 的 #FinishCases），再說、好嗎。\r\nIF OBJECT_ID('tempdb..#FinishCases') IS NOT NULL DROP TABLE #FinishCases;";
        const string expected = "-- 1. 要結案的案件(同 SP 的 #FinishCases),再說,好嗎.\nIF OBJECT_ID('tempdb..#FinishCases') IS NOT NULL DROP TABLE #FinishCases;";
        Assert.Equal(expected, TextNormalizer.Normalize(input, HalfWidth));
    }

    [Fact]
    public void A_full_width_space_counts_as_indentation_and_trailing_whitespace()
    {
        var options = HalfWidth with { StripLeadingIndentation = true, TrimTrailingWhitespace = true };
        Assert.Equal("a\nb", TextNormalizer.Normalize("　　a　\nb", options));
    }
}
