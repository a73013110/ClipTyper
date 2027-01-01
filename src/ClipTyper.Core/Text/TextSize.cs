namespace ClipTyper.Core.Text;

/// <summary>
/// How long a text is to a person: a line break is one character however it is written, as CRLF from the clipboard or as
/// CR from a WinUI text box, which keeps no other kind.
/// </summary>
public static class TextSize
{
    public static int Characters(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length - text.AsSpan().Count("\r\n");
    }

    /// <summary>The lines of the text; one for a text without line breaks, none for no text.</summary>
    public static int Lines(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return 0;
        }

        var span = text.AsSpan();
        return span.Count('\r') + span.Count('\n') - span.Count("\r\n") + 1;
    }
}
