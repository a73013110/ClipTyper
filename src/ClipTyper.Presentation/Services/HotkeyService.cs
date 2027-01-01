using System.ComponentModel;
using ClipTyper.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Services;

namespace ClipTyper.Presentation.Services;

/// <summary>
/// ClipTyper's global hotkeys, as the settings say: one types the clipboard, one resumes an interrupted text. The second is
/// registered only while there is something to resume, so it stays out of other programs' way the rest of the time.
/// </summary>
public sealed partial class HotkeyService : ObservableObject, IDisposable
{
    private readonly SettingsService<AppSettings> _settings;
    private readonly TypingService _typing;
    private readonly HotkeyBinding _type;
    private readonly HotkeyBinding _resume;
    private bool _started;

    public HotkeyService(HotkeyManager hotkeys, SettingsService<AppSettings> settings, TypingService typing)
    {
        ArgumentNullException.ThrowIfNull(hotkeys);
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _typing = typing ?? throw new ArgumentNullException(nameof(typing));
        _type = hotkeys.Bind(() => _ = _typing.ToggleClipboardTypingAsync());
        _resume = hotkeys.Bind(() => _ = _typing.ResumeAsync());
        _resume.RegisteredChanged += (_, _) => ActiveResumeHotkey = _resume.Registered;
    }

    /// <summary>The hotkey that resumes the interrupted text; <see langword="null"/> while pressing it would do nothing.</summary>
    [ObservableProperty]
    public partial Hotkey? ActiveResumeHotkey { get; private set; }

    /// <summary>Registers the hotkeys from the settings and starts reacting to them.</summary>
    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        _settings.Changed += OnSettingsChanged;
        _typing.PropertyChanged += OnTypingPropertyChanged;
        Apply();
    }

    public void Dispose()
    {
        if (_started)
        {
            _started = false;
            _settings.Changed -= OnSettingsChanged;
            _typing.PropertyChanged -= OnTypingPropertyChanged;
            Apply();
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => Apply();

    private void OnTypingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TypingService.CanResume))
        {
            Apply();
        }
    }

    private void Apply()
    {
        _type.Hotkey = _started ? _settings.Current.Hotkey : null;
        _resume.Hotkey = _started && _typing.CanResume ? _settings.Current.ResumeHotkey : null;
    }
}
