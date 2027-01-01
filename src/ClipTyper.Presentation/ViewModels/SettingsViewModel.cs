using System.Runtime.CompilerServices;
using System.Security;
using ClipTyper.Core.Desktop;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Text;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>
/// The settings page. Each property reads from and writes to <see cref="SettingsService"/>, which sanitizes and saves
/// the change, so the page never holds a copy of the settings that could drift from the saved ones.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly ILoginStartup _loginStartup;
    private readonly StatusService _status;

    public SettingsViewModel(SettingsService settings, HotkeyService hotkeys, ILoginStartup loginStartup, StatusService status)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _loginStartup = loginStartup ?? throw new ArgumentNullException(nameof(loginStartup));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        TypeHotkey = new(settings, hotkeys, status, s => s.Hotkey, (s, hotkey) => s with { Hotkey = hotkey });
        ResumeHotkey = new(settings, hotkeys, status, s => s.ResumeHotkey, (s, hotkey) => s with { ResumeHotkey = hotkey });

        // A change from anywhere, including a value the sanitizer corrected, refreshes every field.
        _settings.Changed += (_, _) => Refresh();
    }

    public static IReadOnlyList<ChoiceOption<ThemePreference>> Themes { get; } =
    [
        new(ThemePreference.System, Strings.Theme_System),
        new(ThemePreference.Light, Strings.Theme_Light),
        new(ThemePreference.Dark, Strings.Theme_Dark),
    ];

    public static IReadOnlyList<ChoiceOption<InputMode>> InputModes { get; } =
    [
        new(InputMode.Unicode, Strings.InputMode_Unicode, Strings.InputMode_UnicodeDescription),
        new(InputMode.Keyboard, Strings.InputMode_Keyboard, Strings.InputMode_KeyboardDescription),
    ];

    /// <summary>Types the clipboard.</summary>
    public HotkeySettingViewModel TypeHotkey { get; }

    /// <summary>Resumes an interrupted text.</summary>
    public HotkeySettingViewModel ResumeHotkey { get; }

    public ThemePreference Theme
    {
        get => Current.Theme;
        set => Update(s => s with { Theme = value });
    }

    public bool ShowProgressOverlay
    {
        get => Current.ShowProgressOverlay;
        set => Update(s => s with { ShowProgressOverlay = value });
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
                _status.Report(Strings.Status_LoginStartupNotChanged.Format(ex.Message));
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
    public string? InputModeDescription => InputModes.First(option => option.Value == InputMode).Description;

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

    /// <summary>Reads every field again. Call when the page is shown: the user can change starting at login in Windows too.</summary>
    public void Refresh() => OnPropertyChanged(string.Empty);

    private AppSettings Current => _settings.Current;

    private TypingOptions Typing => Current.Typing;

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
