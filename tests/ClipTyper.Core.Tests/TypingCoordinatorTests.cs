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
        Assert.Equal(new TypingProgress(TypingPhase.Typing, 3, 3, TimeSpan.Zero, FakePlatform.Editor.Title), progress[^1]);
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
        InterruptAfter(platform, 2);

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
        InterruptAfter(platform, 2);

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abcdef", Fast, cancellationToken: TestContext.Current.CancellationToken);

        AssertStopped(TypingOutcome.InterruptedByInput, 2, 6, result);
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

        AssertStopped(TypingOutcome.FocusChanged, 4, 6, result);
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

        AssertStopped(TypingOutcome.Cancelled, 1, 3, result);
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

    [Theory]
    [InlineData("ab\r\ncd", 3)] // The line break is one character.
    [InlineData("a😀b中c", 2)] // So is a surrogate pair.
    public async Task An_interrupted_text_resumes_where_it_stopped_and_leaves_nothing_out(string text, int stopAfter)
    {
        var platform = new FakePlatform();
        var coordinator = new TypingCoordinator(platform, TimeProvider.System);
        InterruptAfter(platform, stopAfter);
        var stopped = await coordinator.TypeAsync(text, Fast, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(stopAfter, platform.Sender.Sent.Count);

        var progress = new List<TypingProgress>();
        var resumed = await coordinator.ResumeAsync(stopped.Unfinished!, Fast, new SyncProgress(progress), TestContext.Current.CancellationToken);

        Assert.Equal(new TypingResult(TypingOutcome.Completed, stopped.Total, stopped.Total), resumed);
        Assert.Equal(
            TypedText(await TypeAll(text)),
            TypedText(platform));
        Assert.All(progress, report => Assert.InRange(report.Typed, stopAfter, stopped.Total));
    }

    [Fact]
    public Task An_unpaired_surrogate_counts_as_one_character_when_resuming() => // Attributes cannot hold one.
        An_interrupted_text_resumes_where_it_stopped_and_leaves_nothing_out("a" + (char)0xD83D + "b", 2);

    [Theory]
    [InlineData(2, "de")]
    [InlineData(10, "ab😀de")]
    [InlineData(3, "de")] // Would start in the middle of the emoji.
    public async Task The_unfinished_text_knows_what_was_typed_last(int maxLength, string expected)
    {
        var platform = new FakePlatform();
        InterruptAfter(platform, 5);

        var stopped = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync(
            "ab😀defgh", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(expected, stopped.Unfinished!.GetTypedTail(maxLength));
    }

    [Fact]
    public async Task A_resumed_text_can_be_interrupted_and_resumed_again()
    {
        var platform = new FakePlatform();
        var coordinator = new TypingCoordinator(platform, TimeProvider.System);
        InterruptAfter(platform, 2, 4);

        var first = await coordinator.TypeAsync("abcdef", Fast, cancellationToken: TestContext.Current.CancellationToken);
        var second = await coordinator.ResumeAsync(first.Unfinished!, Fast, cancellationToken: TestContext.Current.CancellationToken);
        var third = await coordinator.ResumeAsync(second.Unfinished!, Fast, cancellationToken: TestContext.Current.CancellationToken);

        AssertStopped(TypingOutcome.InterruptedByInput, 4, 6, second);
        Assert.True(third.IsCompleted);
        Assert.Null(third.Unfinished);
        Assert.Equal("abcdef", TypedText(platform));
    }

    [Fact]
    public async Task Resuming_uses_the_options_given_then_but_keeps_the_text_as_it_was_prepared()
    {
        var platform = new FakePlatform();
        var coordinator = new TypingCoordinator(platform, TimeProvider.System);
        InterruptAfter(platform, 1);
        var stopped = await coordinator.TypeAsync("a\tb", Fast, cancellationToken: TestContext.Current.CancellationToken);
        var changed = Fast with { Mode = InputMode.Keyboard, Text = new() { ConvertTabsToSpaces = true } };

        _ = await coordinator.ResumeAsync(stopped.Unfinished!, changed, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("a\tb", TypedText(platform));
        Assert.Equal(KeystrokeKind.Key, platform.Sender.Sent[^1].Kind);
    }

    [Fact]
    public async Task A_resume_that_cannot_start_can_be_tried_again()
    {
        var platform = new FakePlatform();
        var coordinator = new TypingCoordinator(platform, TimeProvider.System);
        InterruptAfter(platform, 2);
        var stopped = await coordinator.TypeAsync("abcd", Fast, cancellationToken: TestContext.Current.CancellationToken);
        platform.Foreground = null;

        var failed = await coordinator.ResumeAsync(stopped.Unfinished!, Fast, cancellationToken: TestContext.Current.CancellationToken);

        AssertStopped(TypingOutcome.NoTargetWindow, 2, 4, failed);
    }

    [Fact]
    public async Task A_text_that_never_began_leaves_nothing_to_resume()
    {
        var platform = new FakePlatform { KeysReleased = false };

        var result = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync("abc", Fast, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Null(result.Unfinished);
    }

    private static void AssertStopped(TypingOutcome outcome, int typed, int total, TypingResult result)
    {
        Assert.Equal((outcome, typed, total), (result.Outcome, result.Typed, result.Total));
        Assert.Equal((typed, total), (result.Unfinished!.Typed, result.Unfinished.Total));
    }

    private static void InterruptAfter(FakePlatform platform, params int[] counts) => platform.Sender.AfterSend = count =>
    {
        if (counts.Contains(count))
        {
            platform.Interrupt!(TypingOutcome.InterruptedByInput);
        }
    };

    private static async Task<FakePlatform> TypeAll(string text)
    {
        var platform = new FakePlatform();
        _ = await new TypingCoordinator(platform, TimeProvider.System).TypeAsync(text, Fast);
        return platform;
    }

    private static string TypedText(FakePlatform platform) => string.Concat(platform.Sender.Sent.Select(k => k.Character.ToString()));

    private sealed class SyncProgress(List<TypingProgress> reports) : IProgress<TypingProgress>
    {
        public void Report(TypingProgress value) => reports.Add(value);
    }
}
