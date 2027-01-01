using ClipTyper.Core.Input;
using ClipTyper.Core.Typing;
using ClipTyper.Windows.Native;

namespace ClipTyper.Windows.Typing;

/// <summary>The Windows implementation of <see cref="ITypingPlatform"/>.</summary>
public sealed class Win32TypingPlatform : ITypingPlatform
{
    private const int KeyReleasePollMs = 10;
    private const int MaxTitleLength = 256;

    /// <summary>Virtual keys checked while waiting for release. Mouse buttons (0x01-0x06) are left out.</summary>
    private const int FirstKeyboardKey = NativeMethods.VK_XBUTTON2 + 1;

    public IKeySender KeySender => Win32KeySender.Instance;

    public async Task<bool> WaitForKeysReleasedAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
        while (IsAnyKeyDown())
        {
            if (Environment.TickCount64 >= deadline)
            {
                return false;
            }

            await Task.Delay(KeyReleasePollMs, cancellationToken);
        }

        return true;
    }

    public unsafe TargetWindow? GetForegroundWindow()
    {
        var handle = NativeMethods.GetForegroundWindow();
        if (handle == 0)
        {
            return null;
        }

        NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        var title = stackalloc char[MaxTitleLength];
        var length = NativeMethods.GetWindowText(handle, title, MaxTitleLength);
        return new TargetWindow(handle, new string(title, 0, Math.Max(length, 0)), processId == Environment.ProcessId);
    }

    public bool IsForeground(TargetWindow target) => NativeMethods.GetForegroundWindow() == target.Handle;

    public IKeyboardLayout GetKeyboardLayout(TargetWindow target)
    {
        var threadId = NativeMethods.GetWindowThreadProcessId(target.Handle, out _);
        var capsLock = (NativeMethods.GetKeyState(NativeMethods.VK_CAPITAL) & 1) != 0;
        return new Win32KeyboardLayout(NativeMethods.GetKeyboardLayout(threadId), capsLock);
    }

    public IPacer CreatePacer(CancellationToken cancellationToken) => new WaitableTimerPacer(cancellationToken);

    public IDisposable SuspendInputMethod(TargetWindow target) => InputMethodSuspension.Start(target.Handle);

    public IAsyncDisposable MonitorUserInput(Action<TypingOutcome> onInterrupt) => new UserInputMonitor(onInterrupt);

    private static bool IsAnyKeyDown()
    {
        for (var key = FirstKeyboardKey; key <= 0xFE; key++)
        {
            if ((NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0)
            {
                return true;
            }
        }

        return false;
    }
}
