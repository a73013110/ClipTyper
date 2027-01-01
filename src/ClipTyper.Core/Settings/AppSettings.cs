using ClipTyper.Core.Typing;
using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;

namespace ClipTyper.Core.Settings;

/// <remarks>
/// Settings types use settable properties so the JSON source generator keeps the defaults of values missing from
/// the file (it would reset init-only properties to zero). Treat instances as values: change them with <c>with</c>.
/// </remarks>
public sealed record AppSettings : IAppSettings<AppSettings>
{
    public const int MaxCountdownSeconds = 30;

    public static Hotkey DefaultHotkey { get; } = Hotkey.Parse("Ctrl+Shift+V");

    public static Hotkey DefaultResumeHotkey { get; } = Hotkey.Parse("Ctrl+Alt+V");

    /// <summary>Types the clipboard.</summary>
    public Hotkey Hotkey { get; set; } = DefaultHotkey;

    /// <summary>Types the rest of an interrupted text. Always differs from <see cref="Hotkey"/>.</summary>
    public Hotkey ResumeHotkey { get; set; } = DefaultResumeHotkey;

    public ThemePreference Theme { get; set; }

    /// <summary>Show progress and the reason for a stop in a small window that floats above the others.</summary>
    public bool ShowProgressOverlay { get; set; } = true;

    /// <summary>Seconds between "send" in the editor and the first character, to switch to the target window.</summary>
    public int CountdownSeconds { get; set; } = 3;

    public TypingOptions Typing { get; set; } = new();

    public AppSettings WithTheme(ThemePreference theme) => this with { Theme = theme };

    public AppSettings Sanitized()
    {
        var hotkey = Hotkey.IsValid ? Hotkey : DefaultHotkey;
        return this with
        {
            Hotkey = hotkey,
            ResumeHotkey = ResumeHotkey.IsValid && ResumeHotkey != hotkey ? ResumeHotkey
                : hotkey != DefaultResumeHotkey ? DefaultResumeHotkey
                : DefaultHotkey,
            Theme = Enum.IsDefined(Theme) ? Theme : ThemePreference.System,
            CountdownSeconds = Math.Clamp(CountdownSeconds, 0, MaxCountdownSeconds),
            Typing = (Typing ?? new()).Sanitized(),
        };
    }
}
