using System.Text;

namespace ClipTyper.Core.Input;

public enum KeystrokeKind : byte
{
    /// <summary>Typed as a physical key (scan code), optionally with Shift.</summary>
    Key,

    /// <summary>Typed as a Unicode packet (KEYEVENTF_UNICODE); independent of keyboard layout.</summary>
    Unicode,
}

/// <summary>One character of the text, resolved to the way it will be injected.</summary>
public readonly record struct Keystroke
{
    private Keystroke(KeystrokeKind kind, KeyChord chord, Rune character)
    {
        Kind = kind;
        Chord = chord;
        Character = character;
    }

    public KeystrokeKind Kind { get; }

    /// <summary>The key to press. Only meaningful when <see cref="Kind"/> is <see cref="KeystrokeKind.Key"/>.</summary>
    public KeyChord Chord { get; }

    /// <summary>The character this keystroke produces.</summary>
    public Rune Character { get; }

    public bool IsNewline => Character.Value == '\n';

    public static Keystroke ForKey(KeyChord chord, Rune character) => new(KeystrokeKind.Key, chord, character);

    public static Keystroke ForUnicode(Rune character) => new(KeystrokeKind.Unicode, default, character);
}
