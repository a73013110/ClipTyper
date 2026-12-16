using System.Text;

namespace ClipTyper.Core.Text;

/// <summary>Turns arbitrary clipboard text into the exact character sequence that will be typed.</summary>
/// <remarks>
/// Output guarantees: line breaks are a single <c>'\n'</c> (CRLF, CR, NEL, U+2028 and U+2029 are all one line break),
/// and no control character other than <c>'\n'</c> and <c>'\t'</c> remains, so nothing invisible reaches the target.
/// Full-width characters are folded first when asked, so a full-width space counts as whitespace.
/// </remarks>
public static class TextNormalizer
{
    private const char NoBreakSpace = (char)0x00A0;
    private const char ByteOrderMark = (char)0xFEFF;
    private const char NextLine = (char)0x0085;
    private const char LineSeparator = (char)0x2028;
    private const char ParagraphSeparator = (char)0x2029;

    public static string Normalize(string text, TextOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);
        options = options.Sanitized();

        var builder = new StringBuilder(text.Length);
        var lineStart = 0;
        var inIndentation = true;

        var halfWidth = options.ConvertFullWidthToHalfWidth;

        for (var i = 0; i < text.Length; i++)
        {
            var c = halfWidth ? FullWidth.ToHalfWidth(text[i]) : text[i];
            switch (c)
            {
                case '\r' or '\n' or NextLine or LineSeparator or ParagraphSeparator:
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    EndLine(builder, lineStart, options);
                    builder.Append('\n');
                    lineStart = builder.Length;
                    inIndentation = true;
                    continue;

                case ' ' or '\t' or NoBreakSpace:
                    if (inIndentation && options.StripLeadingIndentation)
                    {
                        continue;
                    }

                    if (c == '\t' && options.ConvertTabsToSpaces)
                    {
                        var column = builder.Length - lineStart;
                        builder.Append(' ', options.TabWidth - (column % options.TabWidth));
                    }
                    else
                    {
                        builder.Append(c == NoBreakSpace && options.ReplaceNonBreakingSpaces ? ' ' : c);
                    }

                    continue;

                case ByteOrderMark:
                    continue;
            }

            if (char.IsControl(c))
            {
                continue;
            }

            inIndentation = false;
            builder.Append(c);
        }

        EndLine(builder, lineStart, options);

        if (options.TrimTrailingNewlines)
        {
            TrimTrailingBlankLines(builder);
        }

        return builder.ToString();
    }

    private static void EndLine(StringBuilder builder, int lineStart, TextOptions options)
    {
        if (!options.TrimTrailingWhitespace)
        {
            return;
        }

        var end = builder.Length;
        while (end > lineStart && IsBlank(builder[end - 1]))
        {
            end--;
        }

        builder.Length = end;
    }

    /// <summary>Removes trailing line breaks together with any whitespace-only lines after the last content.</summary>
    private static void TrimTrailingBlankLines(StringBuilder builder)
    {
        var end = builder.Length;
        var cut = end;
        while (end > 0)
        {
            var c = builder[end - 1];
            if (c == '\n')
            {
                cut = end - 1;
            }
            else if (!IsBlank(c))
            {
                break;
            }

            end--;
        }

        builder.Length = end == 0 ? 0 : cut;
    }

    private static bool IsBlank(char c) => c is ' ' or '\t' or NoBreakSpace;
}
