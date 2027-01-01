using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>Where the mouse pointer is on the desktop, in screen pixels.</summary>
public static class PointerPosition
{
    /// <summary>The pointer's position; <see langword="null"/> when Windows does not say, as on the lock screen.</summary>
    public static (int X, int Y)? Get() => NativeMethods.GetCursorPos(out var point) ? (point.X, point.Y) : null;
}
