using ClipTyper.Windows.Native;

namespace ClipTyper.Windows.Typing;

/// <summary>
/// Closes the input method (IME) of a window in another process for the length of a typing session, and opens it
/// again afterwards, through the window's default IME window (<c>WM_IME_CONTROL</c>). Closing changes neither the
/// keyboard layout nor the input method's own Chinese/English or full/half-width mode, so reopening restores it
/// exactly as the user left it.
/// </summary>
internal sealed class InputMethodSuspension : IDisposable
{
    /// <summary>Long enough for a busy window to answer; a hung one is skipped rather than waited for.</summary>
    private const uint TimeoutMs = 500;

    private static readonly IDisposable NotSuspended = new Nothing();

    private readonly nint _imeWindow;
    private int _disposed;

    private InputMethodSuspension(nint imeWindow) => _imeWindow = imeWindow;

    public static IDisposable Start(nint target)
    {
        // The input method is tracked per control, so ask for the one with the keyboard focus.
        var focus = KeyboardFocus.Of(NativeMethods.GetWindowThreadProcessId(target, out _));
        var imeWindow = NativeMethods.ImmGetDefaultIMEWnd(focus != 0 ? focus : target);
        if (imeWindow == 0
            || !TrySend(imeWindow, NativeMethods.IMC_GETOPENSTATUS, 0, out var open)
            || open == 0
            || !TrySend(imeWindow, NativeMethods.IMC_SETOPENSTATUS, 0, out _))
        {
            return NotSuspended;
        }

        return new InputMethodSuspension(imeWindow);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            TrySend(_imeWindow, NativeMethods.IMC_SETOPENSTATUS, 1, out _);
        }
    }

    private static bool TrySend(nint imeWindow, nint command, nint value, out nint result) =>
        NativeMethods.SendMessageTimeout(imeWindow, NativeMethods.WM_IME_CONTROL, command, value, NativeMethods.SMTO_ABORTIFHUNG, TimeoutMs, out result) != 0;

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
