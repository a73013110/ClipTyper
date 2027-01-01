using System.Windows.Media;
using DesktopKit.UI.Interop;

namespace DesktopKit.UI.Theming;

/// <summary>What Windows (DWM) draws of a window: its title bar and the material behind it.</summary>
internal static unsafe class WindowFrame
{
    /// <summary>Windows 11 22H2, the first with a documented way to ask for a material.</summary>
    private const int FirstBuildWithBackdrop = 22621;

    /// <summary>
    /// Draws the title bar dark or light and, on Windows 11, in <paramref name="caption"/> so it blends into the client
    /// area. <see langword="null"/> leaves the color to Windows. Older Windows ignores what it does not support.
    /// </summary>
    public static void SetTitleBar(nint window, bool darkMode, Color? caption)
    {
        var dark = darkMode ? 1 : 0;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(int));

        var color = caption is { } c ? ToColorRef(c) : NativeMethods.DWMWA_COLOR_DEFAULT;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_CAPTION_COLOR, &color, sizeof(uint));
    }

    /// <summary>
    /// Puts Mica behind the window, or takes it away. Windows itself draws a plain color instead while transparency effects
    /// are off, on battery saver, or when the window is inactive.
    /// </summary>
    /// <returns>Whether it is there, so the window has to leave its own background transparent.</returns>
    public static bool SetBackdrop(nint window, bool isWanted)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, FirstBuildWithBackdrop))
        {
            return false;
        }

        // The material belongs to the frame, so the frame has to reach over the whole window.
        var extent = isWanted ? -1 : 0;
        var margins = new NativeMethods.MARGINS { Left = extent, Right = extent, Top = extent, Bottom = extent };
        var type = isWanted ? NativeMethods.DWMSBT_MAINWINDOW : NativeMethods.DWMSBT_NONE;
        return NativeMethods.DwmExtendFrameIntoClientArea(window, &margins) == 0
            && NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE, &type, sizeof(int)) == 0
            && isWanted;
    }

    /// <summary>Packs a color the way Win32 expects it (<c>COLORREF</c>, 0x00BBGGRR).</summary>
    public static uint ToColorRef(Color color) => (uint)(color.R | (color.G << 8) | (color.B << 16));
}
