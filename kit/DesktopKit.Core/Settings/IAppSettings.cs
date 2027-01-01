namespace DesktopKit.Core.Settings;

/// <summary>
/// The settings of an app: an immutable record whose every value has a default. Each app defines its own; this is what
/// storing, changing and applying them needs to know.
/// </summary>
/// <typeparam name="TSelf">The record itself.</typeparam>
public interface IAppSettings<TSelf>
    where TSelf : class, IAppSettings<TSelf>, new()
{
    ThemePreference Theme { get; }

    TSelf WithTheme(ThemePreference theme);

    /// <summary>The same settings with every value that cannot be used replaced by the nearest one that can.</summary>
    TSelf Sanitized();
}
