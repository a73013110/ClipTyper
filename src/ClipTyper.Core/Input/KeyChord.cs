using DesktopKit.Core.Input;

namespace ClipTyper.Core.Input;

/// <summary>A physical key press: the key's virtual-key code, its scan code and the modifiers it needs.</summary>
/// <param name="VirtualKey">Windows virtual-key code.</param>
/// <param name="ScanCode">Hardware scan code (low byte; <paramref name="IsExtended"/> carries the E0 prefix).</param>
/// <param name="IsExtended">Whether the key uses the E0 extended scan-code prefix.</param>
/// <param name="Modifiers">Modifiers that must be held while the key is pressed.</param>
public readonly record struct KeyChord(ushort VirtualKey, ushort ScanCode, bool IsExtended, KeyModifiers Modifiers)
{
    /// <summary>The main Enter key. Its scan code is the same on every PC keyboard layout.</summary>
    public static KeyChord Enter { get; } = new(0x0D, 0x1C, false, KeyModifiers.None);

    /// <summary>The Tab key. Its scan code is the same on every PC keyboard layout.</summary>
    public static KeyChord Tab { get; } = new(0x09, 0x0F, false, KeyModifiers.None);

    /// <summary>The Esc key. Its scan code is the same on every PC keyboard layout.</summary>
    public static KeyChord Escape { get; } = new(0x1B, 0x01, false, KeyModifiers.None);
}
