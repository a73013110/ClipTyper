using ClipTyper.Core.Desktop;
using ClipTyper.Core.Input;
using ClipTyper.Presentation.Resources;

namespace ClipTyper.Presentation.Services;

/// <summary>
/// Keeps the global hotkey registered as the settings say, and makes it type the clipboard. While the user records a
/// new combination the hotkey is released, so pressing the current one records it instead of typing.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private readonly IGlobalHotkey _hotkey;
    private readonly SettingsService _settings;
    private readonly TypingService _typing;
    private readonly StatusService _status;
    private Hotkey? _requested;
    private int _suspensions;
    private bool _started;

    public HotkeyService(IGlobalHotkey hotkey, SettingsService settings, TypingService typing, StatusService status)
    {
        _hotkey = hotkey ?? throw new ArgumentNullException(nameof(hotkey));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _typing = typing ?? throw new ArgumentNullException(nameof(typing));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    /// <summary>Registers the hotkey from the settings and starts reacting to it.</summary>
    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        _hotkey.Pressed += OnPressed;
        _settings.Changed += OnSettingsChanged;
        Register();
    }

    /// <summary>Releases the hotkey until the returned object is disposed; then the hotkey from the settings is registered.</summary>
    public IDisposable Suspend()
    {
        if (_suspensions++ == 0)
        {
            _hotkey.Unregister();
        }

        return new Suspension(this);
    }

    public void Dispose()
    {
        if (_started)
        {
            _hotkey.Pressed -= OnPressed;
            _settings.Changed -= OnSettingsChanged;
            _hotkey.Unregister();
            _started = false;
        }
    }

    private void Resume()
    {
        if (--_suspensions == 0)
        {
            Register();
        }
    }

    private void OnPressed(object? sender, EventArgs e) => _ = _typing.ToggleClipboardTypingAsync();

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        // Only a new combination is worth another attempt; other settings leave the hotkey (and its status) alone.
        if (_settings.Current.Hotkey != _requested)
        {
            Register();
        }
    }

    private void Register()
    {
        if (!_started || _suspensions > 0)
        {
            return;
        }

        var hotkey = _settings.Current.Hotkey;
        _requested = hotkey;
        if (!_hotkey.Register(hotkey))
        {
            _status.Report(Strings.Status_HotkeyUnavailable.Format(hotkey));
        }
    }

    private sealed class Suspension(HotkeyService owner) : IDisposable
    {
        private HotkeyService? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Resume();
    }
}
