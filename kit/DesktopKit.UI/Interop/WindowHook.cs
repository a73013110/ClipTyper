using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace DesktopKit.UI.Interop;

/// <summary>Handles one message of a window before WinUI does; set <paramref name="handled"/> to answer it instead.</summary>
public delegate nint WindowMessageHook(uint message, nint wParam, nint lParam, ref bool handled);

/// <summary>
/// The messages Windows sends a WinUI window that WinUI does not pass on, such as minimizing, a setting of Windows that
/// changed, or the smallest size the window may take. There is one hook per window, created on its thread when first asked
/// for, and gone with the window.
/// </summary>
public sealed unsafe class WindowHook
{
    private const nuint SubclassId = 1;

    private static readonly Dictionary<nint, WindowHook> Hooks = [];

    private readonly List<WindowMessageHook> _handlers = [];
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private GCHandle _self;

    private WindowHook(nint handle)
    {
        Handle = handle;
        _self = GCHandle.Alloc(this);
    }

    public nint Handle { get; }

    public static WindowHook Of(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return Of(WindowNative.GetWindowHandle(window));
    }

    public static WindowHook Of(nint handle) =>
        TryOf(handle) ?? throw new InvalidOperationException("The window's messages cannot be watched.");

    /// <summary>The window's hook, or <see langword="null"/> for a window of another thread, whose messages cannot be watched.</summary>
    public static WindowHook? TryOf(nint handle)
    {
        if (Hooks.TryGetValue(handle, out var hook))
        {
            return hook;
        }

        hook = new WindowHook(handle);
        if (!NativeMethods.SetWindowSubclass(handle, &SubclassProc, SubclassId, (nuint)GCHandle.ToIntPtr(hook._self)))
        {
            hook._self.Free();
            return null;
        }

        Hooks.Add(handle, hook);
        return hook;
    }

    public void Add(WindowMessageHook handler) => _handlers.Add(handler ?? throw new ArgumentNullException(nameof(handler)));

    public void Remove(WindowMessageHook handler) => _handlers.Remove(handler);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint SubclassProc(nint hwnd, uint message, nint wParam, nint lParam, nuint id, nuint refData)
    {
        if (GCHandle.FromIntPtr((nint)refData).Target is WindowHook hook)
        {
            try
            {
                var handled = false;
                var result = hook.Dispatch(message, wParam, lParam, ref handled);
                if (handled)
                {
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Exceptions must not cross into native code; rethrow on the UI thread, where the app's handler sees it.
                hook.Rethrow(ex);
            }

            if (message == NativeMethods.WM_NCDESTROY)
            {
                hook.Detach();
            }
        }

        return NativeMethods.DefSubclassProc(hwnd, message, wParam, lParam);
    }

    private nint Dispatch(uint message, nint wParam, nint lParam, ref bool handled)
    {
        // By index: a handler may remove itself while handling the message.
        for (var i = 0; i < _handlers.Count; i++)
        {
            var result = _handlers[i](message, wParam, lParam, ref handled);
            if (handled)
            {
                return result;
            }
        }

        return 0;
    }

    private void Detach()
    {
        _ = NativeMethods.RemoveWindowSubclass(Handle, &SubclassProc, SubclassId);
        _ = Hooks.Remove(Handle);
        _handlers.Clear();
        _self.Free();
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
