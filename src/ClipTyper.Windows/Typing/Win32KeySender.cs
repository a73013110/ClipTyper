using ClipTyper.Core.Input;
using ClipTyper.Core.Typing;
using ClipTyper.Windows.Native;
using DesktopKit.Core.Input;
using static ClipTyper.Windows.Native.KEYBDINPUT;

namespace ClipTyper.Windows.Typing;

/// <summary>
/// Injects keystrokes with one SendInput call per character, so a character's events (its lead key, Shift down,
/// key down, key up, Shift up) can never be interleaved with other input and Shift can never be left pressed.
/// </summary>
/// <remarks>
/// Keys are sent as scan codes: Remote Desktop forwards scan codes, and a virtual-key-only event would reach
/// the remote session as scan code 0.
/// </remarks>
internal sealed unsafe class Win32KeySender : IKeySender
{
    /// <summary>Marks our own events in <c>dwExtraInfo</c> ("CLTY").</summary>
    internal const nuint ExtraInfoTag = 0x434C_5459;

    private const ushort LeftShiftScanCode = 0x2A;
    private const int MaxEventsPerKeystroke = 6;

    public static Win32KeySender Instance { get; } = new();

    public bool Send(in Keystroke keystroke)
    {
        var events = stackalloc INPUT[MaxEventsPerKeystroke];
        var count = keystroke.Lead is { } lead ? WriteKey(events, lead) : 0;
        count += keystroke.Kind == KeystrokeKind.Key
            ? WriteChord(events + count, keystroke.Chord)
            : WriteUnicode(events + count, keystroke.Character.Value);

        var sent = NativeMethods.SendInput((uint)count, events, sizeof(INPUT));
        if (sent == count)
        {
            return true;
        }

        // A partially injected chord may have pressed Shift without releasing it.
        if (sent > 0 && (keystroke.Chord.Modifiers & KeyModifiers.Shift) != 0)
        {
            var release = Key(NativeMethods.VK_SHIFT, LeftShiftScanCode, KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP);
            NativeMethods.SendInput(1, &release, sizeof(INPUT));
        }

        return false;
    }

    private static int WriteChord(INPUT* events, KeyChord chord)
    {
        if ((chord.Modifiers & KeyModifiers.Shift) == 0)
        {
            return WriteKey(events, chord);
        }

        events[0] = Key(NativeMethods.VK_SHIFT, LeftShiftScanCode, KEYEVENTF_SCANCODE);
        WriteKey(events + 1, chord);
        events[3] = Key(NativeMethods.VK_SHIFT, LeftShiftScanCode, KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP);
        return 4;
    }

    /// <summary>A press and release of the chord's key, without its modifiers.</summary>
    private static int WriteKey(INPUT* events, KeyChord chord)
    {
        var flags = KEYEVENTF_SCANCODE | (chord.IsExtended ? KEYEVENTF_EXTENDEDKEY : 0);
        events[0] = Key(chord.VirtualKey, chord.ScanCode, flags);
        events[1] = Key(chord.VirtualKey, chord.ScanCode, flags | KEYEVENTF_KEYUP);
        return 2;
    }

    /// <summary>One down/up pair per UTF-16 code unit; a surrogate pair is high then low.</summary>
    private static int WriteUnicode(INPUT* events, int codePoint)
    {
        Span<char> units = stackalloc char[2];
        var length = new System.Text.Rune(codePoint).EncodeToUtf16(units);
        var count = 0;
        for (var i = 0; i < length; i++)
        {
            events[count++] = Key(0, units[i], KEYEVENTF_UNICODE);
            events[count++] = Key(0, units[i], KEYEVENTF_UNICODE | KEYEVENTF_KEYUP);
        }

        return count;
    }

    private static INPUT Key(ushort virtualKey, ushort scan, uint flags) => new()
    {
        type = INPUT.INPUT_KEYBOARD,
        u = new InputUnion
        {
            ki = new KEYBDINPUT { wVk = virtualKey, wScan = scan, dwFlags = flags, dwExtraInfo = ExtraInfoTag },
        },
    };
}
