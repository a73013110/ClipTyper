using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>One global hotkey on a settings page: shows it and records a new combination for it.</summary>
public sealed partial class HotkeySettingViewModel : ObservableObject
{
    private readonly HotkeyManager _hotkeys;
    private readonly StatusService _status;
    private readonly Func<Hotkey> _read;
    private readonly Action<Hotkey> _write;
    private readonly Func<Hotkey, bool> _isTaken;
    private IDisposable? _suspension;

    /// <param name="read">Reads this hotkey from the settings.</param>
    /// <param name="write">Changes it in the settings.</param>
    /// <param name="isTaken">Whether another hotkey of this app has the combination.</param>
    public HotkeySettingViewModel(
        HotkeyManager hotkeys, StatusService status, Func<Hotkey> read, Action<Hotkey> write, Func<Hotkey, bool> isTaken)
    {
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _read = read ?? throw new ArgumentNullException(nameof(read));
        _write = write ?? throw new ArgumentNullException(nameof(write));
        _isTaken = isTaken ?? throw new ArgumentNullException(nameof(isTaken));
    }

    public Hotkey Hotkey => _read();

    /// <summary>The hotkey's keys, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string> Keys => Hotkey.GetKeyLabels();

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

    /// <summary>Call when the settings have changed.</summary>
    internal void Refresh() => OnPropertyChanged(nameof(Keys));

    /// <summary>Sets the hotkey from a combination the user pressed, and ends recording when it can be used.</summary>
    [RelayCommand]
    private void Record(KeyCombination keys)
    {
        if (!Hotkey.TryCreate(keys.Modifiers, keys.VirtualKey, out var hotkey))
        {
            _status.Report(KitStrings.Status_HotkeyUnsupported);
            return;
        }

        if (_isTaken(hotkey))
        {
            _status.Report(KitStrings.Status_HotkeyInUse.Format(hotkey));
            return;
        }

        _write(hotkey);
        _status.Report(KitStrings.Status_HotkeySet.Format(hotkey));
        IsRecording = false;
    }
}
