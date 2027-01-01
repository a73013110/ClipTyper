using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Controls;
using Microsoft.UI.Xaml;

namespace DesktopKit.App.Settings;

/// <summary>Turns starting at sign-in on and off.</summary>
public sealed partial class LoginStartupSettingRow : SettingRow
{
    public static readonly DependencyProperty SettingsProperty =
        DependencyProperty.Register(nameof(Settings), typeof(ISettingsPageViewModel), typeof(LoginStartupSettingRow), new PropertyMetadata(null));

    public LoginStartupSettingRow()
    {
        InitializeComponent();
        Header = KitStrings.Settings_StartsAtLogin;
        Description = KitStrings.Settings_StartsAtLoginDescription;
    }

    /// <summary>The settings page it is on.</summary>
    public ISettingsPageViewModel? Settings
    {
        get => (ISettingsPageViewModel?)GetValue(SettingsProperty);
        set => SetValue(SettingsProperty, value);
    }
}
