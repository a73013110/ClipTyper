namespace ClipTyper.Core.Input;

/// <summary>Modifier keys, used both for key chords produced by a layout and for global hotkeys.</summary>
[Flags]
public enum KeyModifiers : byte
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
    Windows = 8,
}
