using ClipTyper.Core.Input;

namespace ClipTyper.Core.Desktop;

/// <summary>One system-wide hotkey that works while any window has focus.</summary>
public interface IGlobalHotkey
{
    /// <summary>Raised on the thread that owns the hotkey whenever the registered combination is pressed.</summary>
    event EventHandler? Pressed;

    /// <summary>The registered combination, or <see langword="null"/> when none is registered.</summary>
    Hotkey? Current { get; }

    /// <summary>Replaces the registered combination. Returns <see langword="false"/> when another app already owns it.</summary>
    bool Register(Hotkey hotkey);

    void Unregister();
}
