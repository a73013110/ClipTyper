using ClipTyper.Core.Desktop;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClipTyper.Presentation.Services;

/// <summary>
/// Runs the user's operations one at a time (read the clipboard, count down, type) and reports their progress and
/// outcome. <see cref="Stop"/> cancels whichever is running.
/// </summary>
/// <remarks>Use from the UI thread; progress is reported back on it.</remarks>
public sealed partial class TypingService : ObservableObject
{
    private static readonly TimeSpan CountdownStep = TimeSpan.FromSeconds(1);

    private readonly TypingCoordinator _coordinator;
    private readonly IClipboard _clipboard;
    private readonly SettingsService _settings;
    private readonly StatusService _status;
    private readonly TimeProvider _time;
    private CancellationTokenSource? _operation;

    public TypingService(
        TypingCoordinator coordinator,
        IClipboard clipboard,
        SettingsService settings,
        StatusService status,
        TimeProvider timeProvider)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _time = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial int ProgressValue { get; private set; }

    [ObservableProperty]
    public partial int ProgressMaximum { get; private set; } = 1;

    /// <summary>Reads the clipboard's text, reporting when there is none.</summary>
    public async Task<string?> ReadClipboardAsync()
    {
        string? text = null;
        await RunExclusiveAsync(async cancellationToken =>
        {
            text = await ReadClipboardCoreAsync(cancellationToken);
            if (text is not null)
            {
                _status.Report(Strings.Status_ClipboardLoaded.Format(text.Length));
            }
        });
        return text;
    }

    /// <summary>Counts down so the user can switch to the target window, then types <paramref name="text"/> into it.</summary>
    public Task TypeAfterCountdownAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return RunExclusiveAsync(async cancellationToken =>
        {
            for (var remaining = _settings.Current.CountdownSeconds; remaining > 0; remaining--)
            {
                _status.Report(Strings.Status_Countdown.Format(remaining, _settings.Current.Hotkey));
                await Task.Delay(CountdownStep, _time, cancellationToken);
            }

            await TypeCoreAsync(text, cancellationToken);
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

        return RunExclusiveAsync(async cancellationToken =>
        {
            if (await ReadClipboardCoreAsync(cancellationToken) is { } text)
            {
                await TypeCoreAsync(text, cancellationToken);
            }
        });
    }

    public void Stop() => _operation?.Cancel();

    private async Task<string?> ReadClipboardCoreAsync(CancellationToken cancellationToken)
    {
        var text = await _clipboard.GetTextAsync(cancellationToken);
        if (text is null)
        {
            _status.Report(Strings.Status_ClipboardEmpty);
        }

        return text;
    }

    private async Task TypeCoreAsync(string text, CancellationToken cancellationToken)
    {
        var progress = new Progress<TypingProgress>(report =>
        {
            ProgressMaximum = Math.Max(report.Total, 1);
            ProgressValue = report.Typed;
            _status.Report(TypingMessages.Describe(report));
        });

        var result = await _coordinator.TypeAsync(text, _settings.Current.Typing, progress, cancellationToken);
        _status.Report(TypingMessages.Describe(result));
    }

    /// <summary>Runs one operation at a time; a request while another runs is ignored.</summary>
    private async Task RunExclusiveAsync(Func<CancellationToken, Task> operation)
    {
        if (_operation is not null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _operation = cancellation;
        IsBusy = true;
        ProgressValue = 0;
        try
        {
            await operation(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            _status.Report(Strings.Status_Cancelled);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The hotkey path has no caller to observe failures, so every operation reports them here.
            _status.Report(Strings.Status_Error.Format(ex.Message));
        }
        finally
        {
            _operation = null;
            IsBusy = false;
        }
    }
}
