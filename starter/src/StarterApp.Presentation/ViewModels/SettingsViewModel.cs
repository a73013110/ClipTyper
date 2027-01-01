using DesktopKit.Core.Desktop;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using StarterApp.Core.Settings;

namespace StarterApp.Presentation.ViewModels;

/// <summary>The settings page: what every app has (<see cref="SettingsPageViewModel{TSettings}"/>) and this one's own.</summary>
public sealed class SettingsViewModel : SettingsPageViewModel<AppSettings>
{
    public SettingsViewModel(
        SettingsService<AppSettings> settings, HotkeyManager hotkeys, ILoginStartup loginStartup, StatusService status)
        : base(settings, hotkeys, loginStartup, status) =>
        ShowHotkey = AddHotkey(s => s.ShowHotkey, (s, hotkey) => s with { ShowHotkey = hotkey });

    /// <summary>Brings the window forward.</summary>
    public HotkeySettingViewModel ShowHotkey { get; }

    public string UserName
    {
        get => Current.UserName;
        set => Update(s => s with { UserName = value });
    }
}
