using Microsoft.UI.Dispatching;

namespace DesktopKit.App;

/// <summary>
/// Brings work back to the UI thread, such as the rest of an async method. WinUI's own context loses an exception thrown there
/// without a trace; this one reports it.
/// </summary>
internal sealed class UiSynchronizationContext(DispatcherQueue queue, Action<Exception> report) : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state) => _ = queue.TryEnqueue(() =>
    {
        try
        {
            d(state);
        }
        catch (Exception ex)
        {
            report(ex);
        }
    });

    /// <summary>Waiting for the UI thread is a way to a deadlock, so nothing here does.</summary>
    public override void Send(SendOrPostCallback d, object? state) => throw new NotSupportedException();

    public override SynchronizationContext CreateCopy() => this;
}
