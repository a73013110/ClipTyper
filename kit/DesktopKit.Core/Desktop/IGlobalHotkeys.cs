using DesktopKit.Core.Input;

namespace DesktopKit.Core.Desktop;

/// <summary>System-wide hotkeys, which work while any window has focus.</summary>
public interface IGlobalHotkeys
{
    /// <summary>
    /// Runs <paramref name="pressed"/>, on the thread that owns the hotkeys, whenever <paramref name="hotkey"/> is pressed.
    /// </summary>
    /// <returns>The registration, which releases the hotkey when disposed; <see langword="null"/> when it is already taken.</returns>
    IDisposable? Register(Hotkey hotkey, Action pressed);
}
