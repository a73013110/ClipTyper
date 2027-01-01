using System.Windows;
using System.Windows.Media;
using DesktopKit.Testing.Wpf;

namespace DesktopKit.UI.Tests;

public sealed class PaletteTests
{
    /// <summary>WCAG 2.2, 1.4.3: text.</summary>
    private const double ReadableText = 4.5;

    /// <summary>WCAG 2.2, 1.4.11: what shows a control or its state.</summary>
    private const double VisibleShape = 3;

    /// <summary>
    /// What can be behind a window's content: the palette's own color, and about the darkest and lightest that Mica makes of
    /// a wallpaper.
    /// </summary>
    private static readonly Dictionary<string, string[]> Backdrops = new()
    {
        ["Light"] = ["#F3F3F6", "#E9E9EE", "#FAFAFA"],
        ["Dark"] = ["#1B1B1E", "#161618", "#2A2A2E"],
    };

    /// <summary>What lies on what, from the backdrop up; the last one has to stand out from those below it.</summary>
    private static readonly (string Layers, double Ratio)[] Stacks =
    [
        ("Text", ReadableText),
        ("TextSecondary", ReadableText),
        ("Surface Text", ReadableText),
        ("Surface TextSecondary", ReadableText),
        ("Surface TextPlaceholder", ReadableText),
        ("Surface Field TextPlaceholder", ReadableText),
        ("Surface Field ControlHover TextPlaceholder", ReadableText),
        ("Surface Field Text", ReadableText),
        ("Surface Field AccentText", ReadableText),
        ("Surface Control ControlHover Text", ReadableText),
        ("Surface Control ControlHover ControlPressed Text", ReadableText),
        ("Control Danger", ReadableText),
        ("Control ControlHover Danger", ReadableText),
        ("Control ControlHover ControlPressed Danger", ReadableText),
        ("ControlHover TextSecondary", ReadableText),
        ("ControlHover ControlPressed TextSecondary", ReadableText),
        ("AccentSubtle OnAccentSubtle", ReadableText),
        ("AccentSubtle ControlHover OnAccentSubtle", ReadableText),
        ("Accent OnAccent", ReadableText),
        ("AccentHover OnAccent", ReadableText),
        ("AccentPressed OnAccent", ReadableText),
        ("Surface SegmentTrack TextSecondary", ReadableText),
        ("SegmentMarker OnSegmentMarker", ReadableText),
        ("Flyout Text", ReadableText),
        ("Flyout TextSecondary", ReadableText),
        ("Flyout Danger", ReadableText),
        ("Flyout AccentText", ReadableText),
        ("Flyout MenuHighlight OnMenuHighlight", ReadableText),
        ("Surface ControlStroke", VisibleShape),
        ("Surface Field ControlStroke", VisibleShape),
        ("Surface AccentText", VisibleShape),
        ("Accent SwitchKnob", VisibleShape),
    ];

    public static TheoryData<string, string, double> Pairs { get; } =
        [.. from palette in Backdrops.Keys from stack in Stacks select (palette, stack.Layers, stack.Ratio)];

    [Fact]
    public void Every_palette_has_the_same_keys() => WpfThread.Run(() =>
    {
        var keys = Keys(Load("Light"));
        Assert.NotEmpty(keys);
        Assert.Equal(keys, Keys(Load("Dark")));
        Assert.Equal(keys, Keys(Load("HighContrast")));
    });

    [Theory]
    [MemberData(nameof(Pairs))]
    public void What_is_read_stands_out(string palette, string layers, double ratio) => WpfThread.Run(() =>
    {
        var colors = Load(palette);
        var stack = layers.Split(' ').Select(key => ((SolidColorBrush)colors["Brush." + key]).Color).ToList();
        Assert.All(Backdrops[palette], backdrop =>
        {
            var below = stack.SkipLast(1).Aggregate((Color)ColorConverter.ConvertFromString(backdrop), Blend);
            var contrast = Contrast(Blend(below, stack[^1]), below);
            Assert.True(contrast >= ratio, $"{contrast:0.00}:1 on {backdrop}, {ratio}:1 is needed.");
        });
    });

    private static ResourceDictionary Load(string palette) =>
        new() { Source = new Uri($"pack://application:,,,/DesktopKit.UI;component/Themes/Palettes/{palette}.xaml") };

    private static List<string> Keys(ResourceDictionary palette) => [.. palette.Keys.Cast<string>().Order(StringComparer.Ordinal)];

    private static Color Blend(Color below, Color above)
    {
        var alpha = above.A / 255.0;
        return Color.FromRgb(Mix(below.R, above.R), Mix(below.G, above.G), Mix(below.B, above.B));

        byte Mix(byte from, byte to) => (byte)Math.Round((to * alpha) + (from * (1 - alpha)));
    }

    private static double Contrast(Color a, Color b)
    {
        var (lighter, darker) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(Color color) =>
        (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));

    private static double Linear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
