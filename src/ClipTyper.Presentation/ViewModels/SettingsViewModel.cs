using System.Runtime.CompilerServices;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Text;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using DesktopKit.Core.Desktop;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>The settings page: what every app has (<see cref="SettingsPageViewModel{TSettings}"/>) and ClipTyper's own.</summary>
public sealed class SettingsViewModel : SettingsPageViewModel<AppSettings>
{
    public SettingsViewModel(
        SettingsService<AppSettings> settings, HotkeyManager hotkeys, ILoginStartup loginStartup, StatusService status)
        : base(settings, hotkeys, loginStartup, status)
    {
        TypeHotkey = AddHotkey(s => s.Hotkey, (s, hotkey) => s with { Hotkey = hotkey });
        ResumeHotkey = AddHotkey(s => s.ResumeHotkey, (s, hotkey) => s with { ResumeHotkey = hotkey });
    }

    public static IReadOnlyList<ChoiceOption<InputMode>> InputModes { get; } =
    [
        new(InputMode.Unicode, Strings.InputMode_Unicode, Strings.InputMode_UnicodeDescription),
        new(InputMode.Keyboard, Strings.InputMode_Keyboard, Strings.InputMode_KeyboardDescription),
    ];

    /// <summary>Types the clipboard.</summary>
    public HotkeySettingViewModel TypeHotkey { get; }

    /// <summary>Resumes an interrupted text.</summary>
    public HotkeySettingViewModel ResumeHotkey { get; }

    public bool ShowProgressOverlay
    {
        get => Current.ShowProgressOverlay;
        set => Update(s => s with { ShowProgressOverlay = value });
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

    private TypingOptions Typing => Current.Typing;

    private void UpdateTyping(Func<TypingOptions, TypingOptions> change, [CallerMemberName] string? property = null) =>
        Update(s => s with { Typing = change(s.Typing) }, property);

    private void UpdatePacing(Func<PacingOptions, PacingOptions> change, [CallerMemberName] string? property = null) =>
        UpdateTyping(t => t with { Pacing = change(t.Pacing) }, property);

    private void UpdateText(Func<TextOptions, TextOptions> change, [CallerMemberName] string? property = null) =>
        UpdateTyping(t => t with { Text = change(t.Text) }, property);
}
