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
    private Keystroke(KeystrokeKind kind, KeyChord chord, Rune character, KeyChord? lead = null)
    {
        Kind = kind;
        Chord = chord;
        Character = character;
        Lead = lead;
    }

    public KeystrokeKind Kind { get; }

    /// <summary>The key to press. Only meaningful when <see cref="Kind"/> is <see cref="KeystrokeKind.Key"/>.</summary>
    public KeyChord Chord { get; }

    /// <summary>The character this keystroke produces.</summary>
    public Rune Character { get; }

    /// <summary>
    /// A key pressed just before this keystroke, in the same injection, that produces no character of its own
    /// (for example Esc to close an editor's completion list before Enter).
    /// </summary>
    public KeyChord? Lead { get; }

    public bool IsNewline => Character.Value == '\n';

    public static Keystroke ForKey(KeyChord chord, Rune character) => new(KeystrokeKind.Key, chord, character);

    /// <summary>The same keystroke with <paramref name="lead"/> pressed first.</summary>
    public Keystroke WithLead(KeyChord lead) => new(Kind, Chord, Character, lead);

    public static Keystroke ForUnicode(Rune character) => new(KeystrokeKind.Unicode, default, character);
}
