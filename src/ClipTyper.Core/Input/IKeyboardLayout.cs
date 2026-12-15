namespace ClipTyper.Core.Input;

/// <summary>Maps characters to the physical keys that produce them on a keyboard layout.</summary>
public interface IKeyboardLayout
{
    /// <summary>
    /// Finds the key (and modifiers) that types <paramref name="character"/> as-is, taking the current lock-key
    /// state into account. Returns <see langword="false"/> when no single key press produces it (e.g. dead keys).
    /// </summary>
    bool TryMap(char character, out KeyChord chord);
}
