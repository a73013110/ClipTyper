using ClipTyper.Core.Input;
using ClipTyper.Core.Typing;
using Microsoft.Extensions.Time.Testing;

namespace ClipTyper.Core.Tests;

public class TypingCoordinatorTests
{
    private static readonly TypingOptions Fast = new() { Pacing = new PacingOptions { StartDelayMs = 0 } };

    [Fact]
    public async Task Types_normalised_text_into_the_foreground_window()
    {
        var platform = new FakePlatform();
        var progress = new List<TypingProgress>();

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("a\r\nb\r\n", Fast, new SyncProgress(progress), TestContext.Current.CancellationToken);

        Assert.Equal(new TypingResult(TypingOutcome.Completed, 3, 3), result);
        Assert.Equal("a\nb", string.Concat(platform.Sender.Sent.Select(k => k.Character.ToString())));
        Assert.False(platform.MonitorActive);
        Assert.True(platform.Pacer!.Disposed);
        Assert.Equal(TypingPhase.WaitingForKeyRelease, progress[0].Phase);
        Assert.Equal(new TypingProgress(TypingPhase.Typing, 3, 3, FakePlatform.Editor.Title), progress[^1]);
    }

    [Fact]
    public async Task Closes_completion_lists_before_line_breaks_when_asked()
    {
        var platform = new FakePlatform();

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync(
            "a.Code\nb", Fast with { CloseCompletionLists = true }, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new TypingResult(TypingOutcome.Completed, 8, 8), result);
        Assert.Equal(KeyChord.Escape, Assert.Single(platform.Sender.Sent, k => k.Lead is not null).Lead);
        Assert.True(platform.Sender.Sent.Single(k => k.Lead is not null).IsNewline);
    }

    [Fact]
    public async Task Types_with_the_target_input_method_off_and_turns_it_back_on()
    {
        var platform = new FakePlatform();
        var suspendedAtEachKeystroke = new List<bool>();
        platform.Sender.AfterSend = _ => suspendedAtEachKeystroke.Add(platform.InputMethodSuspended);

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("（a）\n", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.Completed, result.Outcome);
        Assert.Equal([FakePlatform.Editor], platform.SuspendedTargets);
        Assert.Equal([true, true, true], suspendedAtEachKeystroke);
        Assert.False(platform.InputMethodSuspended);
    }

    [Fact]
    public async Task Turns_the_input_method_back_on_when_typing_is_interrupted()
    {
        var platform = new FakePlatform();
        platform.Sender.AfterSend = count =>
        {
            if (count == 2)
            {
                platform.Interrupt!(TypingOutcome.InterruptedByInput);
            }
        };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abcdef", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.InterruptedByInput, result.Outcome);
        Assert.Single(platform.SuspendedTargets);
        Assert.False(platform.InputMethodSuspended);
    }

    [Fact]
    public async Task Leaves_the_input_method_alone_when_nothing_is_typed()
    {
        var platform = new FakePlatform();
        var options = Fast with { Mode = Core.Input.InputMode.Keyboard };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("a中", options, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.UnsupportedCharacters, result.Outcome);
        Assert.Empty(platform.SuspendedTargets);
    }

