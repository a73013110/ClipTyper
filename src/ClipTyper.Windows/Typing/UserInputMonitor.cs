using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ClipTyper.Core.Typing;
using ClipTyper.Windows.Native;

namespace ClipTyper.Windows.Typing;

/// <summary>
/// Low-level keyboard and mouse hooks on a dedicated thread, active only while typing. Real (non-injected) key
/// presses stop the session and are swallowed, so they never mix into the typed text; Esc means "cancel".
/// Mouse clicks stop the session but pass through.
/// </summary>
/// <remarks>
/// The hooks live on their own message loop so they stay responsive regardless of the UI thread; Windows
/// silently removes low-level hooks that do not answer in time.
/// </remarks>
internal sealed unsafe class UserInputMonitor : IDisposable
{
    private static UserInputMonitor? s_active;

    private readonly Action<TypingOutcome> _onInterrupt;
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _started = new();
    private uint _threadId;
    private int _startError;

    public UserInputMonitor(Action<TypingOutcome> onInterrupt)
    {
        _onInterrupt = onInterrupt ?? throw new ArgumentNullException(nameof(onInterrupt));
        if (Interlocked.CompareExchange(ref s_active, this, null) is not null)
        {
            throw new InvalidOperationException("Only one input monitor can be active at a time.");
        }

        _thread = new Thread(Run) { IsBackground = true, Name = "ClipTyper input monitor" };
        _thread.Start();
        _started.Wait();
        _started.Dispose();

        if (_startError != 0)
        {
            _thread.Join();
            Volatile.Write(ref s_active, null);
            throw new Win32Exception(_startError);
        }
    }

    public void Dispose()
    {
        if (Interlocked.CompareExchange(ref s_active, null, this) != this)
        {
            return;
        }

        NativeMethods.PostThreadMessage(_threadId, NativeMethods.WM_QUIT, 0, 0);
        _thread.Join();
    }

    private void Run()
    {
        _threadId = NativeMethods.GetCurrentThreadId();
        var module = NativeMethods.GetModuleHandle(null);
        var keyboardHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, &KeyboardProc, module, 0);
        var mouseHook = keyboardHook == 0 ? 0 : NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, &MouseProc, module, 0);
        if (mouseHook == 0)
        {
            _startError = Marshal.GetLastPInvokeError();
            if (keyboardHook != 0)
            {
                NativeMethods.UnhookWindowsHookEx(keyboardHook);
            }

            _started.Set();
            return;
        }

        _started.Set();
        try
        {
            // Low-level hooks are called on this thread while it waits in GetMessage.
            while (NativeMethods.GetMessage(out _, 0, 0, 0) > 0)
            {
            }
        }
        finally
        {
            NativeMethods.UnhookWindowsHookEx(mouseHook);
            NativeMethods.UnhookWindowsHookEx(keyboardHook);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint KeyboardProc(int code, nint message, nint data)
    {
        if (code >= 0 && message is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN)
        {
            var info = (KBDLLHOOKSTRUCT*)data;
            if ((info->flags & KBDLLHOOKSTRUCT.LLKHF_INJECTED) == 0 && Volatile.Read(ref s_active) is { } monitor)
            {
                monitor._onInterrupt(info->vkCode == NativeMethods.VK_ESCAPE ? TypingOutcome.Cancelled : TypingOutcome.InterruptedByInput);
                return 1; // Swallow: the key must not reach the target in the middle of the text.
            }
        }

        return NativeMethods.CallNextHookEx(0, code, message, data);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint MouseProc(int code, nint message, nint data)
    {
        if (code >= 0 && message is NativeMethods.WM_LBUTTONDOWN or NativeMethods.WM_RBUTTONDOWN or NativeMethods.WM_MBUTTONDOWN or NativeMethods.WM_XBUTTONDOWN)
        {
            var info = (MSLLHOOKSTRUCT*)data;
            if ((info->flags & MSLLHOOKSTRUCT.LLMHF_INJECTED) == 0 && Volatile.Read(ref s_active) is { } monitor)
            {
                monitor._onInterrupt(TypingOutcome.InterruptedByInput);
            }
        }

        return NativeMethods.CallNextHookEx(0, code, message, data);
    }
}
