using ClipTyper.Core.Settings;
using ClipTyper.Core.Text;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopKit.Core.Desktop;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace ClipTyper.Presentation.Services;

/// <summary>
/// Runs the user's operations one at a time (read the clipboard, count down, type, resume) and reports their progress
/// and outcome. <see cref="Stop"/> cancels whichever is running; a text that was typed in part can be resumed.
/// </summary>
/// <remarks>Use from the UI thread; progress is reported back on it.</remarks>
public sealed partial class TypingService : ObservableObject
{
    private static readonly TimeSpan CountdownStep = TimeSpan.FromSeconds(1);

    private readonly TypingCoordinator _coordinator;
    private readonly IClipboard _clipboard;
    private readonly SettingsService<AppSettings> _settings;
    private readonly StatusService _status;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;
    private CancellationTokenSource? _operation;

    public TypingService(
        TypingCoordinator coordinator,
        IClipboard clipboard,
        SettingsService<AppSettings> settings,
        StatusService status,
        TimeProvider timeProvider,
        ILogger<TypingService> logger)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _time = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanResume))]
    public partial bool IsBusy { get; private set; }

    /// <summary>What typing is doing, or how it last ended. Changes after <see cref="Unfinished"/>, which belongs to it.</summary>
    [ObservableProperty]
    public partial TypingActivity Activity { get; private set; } = TypingActivity.None;

    /// <summary>
    /// The rest of the last text that was typed only in part. It lasts until it is typed or discarded, or another text
    /// takes its place by being typed; a new text that never begins leaves it alone.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanResume), nameof(ResumeLabel))]
    public partial TypingJob? Unfinished { get; private set; }

    public bool CanResume => Unfinished is not null && !IsBusy;

    /// <summary>Label for a button that resumes, with how much is left; empty when there is nothing to resume.</summary>
    public string ResumeLabel => Unfinished is { } job ? Strings.Resume_Action.Format(job.Left) : string.Empty;

    /// <summary>Reads the clipboard's text, reporting when there is none.</summary>
    public async Task<string?> ReadClipboardAsync()
    {
        string? text = null;
        await RunExclusiveAsync(
            async cancellationToken =>
            {
                text = await _clipboard.GetTextAsync(cancellationToken);
                _status.Report(text is null
                    ? new TypingMessage(Strings.Status_ClipboardEmpty).ToString()
                    : Strings.Status_ClipboardLoaded.Format(TextSize.Characters(text)));
            },
            failure => _status.Report(failure.ToString()));
        return text;
    }

    /// <summary>Counts down so the user can switch to the target window, then types <paramref name="text"/> into it.</summary>
    public Task TypeAfterCountdownAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return RunTypingAsync(async cancellationToken =>
        {
            await CountDownAsync(cancellationToken);
            await TypeAsync(text, cancellationToken);
        });
    }

    /// <summary>What the global hotkey does: type the clipboard into the focused window, or stop when already busy.</summary>
    public Task ToggleClipboardTypingAsync()
    {
        if (IsBusy)
        {
            Stop();
            return Task.CompletedTask;
        }

        return RunTypingAsync(async cancellationToken =>
        {
            if (await _clipboard.GetTextAsync(cancellationToken) is { } text)
            {
                await TypeAsync(text, cancellationToken);
            }
            else
            {
                Publish(new TypingActivity(TypingStage.Stopped, new TypingMessage(Strings.Status_ClipboardEmpty)));
            }
        });
    }

    /// <summary>Types the rest of the unfinished text into the focused window. Does nothing when there is none.</summary>
    public Task ResumeAsync() => Unfinished is { } job
        ? RunTypingAsync(cancellationToken => ResumeAsync(job, cancellationToken))
        : Task.CompletedTask;

    /// <summary>Like <see cref="ResumeAsync()"/>, after a countdown to switch to the target window.</summary>
    public Task ResumeAfterCountdownAsync() => Unfinished is { } job
        ? RunTypingAsync(async cancellationToken =>
        {
            await CountDownAsync(cancellationToken);
            await ResumeAsync(job, cancellationToken);
        })
        : Task.CompletedTask;

    /// <summary>Gives up the unfinished text, if any.</summary>
    public void DiscardUnfinished() => Unfinished = null;

    public void Stop() => _operation?.Cancel();

    private async Task CountDownAsync(CancellationToken cancellationToken)
    {
        var hint = Strings.Status_CountdownHint.Format(_settings.Current.Hotkey);
        for (var remaining = _settings.Current.CountdownSeconds; remaining > 0; remaining--)
        {
            Publish(new TypingActivity(TypingStage.Countdown, new TypingMessage(Strings.Status_Countdown.Format(remaining), Hint: hint)));
            await Task.Delay(CountdownStep, _time, cancellationToken);
        }
    }

    private Task TypeAsync(string text, CancellationToken cancellationToken) =>
        ReportAsync(progress => _coordinator.TypeAsync(text, _settings.Current.Typing, progress, cancellationToken));

    private Task ResumeAsync(TypingJob job, CancellationToken cancellationToken) =>
        ReportAsync(progress => _coordinator.ResumeAsync(job, _settings.Current.Typing, progress, cancellationToken));

    /// <summary>Runs a typing session and publishes its progress, its result and what it leaves to resume.</summary>
    private async Task ReportAsync(Func<IProgress<TypingProgress>, Task<TypingResult>> session)
    {
        var isOver = false;
        var progress = new Progress<TypingProgress>(report =>
        {
            // Reports are posted, so one of a very short session can arrive after the result, which must have the last word.
            if (!isOver)
            {
                Publish(new TypingActivity(
                    report.Phase == TypingPhase.WaitingForKeyRelease ? TypingStage.WaitingForKeyRelease : TypingStage.Typing,
                    TypingMessages.Describe(report),
                    report.Typed,
                    report.Total));
            }
        });

        TypingResult result;
        try
        {
            result = await session(progress);
        }
        catch
        {
            Unfinished = null; // How far it got is unknown, and resuming from the wrong place would repeat text.
            throw;
        }
        finally
        {
            isOver = true;
        }

        if (result.IsCompleted || result.Unfinished is not null)
        {
            Unfinished = result.Unfinished;
        }

        Publish(new TypingActivity(
            result.IsCompleted ? TypingStage.Completed : TypingStage.Stopped, TypingMessages.Describe(result), result.Typed, result.Total));
    }

    private void Publish(TypingActivity activity)
    {
        Activity = activity;
        _status.Report(activity.Message.ToString(), news: activity.IsRunning ? activity.Message.Headline : null);
    }

    private Task RunTypingAsync(Func<CancellationToken, Task> operation) =>
        RunExclusiveAsync(operation, failure => Publish(new TypingActivity(TypingStage.Stopped, failure)));

    /// <summary>Runs one operation at a time; a request while another runs is ignored.</summary>
    private async Task RunExclusiveAsync(Func<CancellationToken, Task> operation, Action<TypingMessage> reportFailure)
    {
        if (_operation is not null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _operation = cancellation;
        IsBusy = true;
        try
        {
            await operation(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            reportFailure(new TypingMessage(Strings.Outcome_Cancelled));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The hotkey path has no caller to observe failures, so every operation reports them here.
            _logger.LogError(ex, "Typing failed.");
            reportFailure(new TypingMessage(Strings.Status_Error.Format(ex.Message)));
        }
        finally
        {
            _operation = null;
            IsBusy = false;
        }
    }
}
