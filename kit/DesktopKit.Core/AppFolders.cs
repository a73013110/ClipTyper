namespace DesktopKit.Core;

/// <summary>Where an app keeps its files.</summary>
/// <param name="Roaming">Follows the user to other computers of a domain, as settings should.</param>
/// <param name="Local">Stays on this computer, as logs should.</param>
public sealed record AppFolders(string Roaming, string Local)
{
    public string SettingsFile => Path.Combine(Roaming, "settings.json");

    public string LogFile => Path.Combine(Local, "logs", "app.log");

    /// <summary><c>%APPDATA%\{name}</c> and <c>%LOCALAPPDATA%\{name}</c> on Windows.</summary>
    public static AppFolders For(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new AppFolders(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), name));
    }
}
