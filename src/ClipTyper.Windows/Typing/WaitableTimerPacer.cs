using System.ComponentModel;
using System.Runtime.InteropServices;
using ClipTyper.Core.Typing;
using ClipTyper.Windows.Native;
using Microsoft.Win32.SafeHandles;

namespace ClipTyper.Windows.Typing;

/// <summary>
/// Millisecond-accurate waits with a high-resolution waitable timer, without raising the system-wide timer
/// resolution. A wait ends immediately when the session is cancelled.
/// </summary>
internal sealed unsafe class WaitableTimerPacer : IPacer
{
    private readonly TimerWaitHandle _timer = new();
    private readonly WaitHandle[] _handles;
    private readonly CancellationToken _cancellationToken;

    public WaitableTimerPacer(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        _handles = [_timer, cancellationToken.WaitHandle];
    }

    public bool Wait(int milliseconds)
    {
        if (_cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        if (milliseconds <= 0)
        {
            return true;
        }

        var dueTime = -milliseconds * 10_000L; // Relative, in 100 ns units.
        if (!NativeMethods.SetWaitableTimer(_timer.SafeWaitHandle, dueTime, 0, 0, 0, false))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return WaitHandle.WaitAny(_handles) == 0;
    }

    public void Dispose() => _timer.Dispose();

    private sealed class TimerWaitHandle : WaitHandle
    {
        public TimerWaitHandle()
        {
            var handle = NativeMethods.CreateWaitableTimerEx(
                0, null, NativeMethods.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, NativeMethods.TIMER_ALL_ACCESS);
            if (handle.IsInvalid)
            {
                // Windows before 10 1803 has no high-resolution timers; a normal one still beats Thread.Sleep.
                handle.Dispose();
                handle = NativeMethods.CreateWaitableTimerEx(0, null, 0, NativeMethods.TIMER_ALL_ACCESS);
            }

            if (handle.IsInvalid)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            SafeWaitHandle = handle;
        }
    }
}
