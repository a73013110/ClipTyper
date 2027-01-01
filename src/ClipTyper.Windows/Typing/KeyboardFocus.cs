using System.Runtime.CompilerServices;
using ClipTyper.Windows.Native;

namespace ClipTyper.Windows.Typing;

/// <summary>Reads which control has the keyboard focus in another program.</summary>
internal static class KeyboardFocus
{
    /// <summary>The focused control of a thread's windows; 0 when none has the focus or Windows does not say.</summary>
    public static nint Of(uint threadId)
    {
        var info = new GUITHREADINFO { cbSize = Unsafe.SizeOf<GUITHREADINFO>() };
        return threadId != 0 && NativeMethods.GetGUIThreadInfo(threadId, ref info) ? info.hwndFocus : 0;
    }
}
