namespace ClipTyper.Windows.Typing;

/// <summary>The keys that were kept away from other programs and are still held down. Safe to use from any thread.</summary>
internal sealed class SwallowedKeys
{
    private readonly Lock _lock = new();
    private readonly HashSet<uint> _held = [];
    private TaskCompletionSource? _released;

    public void Press(uint virtualKey)
    {
        lock (_lock)
        {
            _ = _held.Add(virtualKey); // Again and again while the key repeats.
        }
    }

    /// <returns><see langword="false"/> when the key was not swallowed, e.g. because it went down before.</returns>
    public bool Release(uint virtualKey)
    {
        lock (_lock)
        {
            if (!_held.Remove(virtualKey))
            {
                return false;
            }

            if (_held.Count == 0)
            {
                _released?.TrySetResult();
            }

            return true;
        }
    }

    /// <summary>Completes when no swallowed key is held any more.</summary>
    public Task WaitForReleaseAsync()
    {
        lock (_lock)
        {
            if (_held.Count == 0)
            {
                return Task.CompletedTask;
            }

            // Continuations run elsewhere: the hook that releases the last key has to answer quickly.
            _released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _released.Task;
        }
    }
}
