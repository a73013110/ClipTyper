using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;

namespace StarterApp.Core.Settings;

/// <remarks>
/// Settings types use settable properties so the JSON source generator keeps the defaults of values missing from
/// the file (it would reset init-only properties to zero). Treat instances as values: change them with <c>with</c>.
/// </remarks>
public sealed record AppSettings : IAppSettings<AppSettings>
{
    public const int MaxNameLength = 40;

    public static Hotkey DefaultShowHotkey { get; } = Hotkey.Parse("Ctrl+Alt+Space");

    public ThemePreference Theme { get; set; }

    /// <summary>Brings the window forward from anywhere.</summary>
    public Hotkey ShowHotkey { get; set; } = DefaultShowHotkey;

    /// <summary>Whom the home page greets; empty for nobody in particular.</summary>
    public string UserName { get; set; } = string.Empty;

    public AppSettings WithTheme(ThemePreference theme) => this with { Theme = theme };

    public AppSettings Sanitized()
    {
        var name = (UserName ?? string.Empty).Trim();
        return this with
        {
            Theme = Enum.IsDefined(Theme) ? Theme : ThemePreference.System,
            ShowHotkey = ShowHotkey.IsValid ? ShowHotkey : DefaultShowHotkey,
            UserName = name.Length <= MaxNameLength ? name : name[..MaxNameLength],
        };
    }
}
