using DesktopKit.Core.Desktop;
using DesktopKit.Core.Input;
using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>System-wide hotkeys (<c>RegisterHotKey</c>) delivered to a <see cref="MessageWindow"/>, on its thread.</summary>
public sealed class GlobalHotkeys : IGlobalHotkeys, IDisposable
{
    private readonly MessageWindow _window;
    private readonly Dictionary<int, Action> _pressedById = [];

    public GlobalHotkeys(MessageWindow window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _window.AddHook(OnMessage);
    }

    public IDisposable? Register(Hotkey hotkey, Action pressed)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        var modifiers = NativeMethods.MOD_NOREPEAT
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Alt) ? NativeMethods.MOD_ALT : 0)
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Control) ? NativeMethods.MOD_CONTROL : 0)
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Shift) ? NativeMethods.MOD_SHIFT : 0)
            | (hotkey.Modifiers.HasFlag(KeyModifiers.Windows) ? NativeMethods.MOD_WIN : 0);

        // The lowest free id: Windows allows an app about 49,000 of them, and hotkeys come and go while the app runs.
        var id = 1;
        while (_pressedById.ContainsKey(id))
        {
            id++;
        }

        if (!NativeMethods.RegisterHotKey(_window.Handle, id, modifiers, hotkey.VirtualKey))
        {
            return null;
        }

        _pressedById.Add(id, pressed);
        return new Registration(this, id);
    }

    public void Dispose()
    {
        foreach (var id in _pressedById.Keys.ToArray())
        {
            Unregister(id);
        }

        _window.RemoveHook(OnMessage);
    }

    private void Unregister(int id)
    {
        if (_pressedById.Remove(id))
        {
            _ = NativeMethods.UnregisterHotKey(_window.Handle, id);
        }
    }

    private nint OnMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WM_HOTKEY && _pressedById.TryGetValue((int)wParam, out var pressed))
        {
            handled = true;
            pressed();
        }

        return 0;
    }

    private sealed class Registration(GlobalHotkeys owner, int id) : IDisposable
    {
        private GlobalHotkeys? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Unregister(id);
    }
}
