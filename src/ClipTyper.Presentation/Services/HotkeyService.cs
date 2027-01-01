using System.ComponentModel;
using ClipTyper.Core.Desktop;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClipTyper.Presentation.Services;

/// <summary>
/// Keeps the global hotkeys registered as the settings say: one types the clipboard, one resumes an interrupted text.
/// The second is registered only while there is something to resume, so it stays out of other programs' way the rest of
/// the time. While the user records a new combination all are released, so pressing one records it instead of using it.
/// </summary>
public sealed partial class HotkeyService : ObservableObject, IDisposable
{
    private readonly IGlobalHotkeys _hotkeys;
    private readonly SettingsService _settings;
    private readonly TypingService _typing;
    private readonly StatusService _status;
    private readonly Binding _type;
    private readonly Binding _resume;
    private int _suspensions;
    private bool _started;

    public HotkeyService(IGlobalHotkeys hotkeys, SettingsService settings, TypingService typing, StatusService status)
    {
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _typing = typing ?? throw new ArgumentNullException(nameof(typing));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _type = new Binding(s => s.Hotkey, () => _ = _typing.ToggleClipboardTypingAsync());
        _resume = new Binding(s => s.ResumeHotkey, () => _ = _typing.ResumeAsync());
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

    /// <summary>Releases the hotkeys until the returned object is disposed; then those from the settings are registered.</summary>
    public IDisposable Suspend()
    {
        _suspensions++;
        Apply();
        return new Suspension(this);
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

    private void EndSuspension()
    {
        _suspensions--;
        Apply();
    }

    /// <summary>Registers and releases whatever differs from what should be registered now.</summary>
    private void Apply()
    {
        var isOn = _started && _suspensions == 0;
        Apply(_type, isOn);
        Apply(_resume, isOn && _typing.CanResume);
        ActiveResumeHotkey = _resume.Registered;
    }

    private void Apply(Binding binding, bool isNeeded)
    {
        var hotkey = binding.Select(_settings.Current);
        if (!binding.Apply(_hotkeys, isNeeded ? hotkey : null))
        {
            _status.Report(Strings.Status_HotkeyUnavailable.Format(hotkey));
        }
    }

    /// <summary>One hotkey of the settings and what it does.</summary>
    private sealed class Binding(Func<AppSettings, Hotkey> select, Action pressed)
    {
        private Hotkey? _requested;
        private IDisposable? _registration;

        public Func<AppSettings, Hotkey> Select { get; } = select;

        public Hotkey? Registered => _registration is null ? null : _requested;

        /// <summary>
        /// Replaces the registered hotkey with <paramref name="hotkey"/>, or releases it for <see langword="null"/>. Asking
        /// for the same one again does nothing: it is registered already, or was refused, which a retry would not change.
        /// </summary>
        /// <returns><see langword="false"/> when the hotkey was refused just now.</returns>
        public bool Apply(IGlobalHotkeys hotkeys, Hotkey? hotkey)
        {
            if (hotkey == _requested)
            {
                return true;
            }

            _registration?.Dispose();
            _requested = hotkey;
            _registration = hotkey is { } wanted ? hotkeys.Register(wanted, pressed) : null;
            return hotkey is null || _registration is not null;
        }
    }

    private sealed class Suspension(HotkeyService owner) : IDisposable
    {
        private HotkeyService? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.EndSuspension();
    }
}
