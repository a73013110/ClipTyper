using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>One global hotkey on the settings page: shows it and records a new combination for it.</summary>
public sealed partial class HotkeySettingViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly HotkeyService _hotkeys;
    private readonly StatusService _status;
    private readonly Func<AppSettings, Hotkey> _read;
    private readonly Func<AppSettings, Hotkey, AppSettings> _write;
    private IDisposable? _suspension;

    /// <param name="read">Reads this hotkey from the settings.</param>
    /// <param name="write">The settings with this hotkey replaced.</param>
    public HotkeySettingViewModel(
        SettingsService settings,
        HotkeyService hotkeys,
        StatusService status,
        Func<AppSettings, Hotkey> read,
        Func<AppSettings, Hotkey, AppSettings> write)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _read = read ?? throw new ArgumentNullException(nameof(read));
        _write = write ?? throw new ArgumentNullException(nameof(write));
        _settings.Changed += (_, _) => OnPropertyChanged(nameof(Keys));
    }

    /// <summary>The hotkey's keys, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string> Keys => _read(_settings.Current).GetKeyLabels();

    /// <summary>
    /// <see langword="true"/> while the user records a new combination. The hotkeys are released meanwhile, so pressing one
    /// records it instead of using it; setting this back to <see langword="false"/> registers them again.
    /// </summary>
    public bool IsRecording
    {
        get => _suspension is not null;
        set
        {
            if (value == IsRecording)
            {
                return;
            }

            if (value)
            {
                _suspension = _hotkeys.Suspend();
            }
            else
            {
                _suspension!.Dispose();
                _suspension = null;
            }

            OnPropertyChanged();
        }
    }

    /// <summary>Sets the hotkey from a combination the user pressed, and ends recording when it can be used.</summary>
    [RelayCommand]
    private void Record(KeyCombination keys)
    {
        if (!Hotkey.TryCreate(keys.Modifiers, keys.VirtualKey, out var hotkey))
        {
            _status.Report(Strings.Status_HotkeyUnsupported);
            return;
        }

        var changed = _write(_settings.Current, hotkey);
        if (changed.Hotkey == changed.ResumeHotkey)
        {
            _status.Report(Strings.Status_HotkeyInUse.Format(hotkey));
            return;
        }

        _ = _settings.Update(current => _write(current, hotkey));
        _status.Report(Strings.Status_HotkeySet.Format(hotkey));
        IsRecording = false;
    }
}
