using Microsoft.UI.Xaml;

namespace DesktopKit.UI.Controls;

/// <summary>
/// An icon on a softly tinted square, in the accent color unless its tone says otherwise. Decorative: screen readers skip it.
/// The style <c>IconBadge.Large</c> is for one that stands on its own.
/// </summary>
public sealed partial class IconBadge : TonedControl
{
    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(IconBadge), new PropertyMetadata(string.Empty));

    public IconBadge() => DefaultStyleKey = typeof(IconBadge);

    /// <summary>A character of the icon font.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }
}
