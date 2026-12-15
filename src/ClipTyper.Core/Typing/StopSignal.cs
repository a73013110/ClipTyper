namespace ClipTyper.Core.Typing;

/// <summary>Thread-safe "stop now" flag for one typing session. The first reason given wins.</summary>
public sealed class StopSignal : IDisposable
{
    private const int NoReason = -1;
    private readonly CancellationTokenSource _source;
    private int _reason = NoReason;

    public StopSignal(CancellationToken linkedToken = default)
    {
        _source = CancellationTokenSource.CreateLinkedTokenSource(linkedToken);
    }

    public CancellationToken Token => _source.Token;

    public bool IsStopRequested => _source.IsCancellationRequested;

    /// <summary>The reason passed to the first <see cref="Request"/>, or <see langword="null"/> if stopped through the linked token.</summary>
    public TypingOutcome? Reason
    {
        get
        {
            var reason = Volatile.Read(ref _reason);
            return reason == NoReason ? null : (TypingOutcome)reason;
        }
    }

    public void Request(TypingOutcome reason)
    {
        Interlocked.CompareExchange(ref _reason, (int)reason, NoReason);
        try
        {
            _source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The session already ended; a late interrupt has nothing left to stop.
        }
    }

    public void Dispose() => _source.Dispose();
}
