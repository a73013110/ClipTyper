using System.Runtime.CompilerServices;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Text;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>
/// The settings page. Each property reads from and writes to <see cref="SettingsService"/>, which sanitizes and saves
/// the change, so the page never holds a copy of the settings that could drift from the saved ones.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly HotkeyService _hotkeys;
    private readonly StatusService _status;
    private IDisposable? _hotkeySuspension;

    public SettingsViewModel(SettingsService settings, HotkeyService hotkeys, StatusService status)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _status = status ?? throw new ArgumentNullException(nameof(status));

        // A change from anywhere, including a value the sanitizer corrected, refreshes every field.
        _settings.Changed += (_, _) => OnPropertyChanged(string.Empty);
    }

    public static IReadOnlyList<InputModeOption> InputModes { get; } =
    [
        new(InputMode.Unicode, Strings.InputMode_Unicode, Strings.InputMode_UnicodeDescription),
        new(InputMode.Keyboard, Strings.InputMode_Keyboard, Strings.InputMode_KeyboardDescription),
    ];

    /// <summary>Keys of the global hotkey, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string> HotkeyKeys => Current.Hotkey.GetKeyLabels();

    /// <summary>
    /// <see langword="true"/> while the user records a new hotkey. The current one is released meanwhile, so pressing it
    /// records it instead of typing; setting this back to <see langword="false"/> registers the hotkey again.
    /// </summary>
    public bool IsRecordingHotkey
    {
        get => _hotkeySuspension is not null;
        set
        {
            if (value == IsRecordingHotkey)
            {
                return;
            }

            if (value)
            {
                _hotkeySuspension = _hotkeys.Suspend();
            }
            else
            {
                _hotkeySuspension!.Dispose();
                _hotkeySuspension = null;
            }

            OnPropertyChanged();
        }
    }

    public int CountdownSeconds
    {
        get => Current.CountdownSeconds;
        set => Update(s => s with { CountdownSeconds = value });
    }

    public InputMode InputMode
    {
        get => Typing.Mode;
        set => UpdateTyping(t => t with { Mode = value });
    }

    /// <summary>The selected mode's explanation, shown under the setting.</summary>
    public string InputModeDescription => InputModes.First(option => option.Mode == InputMode).Description;

    public int MaxLength
    {
        get => Typing.MaxLength;
        set => UpdateTyping(t => t with { MaxLength = value });
    }

    public bool CloseCompletionLists
    {
        get => Typing.CloseCompletionLists;
        set => UpdateTyping(t => t with { CloseCompletionLists = value });
    }

    public int CharDelayMs
    {
        get => Typing.Pacing.CharDelayMs;
        set => UpdatePacing(p => p with { CharDelayMs = value });
    }

    public int NewlineDelayMs
    {
        get => Typing.Pacing.NewlineDelayMs;
        set => UpdatePacing(p => p with { NewlineDelayMs = value });
    }

    public int ChunkSize
    {
        get => Typing.Pacing.ChunkSize;
        set => UpdatePacing(p => p with { ChunkSize = value });
    }

    public int ChunkPauseMs
    {
        get => Typing.Pacing.ChunkPauseMs;
        set => UpdatePacing(p => p with { ChunkPauseMs = value });
    }

    public bool ConvertTabsToSpaces
    {
        get => Typing.Text.ConvertTabsToSpaces;
        set => UpdateText(t => t with { ConvertTabsToSpaces = value });
    }

    public int TabWidth
    {
        get => Typing.Text.TabWidth;
        set => UpdateText(t => t with { TabWidth = value });
    }

    public bool StripLeadingIndentation
    {
        get => Typing.Text.StripLeadingIndentation;
        set => UpdateText(t => t with { StripLeadingIndentation = value });
    }

    public bool TrimTrailingWhitespace
    {
        get => Typing.Text.TrimTrailingWhitespace;
        set => UpdateText(t => t with { TrimTrailingWhitespace = value });
    }

    public bool TrimTrailingNewlines
    {
        get => Typing.Text.TrimTrailingNewlines;
        set => UpdateText(t => t with { TrimTrailingNewlines = value });
    }

    public bool ReplaceNonBreakingSpaces
    {
        get => Typing.Text.ReplaceNonBreakingSpaces;
        set => UpdateText(t => t with { ReplaceNonBreakingSpaces = value });
    }

    public bool ConvertFullWidthToHalfWidth
    {
        get => Typing.Text.ConvertFullWidthToHalfWidth;
        set => UpdateText(t => t with { ConvertFullWidthToHalfWidth = value });
    }

    private AppSettings Current => _settings.Current;

    private TypingOptions Typing => Current.Typing;

    /// <summary>Sets the hotkey from a combination the user pressed, and ends recording when it is valid.</summary>
    [RelayCommand]
    private void RecordHotkey(KeyCombination keys)
    {
        if (!Hotkey.TryCreate(keys.Modifiers, keys.VirtualKey, out var hotkey))
        {
            _status.Report(Strings.Status_HotkeyUnsupported);
            return;
        }

        Update(s => s with { Hotkey = hotkey }, nameof(HotkeyKeys));
        _status.Report(Strings.Status_HotkeySet.Format(hotkey));
        IsRecordingHotkey = false;
    }

    /// <summary>
    /// Applies a change. When the sanitized result equals the current settings (e.g. an out-of-range value clamped back to
    /// the same number), no change event fires, so the edited field is refreshed here to show the value that applies.
    /// </summary>
    private void Update(Func<AppSettings, AppSettings> change, [CallerMemberName] string? property = null)
    {
        if (!_settings.Update(change))
        {
            OnPropertyChanged(property);
        }
    }

    private void UpdateTyping(Func<TypingOptions, TypingOptions> change, [CallerMemberName] string? property = null) =>
        Update(s => s with { Typing = change(s.Typing) }, property);

    private void UpdatePacing(Func<PacingOptions, PacingOptions> change, [CallerMemberName] string? property = null) =>
        UpdateTyping(t => t with { Pacing = change(t.Pacing) }, property);

    private void UpdateText(Func<TextOptions, TextOptions> change, [CallerMemberName] string? property = null) =>
        UpdateTyping(t => t with { Text = change(t.Text) }, property);
}
