using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Windows.Native;

namespace ClipTyper.Windows;

/// <summary>A system-wide hotkey bound to a window, which receives WM_HOTKEY when it is pressed.</summary>
public sealed class GlobalHotkey(nint window, int id) : IDisposable
{
    private bool _registered;

    public Hotkey? Current { get; private set; }

    /// <summary>Replaces the current registration. Returns <see langword="false"/> if another program owns the combination.</summary>
    public bool Register(Hotkey hotkey)
    {
        Unregister();
        var modifiers = NativeMethods.MOD_NOREPEAT
            | ((hotkey.Modifiers & KeyModifiers.Alt) != 0 ? NativeMethods.MOD_ALT : 0)
            | ((hotkey.Modifiers & KeyModifiers.Control) != 0 ? NativeMethods.MOD_CONTROL : 0)
            | ((hotkey.Modifiers & KeyModifiers.Shift) != 0 ? NativeMethods.MOD_SHIFT : 0)
            | ((hotkey.Modifiers & KeyModifiers.Windows) != 0 ? NativeMethods.MOD_WIN : 0);

        _registered = NativeMethods.RegisterHotKey(window, id, modifiers, hotkey.VirtualKey);
        Current = _registered ? hotkey : null;
        return _registered;
    }

    public bool IsHotkeyMessage(int message, nint wParam) => _registered && message == NativeMethods.WM_HOTKEY && wParam == id;

    public void Unregister()
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(window, id);
            _registered = false;
            Current = null;
        }
    }

    public void Dispose() => Unregister();
}
