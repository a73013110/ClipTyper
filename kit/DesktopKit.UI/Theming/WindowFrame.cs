using DesktopKit.UI.Interop;

namespace DesktopKit.UI.Theming;

/// <summary>What Windows (DWM) draws of a window itself: the color of its frame and the shape of its corners.</summary>
internal static unsafe class WindowFrame
{
    /// <summary>Draws the frame, and the system menu, dark or light. Older Windows ignores it.</summary>
    public static void SetDarkMode(nint window, bool darkMode)
    {
        var dark = darkMode ? 1 : 0;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(int));
    }

    /// <summary>Rounds the corners of a window without a title bar the way Windows 11 rounds flyouts; Windows 10 keeps them square.</summary>
    public static void SetRoundCorners(nint window)
    {
        var preference = NativeMethods.DWMWCP_ROUND;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, &preference, sizeof(int));
    }
}
