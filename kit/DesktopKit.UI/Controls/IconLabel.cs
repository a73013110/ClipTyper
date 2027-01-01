using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DesktopKit.UI.Controls;

/// <summary>
/// An icon and a text beside it, for the content of a button. Both take the color of the button, unless <see cref="Foreground"/>
/// gives them one. Name the button too (<c>AutomationProperties.Name</c>), as screen readers do not look inside its content.
/// </summary>
public sealed partial class IconLabel : StackPanel
{
    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(IconLabel),
            new PropertyMetadata(string.Empty, (d, e) => ((IconLabel)d)._icon.Glyph = (string)e.NewValue));

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(IconLabel),
            new PropertyMetadata(string.Empty, (d, e) => ((IconLabel)d)._text.Text = (string)e.NewValue));

    public static readonly DependencyProperty ForegroundProperty =
        DependencyProperty.Register(nameof(Foreground), typeof(Brush), typeof(IconLabel), new PropertyMetadata(null, OnForegroundChanged));

    private readonly FontIcon _icon = new() { FontSize = 16 };
    private readonly TextBlock _text = new() { VerticalAlignment = VerticalAlignment.Center };

    public IconLabel()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 8;
        Children.Add(_icon);
        Children.Add(_text);
    }

    /// <summary>A character of the icon font.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Brush? Foreground
    {
        get => (Brush?)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var label = (IconLabel)d;
        if (e.NewValue is Brush brush)
        {
            label._icon.Foreground = brush;
            label._text.Foreground = brush;
        }
        else
        {
            label._icon.ClearValue(IconElement.ForegroundProperty);
            label._text.ClearValue(TextBlock.ForegroundProperty);
        }
    }
}
