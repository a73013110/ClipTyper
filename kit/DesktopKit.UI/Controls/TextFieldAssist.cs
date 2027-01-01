using System.Windows;

namespace DesktopKit.UI.Controls;

/// <summary>Attached properties read by the text field templates (Styles/TextInput.xaml).</summary>
public static class TextFieldAssist
{
    /// <summary>Hint shown while the field is empty.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached("Placeholder", typeof(string), typeof(TextFieldAssist), new FrameworkPropertyMetadata(null));

    /// <summary>Unit shown after the value, such as "ms".</summary>
    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.RegisterAttached("Suffix", typeof(string), typeof(TextFieldAssist), new FrameworkPropertyMetadata(null));

    public static string? GetPlaceholder(DependencyObject element) => (string?)element.GetValue(PlaceholderProperty);

    public static void SetPlaceholder(DependencyObject element, string? value) => element.SetValue(PlaceholderProperty, value);

    public static string? GetSuffix(DependencyObject element) => (string?)element.GetValue(SuffixProperty);

    public static void SetSuffix(DependencyObject element, string? value) => element.SetValue(SuffixProperty, value);
}
