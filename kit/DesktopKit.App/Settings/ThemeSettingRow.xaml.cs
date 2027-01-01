using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Controls;
using Microsoft.UI.Xaml;

namespace DesktopKit.App.Settings;

/// <summary>Lets the user pick light, dark or what Windows uses.</summary>
public sealed partial class ThemeSettingRow : SettingRow
{
    public static readonly DependencyProperty SettingsProperty =
        DependencyProperty.Register(nameof(Settings), typeof(ISettingsPageViewModel), typeof(ThemeSettingRow), new PropertyMetadata(null));

    public ThemeSettingRow()
    {
        InitializeComponent();
        Header = KitStrings.Settings_Theme;
        Description = KitStrings.Settings_ThemeDescription;
    }

    /// <summary>The settings page it is on.</summary>
    public ISettingsPageViewModel? Settings
    {
        get => (ISettingsPageViewModel?)GetValue(SettingsProperty);
        set => SetValue(SettingsProperty, value);
    }
}
