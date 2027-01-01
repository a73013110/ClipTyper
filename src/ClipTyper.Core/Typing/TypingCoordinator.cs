using System.Globalization;
using System.Text;
using ClipTyper.Core.Input;
using ClipTyper.Core.Text;

namespace ClipTyper.Core.Typing;

/// <summary>
/// Runs one typing session at a time, for a new text or the rest of an interrupted one: normalise a new text, wait for
/// the hotkey to be released, lock onto the foreground window, plan the keystrokes for its keyboard layout, then type on
/// a dedicated thread with the window's input method turned off, while watching for user input and focus changes.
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

    /// <summary>Types <paramref name="text"/>, cleaned up as the options say, into the foreground window.</summary>
    public Task<TypingResult> TypeAsync(
        string text,
        TypingOptions options,
        IProgress<TypingProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);

        options = options.Sanitized();
        if (text.Length > options.MaxLength)
        {
            return Task.FromResult(new TypingResult(TypingOutcome.TooLong, Detail: $"{text.Length}/{options.MaxLength}"));
        }

        var normalized = TextNormalizer.Normalize(text, options.Text);
        return normalized.Length == 0
            ? Task.FromResult(new TypingResult(TypingOutcome.EmptyText))
            : RunExclusiveAsync(TypingJob.Create(normalized), options, progress, cancellationToken);
    }

    /// <summary>
    /// Types the rest of an interrupted text (<see cref="TypingResult.Unfinished"/>) into the foreground window. The text
    /// stays as it was prepared; the input mode, the pacing and the other typing options are the ones given here.
    /// </summary>
    public Task<TypingResult> ResumeAsync(
        TypingJob job,
        TypingOptions options,
        IProgress<TypingProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(options);
        return RunExclusiveAsync(job, options.Sanitized(), progress, cancellationToken);
    }

    private async Task<TypingResult> RunExclusiveAsync(
        TypingJob job, TypingOptions options, IProgress<TypingProgress>? progress, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _busy, 1) != 0)
        {
            return End(TypingOutcome.Busy, job);
        }

        using var stop = new StopSignal(cancellationToken);
        Volatile.Write(ref _active, stop);
        try
        {
            return await RunAsync(job, options, stop, progress);
        }
        finally
        {
            Volatile.Write(ref _active, null);
            Volatile.Write(ref _busy, 0);
        }
    }

    private async Task<TypingResult> RunAsync(TypingJob job, TypingOptions options, StopSignal stop, IProgress<TypingProgress>? progress)
    {
        progress?.Report(new TypingProgress(TypingPhase.WaitingForKeyRelease, job.Typed, job.Total));
        try
        {
            var released = await _platform.WaitForKeysReleasedAsync(
                TimeSpan.FromMilliseconds(options.Pacing.KeyReleaseTimeoutMs), stop.Token);
            if (!released)
            {
                return End(TypingOutcome.KeysStillHeld, job);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(options.Pacing.StartDelayMs), _time, stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsStopRequested)
        {
            return End(stop.Reason ?? TypingOutcome.Cancelled, job);
        }

        var target = _platform.GetForegroundWindow();
        if (target is null)
        {
            return End(TypingOutcome.NoTargetWindow, job);
        }

        if (target.IsOwnProcess)
        {
            return End(TypingOutcome.TargetIsSelf, job);
        }

        var plan = KeystrokePlanner.Create(job.Text, options.Mode, _platform.GetKeyboardLayout(target), options.CloseCompletionLists);
        if (!plan.IsSuccess)
        {
            return End(TypingOutcome.UnsupportedCharacters, job, Describe(plan.UnsupportedCharacters));
        }

        var engineProgress = progress is null
            ? null
            : new InlineProgress<TypingEngineProgress>(report => progress.Report(
                new TypingProgress(TypingPhase.Typing, job.Typed + report.Typed, job.Total, report.TimeLeft, target.Title)));

        int typed;
        using (_platform.SuspendInputMethod(target))
        await using (_platform.MonitorUserInput(stop.Request))
        using (var pacer = _platform.CreatePacer(stop.Token))
        {
            typed = await Task.Factory.StartNew(
                () =>
                {
                    Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
                    return TypingEngine.Run(
                        plan.Keystrokes, options.Pacing, _platform.KeySender, pacer, () => _platform.HasFocus(target), stop, engineProgress);
                },
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        return typed == plan.Keystrokes.Count
            ? End(TypingOutcome.Completed, job.Advance(typed))
            : End(stop.Reason ?? TypingOutcome.Cancelled, job.Advance(typed));
    }

    /// <summary>The result of a session that ends with <paramref name="job"/> typed so far. A text not begun is not worth resuming.</summary>
    private static TypingResult End(TypingOutcome outcome, TypingJob job, string? detail = null) =>
        new(outcome, job.Typed, job.Total, detail, Unfinished: job is { Typed: > 0, Left: > 0 } ? job : null);

    private static string Describe(IReadOnlyList<Rune> characters)
    {
        const int Shown = 10;
        var builder = new StringBuilder();
        foreach (var rune in characters.Take(Shown))
        {
            builder.Append(CultureInfo.InvariantCulture, $"{rune} (U+{rune.Value:X4})  ");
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
