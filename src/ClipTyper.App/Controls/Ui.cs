using System.Windows;
using System.Windows.Media;

namespace ClipTyper.App.Controls;

/// <summary>
/// Attached properties read by the shared control templates in Themes/Controls.xaml, so one template serves
/// every variant of a control instead of one copied template per variant.
/// </summary>
public static class Ui
{
    /// <summary>Glyph from the icon font shown before a button's content.</summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.RegisterAttached("Icon", typeof(string), typeof(Ui), new FrameworkPropertyMetadata(null));

    /// <summary>Hint shown in an empty text box.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached("Placeholder", typeof(string), typeof(Ui), new FrameworkPropertyMetadata(null));

    /// <summary>Unit shown after a text box's value, such as "ms".</summary>
    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.RegisterAttached("Suffix", typeof(string), typeof(Ui), new FrameworkPropertyMetadata(null));

    /// <summary>Background of a button while the pointer is over it.</summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.RegisterAttached("HoverBackground", typeof(Brush), typeof(Ui), new FrameworkPropertyMetadata(null));

    /// <summary>Background of a button while it is pressed.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.RegisterAttached("PressedBackground", typeof(Brush), typeof(Ui), new FrameworkPropertyMetadata(null));

    public static string? GetIcon(DependencyObject element) => (string?)element.GetValue(IconProperty);

    public static void SetIcon(DependencyObject element, string? value) => element.SetValue(IconProperty, value);

    public static string? GetPlaceholder(DependencyObject element) => (string?)element.GetValue(PlaceholderProperty);

    public static void SetPlaceholder(DependencyObject element, string? value) => element.SetValue(PlaceholderProperty, value);

    public static string? GetSuffix(DependencyObject element) => (string?)element.GetValue(SuffixProperty);

    public static void SetSuffix(DependencyObject element, string? value) => element.SetValue(SuffixProperty, value);

    public static Brush? GetHoverBackground(DependencyObject element) => (Brush?)element.GetValue(HoverBackgroundProperty);

    public static void SetHoverBackground(DependencyObject element, Brush? value) => element.SetValue(HoverBackgroundProperty, value);

    public static Brush? GetPressedBackground(DependencyObject element) => (Brush?)element.GetValue(PressedBackgroundProperty);

    public static void SetPressedBackground(DependencyObject element, Brush? value) => element.SetValue(PressedBackgroundProperty, value);
}
