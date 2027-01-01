using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Controls;

/// <summary>A hotkey and what it does, for the bar above the home page.</summary>
public sealed partial class HotkeyHint : UserControl
{
    public static readonly DependencyProperty KeysProperty =
        DependencyProperty.Register(nameof(Keys), typeof(object), typeof(HotkeyHint), new PropertyMetadata(null));

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(HotkeyHint), new PropertyMetadata(string.Empty));

    public HotkeyHint() => InitializeComponent();

    /// <summary>The hotkey's keys, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string>? Keys
    {
        get => (IReadOnlyList<string>?)GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
