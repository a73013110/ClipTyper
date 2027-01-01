using System.Windows;
using System.Windows.Media;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Attached properties read by the shared button template (Styles/Buttons.xaml), so one template serves every
/// variant instead of one copied template per variant.
/// </summary>
public static class ButtonAssist
{
    /// <summary>Glyph from the icon font shown before the button's content.</summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.RegisterAttached("Icon", typeof(string), typeof(ButtonAssist), new FrameworkPropertyMetadata(null));

    /// <summary>Laid over the background while the pointer is over the button.</summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.RegisterAttached("HoverBackground", typeof(Brush), typeof(ButtonAssist), new FrameworkPropertyMetadata(null));

    /// <summary>Laid over the background while the button is pressed.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.RegisterAttached("PressedBackground", typeof(Brush), typeof(ButtonAssist), new FrameworkPropertyMetadata(null));

    /// <summary>Laid over the background while a toggle button is on.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty =
        DependencyProperty.RegisterAttached("CheckedBackground", typeof(Brush), typeof(ButtonAssist), new FrameworkPropertyMetadata(null));

    public static string? GetIcon(DependencyObject element) => (string?)element.GetValue(IconProperty);

    public static void SetIcon(DependencyObject element, string? value) => element.SetValue(IconProperty, value);

    public static Brush? GetHoverBackground(DependencyObject element) => (Brush?)element.GetValue(HoverBackgroundProperty);

    public static void SetHoverBackground(DependencyObject element, Brush? value) => element.SetValue(HoverBackgroundProperty, value);

    public static Brush? GetPressedBackground(DependencyObject element) => (Brush?)element.GetValue(PressedBackgroundProperty);

    public static void SetPressedBackground(DependencyObject element, Brush? value) => element.SetValue(PressedBackgroundProperty, value);

    public static Brush? GetCheckedBackground(DependencyObject element) => (Brush?)element.GetValue(CheckedBackgroundProperty);

    public static void SetCheckedBackground(DependencyObject element, Brush? value) => element.SetValue(CheckedBackgroundProperty, value);
}
