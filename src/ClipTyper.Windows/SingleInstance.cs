using ClipTyper.Windows.Native;

namespace ClipTyper.Windows;

/// <summary>
/// Keeps a program to one running copy per Windows session. The first copy claims a named event; a copy started later
/// signals that event, so the first can come forward, and then exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly EventWaitHandle _activation;
    private readonly RegisteredWaitHandle _wait;

    private SingleInstance(EventWaitHandle activation, Action activated)
    {
        _activation = activation;
        _wait = ThreadPool.RegisterWaitForSingleObject(activation, (_, _) => activated(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>
    /// Returns the claim when this is the first copy; <paramref name="activated"/> then runs, on a thread-pool thread, each
    /// time another copy starts. Otherwise asks the running copy to come forward and returns <see langword="null"/>.
    /// </summary>
    /// <param name="name">The event's name, e.g. <c>Local\App.Instance</c> for one copy per session.</param>
    public static SingleInstance? Claim(string name, Action activated)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(activated);

        var activation = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, name, out var createdNew);
        if (createdNew)
        {
            return new SingleInstance(activation, activated);
        }

        // Only a process the user just started may take the foreground; let the running copy take it from this one.
        _ = NativeMethods.AllowSetForegroundWindow(NativeMethods.ASFW_ANY);
        activation.Set();
        activation.Dispose();
        return null;
    }

    public void Dispose()
    {
        _wait.Unregister(null);
        _activation.Dispose();
    }
}
