using System.Collections.Concurrent;

namespace ClipTyper.Presentation.Tests;

/// <summary>
/// A one-thread message loop, like a UI dispatcher: what the services post (progress, continuations) runs on the test's
/// thread in the order it was posted. <c>await Task.Yield()</c> lets everything posted so far run.
/// </summary>
internal sealed class UiContext : SynchronizationContext
{
    private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = [];

    public static void Run(Func<Task> test)
    {
        var previous = Current;
        var context = new UiContext();
        SetSynchronizationContext(context);
        try
        {
            var task = test();
            _ = task.ContinueWith(_ => context._queue.CompleteAdding(), TaskScheduler.Default);
            foreach (var (callback, state) in context._queue.GetConsumingEnumerable())
            {
                callback(state);
            }

            task.GetAwaiter().GetResult();
        }
        finally
        {
            SetSynchronizationContext(previous);
        }
    }

    public override void Post(SendOrPostCallback d, object? state)
    {
        try
        {
            _queue.Add((d, state));
        }
        catch (InvalidOperationException)
        {
            // The test is over.
        }
    }
}
