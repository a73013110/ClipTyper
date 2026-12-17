namespace ClipTyper.Core.Settings;

/// <summary>Persists <see cref="AppSettings"/>. Implementations decide where and how.</summary>
public interface ISettingsStore
{
    /// <summary>Returns the saved settings, sanitized, or the defaults when nothing usable is saved.</summary>
    AppSettings Load();

    /// <summary>Saves <paramref name="settings"/>. Throws when the settings cannot be written.</summary>
    void Save(AppSettings settings);
}
