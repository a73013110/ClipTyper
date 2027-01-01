using CommunityToolkit.Mvvm.ComponentModel;
using DesktopKit.Core;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using StarterApp.Core.Settings;
using StarterApp.Presentation.Resources;

namespace StarterApp.Presentation.ViewModels;

/// <summary>The main window: pages, the hotkey hint and the status line.</summary>
public sealed class ShellViewModel : ObservableObject, IShellViewModel
{
    private readonly AppInfo _app;
    private readonly SettingsService<AppSettings> _settings;
    private readonly HotkeyBinding _show;

    public ShellViewModel(
        PageNavigator navigator,
        StatusService status,
        HotkeyManager hotkeys,
        WindowService window,
        SettingsService<AppSettings> settings,
        AppInfo app)
    {
        ArgumentNullException.ThrowIfNull(hotkeys);
        ArgumentNullException.ThrowIfNull(window);
        Navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        Status = status ?? throw new ArgumentNullException(nameof(status));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _show = hotkeys.Bind(window.Show);
        _settings.Changed += (_, _) => OnSettingsChanged();
    }

    public PageNavigator Navigator { get; }

    public StatusService Status { get; }

    public IReadOnlyList<string> HotkeyKeys => _settings.Current.ShowHotkey.GetKeyLabels();

    public string TrayToolTip => Strings.Tray_ToolTip.Format(_app.Name, _settings.Current.ShowHotkey);

    /// <summary>Registers the hotkey and keeps it as the settings say.</summary>
    public void Start() => _show.Hotkey = _settings.Current.ShowHotkey;

    private void OnSettingsChanged()
    {
        Start();
        OnPropertyChanged(nameof(HotkeyKeys));
        OnPropertyChanged(nameof(TrayToolTip));
    }
}
