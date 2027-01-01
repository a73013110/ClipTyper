using System.Windows.Media;
using DesktopKit.UI.Interop;

namespace DesktopKit.UI.Theming;

/// <summary>The title bar of a window, drawn by Windows (DWM).</summary>
internal static unsafe class WindowFrame
{
    /// <summary>
    /// Draws the title bar dark or light and, on Windows 11, in <paramref name="caption"/> so it blends into the client
    /// area. <see langword="null"/> restores the system color. Older Windows ignores what it does not support.
    /// </summary>
    public static void Apply(nint window, bool darkMode, Color? caption)
    {
        var dark = darkMode ? 1 : 0;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(int));

        var color = caption is { } c ? ToColorRef(c) : NativeMethods.DWMWA_COLOR_DEFAULT;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_CAPTION_COLOR, &color, sizeof(uint));
    }

    /// <summary>Packs a color the way Win32 expects it (<c>COLORREF</c>, 0x00BBGGRR).</summary>
    public static uint ToColorRef(Color color) => (uint)(color.R | (color.G << 8) | (color.B << 16));
}
