using ClipTyper.Windows.Native;
using Microsoft.Win32;

namespace ClipTyper.Windows;

/// <summary>The Windows app theme (light or dark) and the matching title bar of a window.</summary>
public static unsafe class DesktopTheme
{
    private const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>Whether apps should use the light theme (Settings > Personalization > Colors). Light when the value is missing.</summary>
    public static bool AppsUseLightTheme() => Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", null) is not 0;

    /// <summary>
    /// Draws the window's title bar dark or light and, on Windows 11, in <paramref name="captionColor"/> so it blends into
    /// the client area. <see langword="null"/> restores the system color. Older Windows ignores what it does not support.
    /// </summary>
    public static void ApplyWindowFrame(nint window, bool darkMode, uint? captionColor)
    {
        var dark = darkMode ? 1 : 0;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(int));

        var color = captionColor ?? NativeMethods.DWMWA_COLOR_DEFAULT;
        _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DWMWA_CAPTION_COLOR, &color, sizeof(uint));
    }

    /// <summary>Packs a color the way Win32 expects it (<c>COLORREF</c>, 0x00BBGGRR).</summary>
    public static uint ToColorRef(byte red, byte green, byte blue) => (uint)(red | (green << 8) | (blue << 16));
}
