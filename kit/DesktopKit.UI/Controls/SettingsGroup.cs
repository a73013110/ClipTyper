using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>A titled group of <see cref="SettingRow"/>s, each on its card, close together.</summary>
public partial class SettingsGroup : ItemsControl
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(SettingsGroup), new PropertyMetadata(null));

    public SettingsGroup()
    {
        DefaultStyleKey = typeof(SettingsGroup);
    }

    public string? Header
    {
        get => (string?)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }
}
