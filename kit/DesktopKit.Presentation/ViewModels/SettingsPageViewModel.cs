using System.Runtime.CompilerServices;
using System.Security;
using DesktopKit.Core.Desktop;
using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>
/// The settings page of an app, which adds a property per setting of its own. Each property reads from and writes to
/// <see cref="SettingsService{TSettings}"/>, which sanitizes and saves the change, so the page never holds a copy of the
/// settings that could drift from the saved ones.
/// </summary>
public abstract class SettingsPageViewModel<TSettings> : PageViewModel, ISettingsPageViewModel
    where TSettings : class, IAppSettings<TSettings>, new()
{
    private readonly SettingsService<TSettings> _settings;
    private readonly HotkeyManager _hotkeys;
    private readonly ILoginStartup _loginStartup;
    private readonly StatusService _status;
    private readonly List<HotkeySettingViewModel> _hotkeySettings = [];

    protected SettingsPageViewModel(
        SettingsService<TSettings> settings, HotkeyManager hotkeys, ILoginStartup loginStartup, StatusService status)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _loginStartup = loginStartup ?? throw new ArgumentNullException(nameof(loginStartup));
        _status = status ?? throw new ArgumentNullException(nameof(status));

        // A change from anywhere, including a value the sanitizer corrected, refreshes every field.
        _settings.Changed += (_, _) => Refresh();
    }

    public override string Id => "Settings";

    public override string Title => KitStrings.Settings_Title;

    public override string Icon => Glyphs.Settings;

    public IReadOnlyList<ChoiceOption<ThemePreference>> Themes { get; } =
    [
        new(ThemePreference.System, KitStrings.Theme_System),
        new(ThemePreference.Light, KitStrings.Theme_Light),
        new(ThemePreference.Dark, KitStrings.Theme_Dark),
    ];

    public ThemePreference Theme
    {
        get => Current.Theme;
        set => Update(s => s.WithTheme(value));
    }

    /// <summary>Kept by the system rather than in the settings file, so it is always asked for afresh.</summary>
    public bool StartsAtLogin
    {
        get => _loginStartup.IsEnabled;
        set
        {
            try
            {
                _loginStartup.SetEnabled(value);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                _status.Report(KitStrings.Status_LoginStartupNotChanged.Format(ex.Message));
            }

            OnPropertyChanged();
        }
    }

    protected TSettings Current => _settings.Current;

    /// <summary>The user can change starting at login in Windows too, so the fields are read again each time.</summary>
    protected override void OnOpening() => Refresh();

    /// <summary>
    /// Applies a change. When the sanitized result equals the current settings (e.g. an out-of-range value clamped back to
    /// the same number), no change event fires, so the edited field is refreshed here to show the value that applies.
    /// </summary>
    protected void Update(Func<TSettings, TSettings> change, [CallerMemberName] string? property = null)
    {
        if (!_settings.Update(change))
        {
            OnPropertyChanged(property);
        }
    }

    /// <summary>A hotkey on this page; no two of them can have the same keys.</summary>
    protected HotkeySettingViewModel AddHotkey(Func<TSettings, Hotkey> read, Func<TSettings, Hotkey, TSettings> write)
    {
        HotkeySettingViewModel? setting = null;
        setting = new HotkeySettingViewModel(
            _hotkeys,
            _status,
            () => read(Current),
            hotkey => _settings.Update(current => write(current, hotkey)),
            hotkey => _hotkeySettings.Exists(other => other != setting && other.Hotkey == hotkey));
        _hotkeySettings.Add(setting);
        return setting;
    }

    private void Refresh()
    {
        OnPropertyChanged(string.Empty);
        _hotkeySettings.ForEach(setting => setting.Refresh());
    }
}
