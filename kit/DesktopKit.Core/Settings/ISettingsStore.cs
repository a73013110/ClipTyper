namespace DesktopKit.Core.Settings;

/// <summary>Persists an app's settings. Implementations decide where and how.</summary>
public interface ISettingsStore<TSettings>
    where TSettings : class, IAppSettings<TSettings>, new()
{
    /// <summary>Returns the saved settings, sanitized, or the defaults when nothing usable is saved. Never throws.</summary>
    SettingsLoad<TSettings> Load();

    /// <summary>Saves <paramref name="settings"/>. Throws when they cannot be written; what was saved before is then intact.</summary>
    void Save(TSettings settings);
}

/// <summary>What <see cref="ISettingsStore{TSettings}.Load"/> found.</summary>
/// <param name="Problem">Why saved settings could not be used; <see langword="null"/> when they were, or none were saved.</param>
public sealed record SettingsLoad<TSettings>(TSettings Settings, SettingsProblem? Problem = null);

/// <param name="Cause">What went wrong.</param>
/// <param name="Line">The line of the file that cannot be read, counted from 1, if it is known.</param>
/// <param name="Backup">Where the unusable file is kept; <see langword="null"/> while it is still in its place.</param>
public sealed record SettingsProblem(Exception Cause, long? Line, string? Backup);
