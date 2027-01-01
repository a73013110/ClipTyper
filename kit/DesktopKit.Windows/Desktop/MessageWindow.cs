using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>Handles one message of a <see cref="MessageWindow"/>; set <paramref name="handled"/> to answer it.</summary>
public delegate nint WindowMessageHook(uint message, nint wParam, nint lParam, ref bool handled);

/// <summary>
/// An invisible window that receives messages for desktop features (global hotkeys, the notification-area icon), so they
/// work whether or not any visible window exists. Messages arrive through the thread's message loop, e.g. Avalonia's
/// dispatcher; create, use and dispose it on that thread.
/// </summary>
/// <remarks>
/// It is a hidden top-level window rather than a message-only one: only top-level windows receive broadcasts such as
/// <c>TaskbarCreated</c>, which tells the notification-area icon to come back after Explorer restarts.
/// </remarks>
public sealed unsafe class MessageWindow : IDisposable
{
    private readonly List<WindowMessageHook> _hooks = [];
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private GCHandle _self;

    /// <param name="className">
    /// The window class name, unique to the app (e.g. <c>MyApp.MessageWindow</c>); tools can find the window by it.
    /// </param>
    public MessageWindow(string className)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(className);
        var instance = NativeMethods.GetModuleHandle(null);
        fixed (char* name = className)
        {
            var windowClass = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                lpfnWndProc = &WindowProc,
                hInstance = instance,
                lpszClassName = name,
            };

            // Registering twice (a second window in the same process) is fine: the existing class has the same procedure.
            if (NativeMethods.RegisterClassEx(&windowClass) == 0 && Marshal.GetLastPInvokeError() != NativeMethods.ERROR_CLASS_ALREADY_EXISTS)
            {
                throw new System.ComponentModel.Win32Exception();
            }

            Handle = NativeMethods.CreateWindowEx(NativeMethods.WS_EX_TOOLWINDOW, name, name, 0, 0, 0, 0, 0, 0, 0, instance, 0);
        }

        if (Handle == 0)
        {
            throw new System.ComponentModel.Win32Exception();
        }

        _self = GCHandle.Alloc(this);
        _ = NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWLP_USERDATA, GCHandle.ToIntPtr(_self));
    }

    public nint Handle { get; private set; }

    public void AddHook(WindowMessageHook hook) => _hooks.Add(hook ?? throw new ArgumentNullException(nameof(hook)));

    public void RemoveHook(WindowMessageHook hook) => _hooks.Remove(hook);

    /// <summary>Lets the given message through to this window even when the app runs elevated and the sender does not.</summary>
    public void AllowMessageFromLowerPrivilege(uint message) =>
        _ = NativeMethods.ChangeWindowMessageFilterEx(Handle, message, NativeMethods.MSGFLT_ALLOW, 0);

    /// <summary>
    /// Brings this app to the foreground; call it before opening a menu that has no owner window. Windows closes such a
    /// menu on a click elsewhere, or on Esc, only while the menu's app is in the foreground.
    /// </summary>
    public void Activate() => _ = NativeMethods.SetForegroundWindow(Handle);

    public void Dispose()
    {
        if (Handle == 0)
        {
            return;
        }

        _ = NativeMethods.DestroyWindow(Handle);
        Handle = 0;
        _hooks.Clear();
        _self.Free();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WindowProc(nint hwnd, uint message, nint wParam, nint lParam)
    {
        var self = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWLP_USERDATA);
        if (self != 0 && GCHandle.FromIntPtr(self).Target is MessageWindow window)
        {
            try
            {
                var handled = false;
                var result = window.Dispatch(message, wParam, lParam, ref handled);
                if (handled)
                {
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Exceptions must not cross into native code; rethrow on the UI thread, where the app's handler sees it.
                window.Rethrow(ex);
            }
        }

        return NativeMethods.DefWindowProc(hwnd, message, wParam, lParam);
    }

    private nint Dispatch(uint message, nint wParam, nint lParam, ref bool handled)
    {
        // By index: a hook may remove itself while handling the message.
        for (var i = 0; i < _hooks.Count && !handled; i++)
        {
            var result = _hooks[i](message, wParam, lParam, ref handled);
            if (handled)
            {
                return result;
            }
        }

        return 0;
    }

    private void Rethrow(Exception exception)
    {
        if (_context is null)
        {
            Environment.FailFast("Unhandled exception in a window procedure.", exception);
        }

        _context.Post(static state => ((ExceptionDispatchInfo)state!).Throw(), ExceptionDispatchInfo.Capture(exception));
    }
}
