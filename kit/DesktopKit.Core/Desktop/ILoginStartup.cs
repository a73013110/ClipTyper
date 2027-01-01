namespace DesktopKit.Core.Desktop;

/// <summary>
/// Whether the system starts this app when the user signs in. The system keeps the answer (the user can change it there
/// too), so the app asks instead of storing a copy in its own settings.
/// </summary>
public interface ILoginStartup
{
    bool IsEnabled { get; }

    /// <summary>Turns starting at login on or off. Throws when the system does not allow the change.</summary>
    void SetEnabled(bool enabled);

    /// <summary>
    /// Call when the app starts: points an entry whose program file is gone at the running one. The app is a single file
    /// that can be moved, and the system skips such an entry without a word. Never throws.
    /// </summary>
    void Repair();
}
