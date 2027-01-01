namespace DesktopKit.Core.Settings;

/// <summary>The colors the user wants. A high-contrast theme set in the system always comes first.</summary>
public enum ThemePreference
{
    /// <summary>Light or dark, whichever the system uses for apps.</summary>
    System,
    Light,
    Dark,
}
