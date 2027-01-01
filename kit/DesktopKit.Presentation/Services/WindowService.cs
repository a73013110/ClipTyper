namespace DesktopKit.Presentation.Services;

/// <summary>Lets view models and services bring the main window forward without knowing it.</summary>
public sealed class WindowService
{
    /// <summary>For the host, which has the window.</summary>
    public event EventHandler? ShowRequested;

    /// <summary>Shows the window in front of the others, also when it is minimized to the notification area.</summary>
    public void Show() => ShowRequested?.Invoke(this, EventArgs.Empty);
}
