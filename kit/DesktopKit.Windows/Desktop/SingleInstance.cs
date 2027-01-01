using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>
/// Keeps an app to one running copy per Windows session. The first copy claims a named event; a copy started later
/// signals that event, so the first can come forward, and then exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly EventWaitHandle _activation;
    private RegisteredWaitHandle? _wait;

    private SingleInstance(EventWaitHandle activation) => _activation = activation;

    /// <summary>
    /// Returns the claim when this is the first copy. Otherwise asks the running copy to come forward, if
    /// <paramref name="activateRunning"/>, and returns <see langword="null"/>.
    /// </summary>
    /// <param name="name">The event's name, e.g. <c>Local\MyApp.Instance</c> for one copy per session.</param>
    /// <param name="activateRunning"><see langword="false"/> when the user did not start this copy, so no window should pop up.</param>
    public static SingleInstance? Claim(string name, bool activateRunning = true)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        var activation = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, name, out var createdNew);
        if (createdNew)
        {
            return new SingleInstance(activation);
        }

        if (activateRunning)
        {
            // Only an app the user just started may take the foreground; let the running copy take it from this one.
            _ = NativeMethods.AllowSetForegroundWindow(NativeMethods.ASFW_ANY);
            activation.Set();
        }

        activation.Dispose();
        return null;
    }

    /// <summary>
    /// Runs <paramref name="activated"/>, on a thread-pool thread, each time another copy starts. A copy started before
    /// this call is reported as soon as it is made, so the app can start listening once it is ready to come forward.
    /// </summary>
    public void Listen(Action activated)
    {
        ArgumentNullException.ThrowIfNull(activated);
        if (_wait is not null)
        {
            throw new InvalidOperationException("Already listening.");
        }

        _wait = ThreadPool.RegisterWaitForSingleObject(_activation, (_, _) => activated(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public void Dispose()
    {
        _wait?.Unregister(null);
        _activation.Dispose();
    }
}
