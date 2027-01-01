using ClipTyper.Core.Input;
using ClipTyper.Windows.Native;
using DesktopKit.Core.Input;

namespace ClipTyper.Windows.Typing;

/// <summary>
/// Maps characters to keys of a Windows keyboard layout (HKL). Every mapping is verified with ToUnicodeEx under
/// the real Caps Lock state, so a key is only used when it produces exactly that character: dead keys and
/// Caps Lock inversions are detected instead of producing wrong text.
/// </summary>
internal sealed unsafe class Win32KeyboardLayout(nint layout, bool capsLock) : IKeyboardLayout
{
    private const int KeyDown = 0x80;
    private const int Toggled = 0x01;

    private readonly Dictionary<char, KeyChord?> _cache = [];

    public bool TryMap(char character, out KeyChord chord)
    {
        if (!_cache.TryGetValue(character, out var cached))
        {
            cached = Resolve(character);
            _cache[character] = cached;
        }

        chord = cached.GetValueOrDefault();
        return cached.HasValue;
    }

    private KeyChord? Resolve(char character)
    {
        var scan = NativeMethods.VkKeyScanEx(character, layout);
        if (scan == -1)
        {
            return null;
        }

        var virtualKey = (byte)scan;
        var shiftState = (scan >> 8) & 0xFF;
        if ((shiftState & ~0b111) != 0)
        {
            return null; // Hankaku and layout-specific shift states.
        }

        var modifiers = (KeyModifiers)(shiftState & 0b001) // VkKeyScan: 1 = Shift, 2 = Ctrl, 4 = Alt
            | ((shiftState & 0b010) != 0 ? KeyModifiers.Control : KeyModifiers.None)
            | ((shiftState & 0b100) != 0 ? KeyModifiers.Alt : KeyModifiers.None);

        var scanCode = NativeMethods.MapVirtualKeyEx(virtualKey, NativeMethods.MAPVK_VK_TO_VSC_EX, layout);
        if (scanCode == 0)
        {
            return null;
        }

        var chord = new KeyChord(virtualKey, (ushort)(scanCode & 0xFF), (scanCode & 0xFF00) == 0xE000, modifiers);
        if (Produces(chord, character))
        {
            return chord;
        }

        // With Caps Lock on, a letter may need the opposite Shift state.
        var flipped = chord with { Modifiers = chord.Modifiers ^ KeyModifiers.Shift };
        return Produces(flipped, character) ? flipped : null;
    }

    private bool Produces(KeyChord chord, char expected)
    {
        var state = stackalloc byte[256];
        new Span<byte>(state, 256).Clear();
        if ((chord.Modifiers & KeyModifiers.Shift) != 0)
        {
            state[NativeMethods.VK_SHIFT] = KeyDown;
        }

        if ((chord.Modifiers & KeyModifiers.Control) != 0)
        {
            state[NativeMethods.VK_CONTROL] = KeyDown;
        }

        if ((chord.Modifiers & KeyModifiers.Alt) != 0)
        {
            state[NativeMethods.VK_MENU] = KeyDown;
        }

        if (capsLock)
        {
            state[NativeMethods.VK_CAPITAL] = Toggled;
        }

        var buffer = stackalloc char[4];
        var length = NativeMethods.ToUnicodeEx(
            chord.VirtualKey, chord.ScanCode, state, buffer, 4, NativeMethods.TOUNICODE_NO_STATE_CHANGE, layout);
        return length == 1 && buffer[0] == expected;
    }
}
