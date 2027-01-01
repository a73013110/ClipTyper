using System.ComponentModel;
using DesktopKit.Core.Settings;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>What the settings page of every app has, for the rows DesktopKit draws on it.</summary>
public interface ISettingsPageViewModel : INotifyPropertyChanged
{
    ChoiceSettingViewModel<ThemePreference> Theme { get; }

    bool StartsAtLogin { get; set; }
}
