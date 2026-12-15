namespace ClipTyper.Core.Input;

/// <summary>How characters are injected.</summary>
public enum InputMode
{
    /// <summary>
    /// Characters available on the keyboard layout (with at most Shift) are typed as scan codes, the most
    /// reliable path through Remote Desktop; everything else falls back to Unicode packets.
    /// </summary>
    Auto,

    /// <summary>Only scan codes. Text containing a character the layout cannot type is rejected up front.</summary>
    KeyboardOnly,

    /// <summary>Every character except Enter and Tab is sent as a Unicode packet.</summary>
    UnicodeOnly,
}
