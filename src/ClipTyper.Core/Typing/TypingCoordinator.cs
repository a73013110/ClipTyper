using System.Text;
using ClipTyper.Core.Input;
using ClipTyper.Core.Text;

namespace ClipTyper.Core.Typing;

/// <summary>
/// Runs one typing session at a time: normalise, wait for the hotkey to be released, lock onto the foreground
/// window, plan the keystrokes for its keyboard layout, then type on a dedicated thread with the window's input
/// method turned off, while watching for user input and focus changes.
/// </summary>
/// <remarks>
/// Call from the UI thread: the steps before typing resume on the caller's context on purpose, because Windows
/// reports lock-key state per thread and the UI thread is the one that sees it reliably.
/// </remarks>
public sealed class TypingCoordinator(ITypingPlatform platform, TimeProvider timeProvider)
{
    private readonly ITypingPlatform _platform = platform ?? throw new ArgumentNullException(nameof(platform));
    private readonly TimeProvider _time = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    private StopSignal? _active;
    private int _busy;

    public bool IsBusy => Volatile.Read(ref _busy) != 0;

    /// <summary>Stops the running session, if any.</summary>
    public void Stop() => Volatile.Read(ref _active)?.Request(TypingOutcome.Cancelled);

    public async Task<TypingResult> TypeAsync(
        string text,
        TypingOptions options,
        IProgress<TypingProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);

        if (Interlocked.Exchange(ref _busy, 1) != 0)
        {
            return new TypingResult(TypingOutcome.Busy);
        }

        using var stop = new StopSignal(cancellationToken);
        Volatile.Write(ref _active, stop);
        try
        {
            return await RunAsync(text, options.Sanitized(), stop, progress);
        }
        finally
        {
            Volatile.Write(ref _active, null);
            Volatile.Write(ref _busy, 0);
        }
    }

    private async Task<TypingResult> RunAsync(string text, TypingOptions options, StopSignal stop, IProgress<TypingProgress>? progress)
    {
        if (text.Length > options.MaxLength)
        {
            return new TypingResult(TypingOutcome.TooLong, Detail: $"{text.Length}/{options.MaxLength}");
        }

        var normalized = TextNormalizer.Normalize(text, options.Text);
        if (normalized.Length == 0)
        {
            return new TypingResult(TypingOutcome.EmptyText);
        }

        progress?.Report(new TypingProgress(TypingPhase.WaitingForKeyRelease, 0, 0, null));
        try
        {
            var released = await _platform.WaitForKeysReleasedAsync(
                TimeSpan.FromMilliseconds(options.Pacing.KeyReleaseTimeoutMs), stop.Token);
            if (!released)
            {
                return new TypingResult(TypingOutcome.KeysStillHeld);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(options.Pacing.StartDelayMs), _time, stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsStopRequested)
        {
            return new TypingResult(stop.Reason ?? TypingOutcome.Cancelled);
        }

        var target = _platform.GetForegroundWindow();
        if (target is null)
        {
            return new TypingResult(TypingOutcome.NoTargetWindow);
        }

        if (target.IsOwnProcess)
        {
            return new TypingResult(TypingOutcome.TargetIsSelf);
        }

        var plan = KeystrokePlanner.Create(normalized, options.Mode, _platform.GetKeyboardLayout(target), options.CloseCompletionLists);
        if (!plan.IsSuccess)
        {
            return new TypingResult(TypingOutcome.UnsupportedCharacters, Detail: Describe(plan.UnsupportedCharacters));
        }

        var keystrokes = plan.Keystrokes;
        var total = keystrokes.Count;
        progress?.Report(new TypingProgress(TypingPhase.Typing, 0, total, target.Title));
        var engineProgress = progress is null
            ? null
            : new InlineProgress<int>(typed => progress.Report(new TypingProgress(TypingPhase.Typing, typed, total, target.Title)));

        int typed;
        using (_platform.SuspendInputMethod(target))
        using (_platform.MonitorUserInput(stop.Request))
        using (var pacer = _platform.CreatePacer(stop.Token))
        {
            typed = await Task.Factory.StartNew(
                () =>
                {
                    Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
                    return TypingEngine.Run(keystrokes, options.Pacing, _platform.KeySender, pacer, () => _platform.IsForeground(target), stop, engineProgress);
                },
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        return typed == total
            ? new TypingResult(TypingOutcome.Completed, typed, total)
            : new TypingResult(stop.Reason ?? TypingOutcome.Cancelled, typed, total);
    }

    private static string Describe(IReadOnlyList<Rune> characters)
    {
        const int Shown = 10;
        var builder = new StringBuilder();
        foreach (var rune in characters.Take(Shown))
        {
            builder.Append(rune.ToString()).Append($" (U+{rune.Value:X4})  ");
        }

        if (characters.Count > Shown)
        {
            builder.Append('…');
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Forwards to the outer progress, which already marshals to its own context.</summary>
    private sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
