using ClipTyper.Core.Desktop;
using ClipTyper.Core.Input;
using ClipTyper.Windows.Native;

namespace ClipTyper.Windows.Desktop;

/// <summary>A system-wide hotkey (<c>RegisterHotKey</c>) delivered to a <see cref="MessageWindow"/>.</summary>
public sealed class GlobalHotkey : IGlobalHotkey, IDisposable
{
    private readonly MessageWindow _window;
    private readonly int _id;

    /// <param name="window">Receives WM_HOTKEY; <see cref="Pressed"/> is raised on its thread.</param>
    /// <param name="id">Any id unique among the window's hotkeys.</param>
    public GlobalHotkey(MessageWindow window, int id = 1)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _id = id;
        _window.AddHook(OnMessage);
    }

    public event EventHandler? Pressed;

    public Hotkey? Current { get; private set; }

    public bool Register(Hotkey hotkey)
    {
        Unregister();
        var modifiers = NativeMethods.MOD_NOREPEAT
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Alt) ? NativeMethods.MOD_ALT : 0)
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Control) ? NativeMethods.MOD_CONTROL : 0)
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Shift) ? NativeMethods.MOD_SHIFT : 0)
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Windows) ? NativeMethods.MOD_WIN : 0);

        if (!NativeMethods.RegisterHotKey(_window.Handle, _id, modifiers, hotkey.VirtualKey))
        {
            return false;
        }

        Current = hotkey;
        return true;
    }

    public void Unregister()
    {
        if (Current is not null)
        {
            _ = NativeMethods.UnregisterHotKey(_window.Handle, _id);
            Current = null;
        }
    }

    public void Dispose()
    {
        Unregister();
        _window.RemoveHook(OnMessage);
    }

    private nint OnMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WM_HOTKEY && wParam == _id && Current is not null)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }

        return 0;
    }
}
