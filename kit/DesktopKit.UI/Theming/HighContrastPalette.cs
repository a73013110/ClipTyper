using Avalonia.Controls;
using Avalonia.Media;
using DesktopKit.UI.Interop;

namespace DesktopKit.UI.Theming;

/// <summary>
/// The palette of a contrast theme: every key of Themes/Palettes.axaml, made from the colors the user chose for it. Layers
/// over a control stay clear, as an opaque one would hide the color its text is made for.
/// </summary>
internal static class HighContrastPalette
{
    /// <summary>Windows' own colors where it runs, and its black contrast theme elsewhere.</summary>
    public static ResourceDictionary Create() => Create(OperatingSystem.IsWindows() ? ReadWindowsColors() : BlackTheme);

    /// <summary>The colors of Windows' "Night sky" contrast theme, as a stand-in where there are none.</summary>
    internal static ContrastColors BlackTheme { get; } = new(
        Window: Colors.Black,
        WindowText: Colors.White,
        Highlight: Color.Parse("#8EE3F0"),
        HighlightText: Colors.Black,
        GrayText: Color.Parse("#A6A6A6"),
        ButtonFace: Colors.Black,
        ButtonText: Colors.White,
        Hyperlink: Color.Parse("#75E9FC"));

    internal static ResourceDictionary Create(ContrastColors colors)
    {
        var palette = new ResourceDictionary();
        Add("Window", colors.Window);
        Add("Surface", colors.Window);
        Add("Flyout", colors.Window);
        Add("Field", colors.Window);
        Add("Stroke", colors.GrayText);
        Add("StrokeStrong", colors.WindowText);
        Add("ControlStroke", colors.WindowText);
        Add("Control", colors.ButtonFace);
        Add("ControlHover", Colors.Transparent);
        Add("ControlPressed", Colors.Transparent);
        Add("Text", colors.WindowText);
        Add("TextSecondary", colors.WindowText);
        Add("TextPlaceholder", colors.GrayText);
        Add("Accent", colors.Highlight);
        Add("AccentHover", colors.Highlight);
        Add("AccentPressed", colors.Highlight);
        Add("OnAccent", colors.HighlightText);
        Add("AccentText", colors.Hyperlink);
        Add("AccentRing", colors.Highlight);
        Add("AccentSubtle", colors.Highlight);
        Add("OnAccentSubtle", colors.HighlightText);
        Add("Success", colors.WindowText);
        Add("SuccessSubtle", Colors.Transparent);
        Add("Danger", colors.WindowText);
        Add("DangerSubtle", Colors.Transparent);
        Add("SegmentTrack", colors.Window);
        Add("SegmentMarker", colors.Highlight);
        Add("OnSegmentMarker", colors.HighlightText);
        Add("SwitchKnob", colors.HighlightText);
        Add("MenuHighlight", colors.Highlight);
        Add("OnMenuHighlight", colors.HighlightText);
        Add("ScrollThumb", colors.GrayText);
        Add("ScrollThumbHover", colors.WindowText);

        // The window's caption buttons, which Avalonia draws in the title bar that the app extends into.
        palette.Add("CaptionButtonForeground", new SolidColorBrush(colors.WindowText));
        palette.Add("CaptionButtonBackground", new SolidColorBrush(colors.Highlight));
        palette.Add("CaptionButtonBorderBrush", new SolidColorBrush(colors.Highlight));
        return palette;

        void Add(string key, Color color) => palette.Add($"Brush.{key}", new SolidColorBrush(color));
    }

    /// <summary>Whether text in the window's colors is light on dark, which the controls Avalonia draws should follow.</summary>
    internal static bool IsDark(ContrastColors colors) =>
        (0.2126 * colors.Window.R) + (0.7152 * colors.Window.G) + (0.0722 * colors.Window.B) < 128;

    internal static ContrastColors Current => OperatingSystem.IsWindows() ? ReadWindowsColors() : BlackTheme;

    private static ContrastColors ReadWindowsColors() => new(
        Window: SystemColor(NativeMethods.COLOR_WINDOW),
        WindowText: SystemColor(NativeMethods.COLOR_WINDOWTEXT),
        Highlight: SystemColor(NativeMethods.COLOR_HIGHLIGHT),
        HighlightText: SystemColor(NativeMethods.COLOR_HIGHLIGHTTEXT),
        GrayText: SystemColor(NativeMethods.COLOR_GRAYTEXT),
        ButtonFace: SystemColor(NativeMethods.COLOR_BTNFACE),
        ButtonText: SystemColor(NativeMethods.COLOR_BTNTEXT),
        Hyperlink: SystemColor(NativeMethods.COLOR_HOTLIGHT));

    /// <summary>Win32 packs a color as 0x00BBGGRR (<c>COLORREF</c>).</summary>
    internal static Color FromColorRef(uint value) => Color.FromRgb((byte)value, (byte)(value >> 8), (byte)(value >> 16));

    private static Color SystemColor(int index) => FromColorRef(NativeMethods.GetSysColor(index));
}

/// <summary>The colors of a contrast theme that the palette is made of.</summary>
internal sealed record ContrastColors(
    Color Window, Color WindowText, Color Highlight, Color HighlightText, Color GrayText, Color ButtonFace, Color ButtonText, Color Hyperlink);
