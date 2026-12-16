namespace ClipTyper.Core.Text;

/// <summary>How text is cleaned up before it is typed.</summary>
public sealed record TextOptions
{
    public const int MinTabWidth = 1;
    public const int MaxTabWidth = 16;

    /// <summary>Expand tabs to spaces (to the next tab stop). Useful when the target turns Tab into completion.</summary>
    public bool ConvertTabsToSpaces { get; set; }

    public int TabWidth { get; set; } = 4;

    /// <summary>Drop each line's leading spaces/tabs and let an auto-indenting target editor indent instead.</summary>
    public bool StripLeadingIndentation { get; set; }

    public bool TrimTrailingWhitespace { get; set; }

    /// <summary>Drop trailing blank lines so a console target does not execute the text on the last Enter.</summary>
    public bool TrimTrailingNewlines { get; set; } = true;

    /// <summary>Replace U+00A0 (common in text copied from web pages or Word) with a normal space.</summary>
    public bool ReplaceNonBreakingSpaces { get; set; } = true;

    /// <summary>
    /// Type full-width characters such as （ ， 。 as their half-width equivalents (see <see cref="FullWidth"/>). A remote
    /// session's Chinese input method can hold full-width punctuation in an unfinished composition, out of reach of the
    /// sender; half-width characters pass straight through.
    /// </summary>
    public bool ConvertFullWidthToHalfWidth { get; set; }

    public TextOptions Sanitized() => this with { TabWidth = Math.Clamp(TabWidth, MinTabWidth, MaxTabWidth) };
}
