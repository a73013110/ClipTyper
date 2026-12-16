namespace ClipTyper.Core.Text;

/// <summary>Maps full-width characters to their half-width (ASCII) equivalents.</summary>
/// <remarks>
/// Covers the full-width forms of printable ASCII (U+FF01–U+FF5E, e.g. （ ， ： ！ Ａ １), the ideographic space and the
/// common CJK punctuation that has an ASCII counterpart (、 。 「 」 『 』 〔 〕 【 】 〈 〉). Every other character is returned
/// unchanged, so ideographs and other text pass through as they are.
/// </remarks>
public static class FullWidth
{
    private const char FirstForm = (char)0xFF01;
    private const char LastForm = (char)0xFF5E;
    private const int FormOffset = 0xFF01 - '!';

    public static char ToHalfWidth(char c) => c switch
    {
        >= FirstForm and <= LastForm => (char)(c - FormOffset),
        '\u3000' => ' ',
        '、' => ',',
        '。' => '.',
        '「' or '」' or '『' or '』' => '"',
        '〔' or '【' => '[',
        '〕' or '】' => ']',
        '〈' => '<',
        '〉' => '>',
        _ => c,
    };
}