    [Fact]
    public async Task Rejects_text_over_the_maximum_length()
    {
        var platform = new FakePlatform();
        var options = Fast with { MaxLength = 3 };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abcd", options, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.TooLong, result.Outcome);
        Assert.Empty(platform.Sender.Sent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\r\n \r\n")]
    public async Task Rejects_empty_text(string text)
    {
        var result = await new TypingCoordinator(new FakePlatform(), TimeProvider.System).TypeAsync(text, Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.EmptyText, result.Outcome);
    }

    [Fact]
    public async Task Gives_up_when_keys_stay_held()
    {
        var platform = new FakePlatform { KeysReleased = false };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abc", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.KeysStillHeld, result.Outcome);
        Assert.Empty(platform.Sender.Sent);
    }

    [Fact]
    public async Task Refuses_to_type_into_its_own_window()
    {
        var platform = new FakePlatform { Foreground = new TargetWindow(1, "ClipTyper", IsOwnProcess: true) };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abc", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.TargetIsSelf, result.Outcome);
    }

    [Fact]
    public async Task Fails_without_a_foreground_window()
    {
        var platform = new FakePlatform { Foreground = null };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abc", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.NoTargetWindow, result.Outcome);
    }

    [Fact]
    public async Task Reports_characters_the_keyboard_only_mode_cannot_type()
    {
        var options = Fast with { Mode = Core.Input.InputMode.Keyboard };

        var result = await new TypingCoordinator(new FakePlatform(), TimeProvider.System).TypeAsync("a中", options, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(TypingOutcome.UnsupportedCharacters, result.Outcome);
        Assert.Contains("中 (U+4E2D)", result.Detail);
    }

    [Fact]
    public async Task User_input_interrupts_typing()
    {
        var platform = new FakePlatform();
        platform.Sender.AfterSend = count =>
        {
            if (count == 2)
            {
                platform.Interrupt!(TypingOutcome.InterruptedByInput);
            }
        };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abcdef", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new TypingResult(TypingOutcome.InterruptedByInput, 2, 6), result);
        Assert.False(platform.MonitorActive);
    }

    [Fact]
    public async Task Focus_change_stops_typing()
    {
        var platform = new FakePlatform();
        platform.Sender.AfterSend = count =>
        {
            if (count == 4)
            {
                platform.Foreground = new TargetWindow(7, "Other", false);
            }
        };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abcdef", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new TypingResult(TypingOutcome.FocusChanged, 4, 6), result);
    }

    [Fact]
    public async Task Stop_cancels_the_running_session()
    {
        var platform = new FakePlatform();
        var coordinator = new TypingCoordinator(platform, TimeProvider.System);
        platform.Sender.AfterSend = count =>
        {
            if (count == 1)
            {
                coordinator.Stop();
            }
        };

        var result = await coordinator.TypeAsync("abc", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new TypingResult(TypingOutcome.Cancelled, 1, 3), result);
        Assert.False(coordinator.IsBusy);
    }

    [Fact]
    public async Task Typing_starts_only_after_the_start_delay()
    {
        var platform = new FakePlatform();
        var time = new FakeTimeProvider();
        var options = Fast with { Pacing = new PacingOptions { StartDelayMs = 1_000 } };

        var typing = new TypingCoordinator(platform, time).TypeAsync("abc", options, cancellationToken: TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromMilliseconds(999));
        Assert.False(typing.IsCompleted);
        Assert.Empty(platform.Sender.Sent);

        time.Advance(TimeSpan.FromMilliseconds(1));
        var result = await typing;

        Assert.True(result.IsCompleted);
    }

    [Fact]
    public async Task Caller_cancellation_before_typing_is_reported_as_cancelled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var options = Fast with { Pacing = new PacingOptions { StartDelayMs = 1_000 } };

        var result = await new TypingCoordinator(new FakePlatform(), TimeProvider.System).TypeAsync("abc", options, cancellationToken: cancellation.Token);

        Assert.Equal(TypingOutcome.Cancelled, result.Outcome);
    }

    [Fact]
    public async Task Only_one_session_runs_at_a_time()
    {
        var platform = new FakePlatform();
        var coordinator = new TypingCoordinator(platform, TimeProvider.System);
        TypingResult? nested = null;
        platform.Sender.AfterSend = count =>
        {
            if (count == 1)
            {
                nested = coordinator.TypeAsync("xyz", Fast).GetAwaiter().GetResult();
            }
        };

        var result = await coordinator.TypeAsync("abc", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsCompleted);
        Assert.Equal(TypingOutcome.Busy, nested?.Outcome);
    }

    private sealed class SyncProgress(List<TypingProgress> reports) : IProgress<TypingProgress>
    {
        public void Report(TypingProgress value) => reports.Add(value);
    }
}
