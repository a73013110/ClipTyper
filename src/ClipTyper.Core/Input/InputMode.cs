namespace ClipTyper.Core.Input;

/// <summary>How text characters are injected. Enter and Tab are always real key presses.</summary>
public enum InputMode
{
    /// <summary>
    /// Every text character is sent as the character itself (a Unicode packet). The target receives exactly that
    /// character: no keyboard layout, Shift state or input method is involved, so nothing can turn "#" into "3"
    /// or reorder the text, and Remote Desktop forwards it unchanged.
    /// </summary>
    Unicode,

    /// <summary>
    /// Every text character is pressed on the keyboard layout as a scan code, with Shift where needed. Only for
    /// targets that ignore Unicode packets (such as virtual machine consoles); text containing a character the
    /// layout cannot type is rejected up front.
    /// </summary>
    Keyboard,
}
