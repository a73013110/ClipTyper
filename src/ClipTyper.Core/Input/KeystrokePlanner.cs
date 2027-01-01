using System.Text;
using DesktopKit.Core.Input;

namespace ClipTyper.Core.Input;

/// <summary>The keystrokes for a text, or the characters that made it impossible to plan.</summary>
public sealed record KeystrokePlan(IReadOnlyList<Keystroke> Keystrokes, IReadOnlyList<Rune> UnsupportedCharacters)
{
    public bool IsSuccess => UnsupportedCharacters.Count == 0;
}

/// <summary>
/// Turns normalised text into keystrokes. Line breaks and tabs are the Enter and Tab keys; every other character
/// is sent as itself (<see cref="InputMode.Unicode"/>) or pressed on the layout (<see cref="InputMode.Keyboard"/>).
/// Never emits Ctrl, Alt or Win, so no shortcut can be triggered.
/// </summary>
/// <remarks>
/// Code editors (SQL Server Management Studio, Visual Studio, VS Code) take Enter and Tab to accept an open
/// completion list instead of breaking the line or indenting. With <paramref name="closeCompletionLists"/>, Esc is
/// pressed just before each Enter and Tab, which closes such a list and does nothing in an editor that has none.
/// </remarks>
public static class KeystrokePlanner
{
    /// <summary>Modifiers a key chord may use. AltGr (Ctrl+Alt) chords are excluded on purpose.</summary>
    private const KeyModifiers AllowedModifiers = KeyModifiers.Shift;

    public static KeystrokePlan Create(string text, InputMode mode, IKeyboardLayout layout, bool closeCompletionLists = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(layout);

        var keystrokes = new List<Keystroke>(text.Length);
        List<Rune>? unsupported = null;
        var enter = Keystroke.ForKey(KeyChord.Enter, new Rune('\n'));
        var tab = Keystroke.ForKey(KeyChord.Tab, new Rune('\t'));
        if (closeCompletionLists)
        {
            enter = enter.WithLead(KeyChord.Escape);
            tab = tab.WithLead(KeyChord.Escape);
        }

        foreach (var rune in text.EnumerateRunes())
        {
            switch (rune.Value)
            {
                case '\n':
                    keystrokes.Add(enter);
                    continue;
                case '\t':
                    keystrokes.Add(tab);
                    continue;
            }

            if (mode != InputMode.Keyboard)
            {
                keystrokes.Add(Keystroke.ForUnicode(rune));
            }
            else if (TryMapToKey(rune, layout, out var chord))
            {
                keystrokes.Add(Keystroke.ForKey(chord, rune));
            }
            else
            {
                unsupported ??= [];
                if (!unsupported.Contains(rune))
                {
                    unsupported.Add(rune);
                }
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
