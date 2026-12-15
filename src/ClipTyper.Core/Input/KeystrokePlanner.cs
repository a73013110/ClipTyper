using System.Text;

namespace ClipTyper.Core.Input;

/// <summary>The keystrokes for a text, or the characters that made it impossible to plan.</summary>
public sealed record KeystrokePlan(IReadOnlyList<Keystroke> Keystrokes, IReadOnlyList<Rune> UnsupportedCharacters)
{
    public bool IsSuccess => UnsupportedCharacters.Count == 0;
}

/// <summary>Turns normalised text into keystrokes. Never emits Ctrl, Alt or Win, so no shortcut can be triggered.</summary>
public static class KeystrokePlanner
{
    /// <summary>Modifiers a key chord may use. AltGr (Ctrl+Alt) chords are excluded on purpose.</summary>
    private const KeyModifiers AllowedModifiers = KeyModifiers.Shift;

    public static KeystrokePlan Create(string text, InputMode mode, IKeyboardLayout layout)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(layout);

        var keystrokes = new List<Keystroke>(text.Length);
        List<Rune>? unsupported = null;

        foreach (var rune in text.EnumerateRunes())
        {
            switch (rune.Value)
            {
                case '\n':
                    keystrokes.Add(Keystroke.ForKey(KeyChord.Enter, rune));
                    continue;
                case '\t':
                    keystrokes.Add(Keystroke.ForKey(KeyChord.Tab, rune));
                    continue;
            }

            if (mode != InputMode.UnicodeOnly && TryMapToKey(rune, layout, out var chord))
            {
                keystrokes.Add(Keystroke.ForKey(chord, rune));
            }
            else if (mode == InputMode.KeyboardOnly)
            {
                unsupported ??= [];
                if (!unsupported.Contains(rune))
                {
                    unsupported.Add(rune);
                }
            }
            else
            {
                keystrokes.Add(Keystroke.ForUnicode(rune));
            }
        }

        return unsupported is null
            ? new KeystrokePlan(keystrokes, [])
            : new KeystrokePlan([], unsupported);
    }

    private static bool TryMapToKey(Rune rune, IKeyboardLayout layout, out KeyChord chord)
    {
        chord = default;
        return rune.IsBmp
            && layout.TryMap((char)rune.Value, out chord)
            && (chord.Modifiers & ~AllowedModifiers) == KeyModifiers.None;
    }
}
