using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using DesktopKit.Presentation.Resources;
using DesktopKit.Testing;

namespace ClipTyper.Presentation.Tests;

public sealed class TypingServiceTests
{
    [Fact]
    public async Task Reading_an_empty_clipboard_says_so()
    {
        var app = new TestApp();

        var text = await app.Typing.ReadClipboardAsync();

        Assert.Null(text);
        Assert.Equal(Strings.Status_ClipboardEmpty + "。", app.Status.Message);
    }

    [Fact]
    public async Task Reading_the_clipboard_reports_its_length()
    {
        var app = new TestApp { Clipboard = { Text = "hello" } };

        var text = await app.Typing.ReadClipboardAsync();

        Assert.Equal("hello", text);
        Assert.Equal(Strings.Status_ClipboardLoaded.Format(5), app.Status.Message);
    }

    [Fact]
    public void Typing_waits_for_the_countdown_and_shows_each_second() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay);
        var typing = app.Typing.TypeAfterCountdownAsync("ab");

        Assert.True(app.Typing.IsBusy);
        Assert.Equal(TypingStage.Countdown, app.Typing.Activity.Stage);
        Assert.Equal(Strings.Status_Countdown.Format(2), app.Typing.Activity.Message.Headline);

        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(Strings.Status_Countdown.Format(1), app.Typing.Activity.Message.Headline);
        Assert.Empty(app.Platform.Sender.Sent);

        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        await typing;

        Assert.False(app.Typing.IsBusy);
        Assert.Equal(2, app.Platform.Sender.Sent.Count);
    });

    [Fact]
    public void The_toggle_stops_a_countdown_in_progress() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay);
        var typing = app.Typing.TypeAfterCountdownAsync("ab");

        await app.Typing.ToggleClipboardTypingAsync();
        await typing;

        Assert.False(app.Typing.IsBusy);
        Assert.Empty(app.Platform.Sender.Sent);
        Assert.Equal(Strings.Outcome_Cancelled, app.Typing.Activity.Message.Headline);
    });

    [Fact]
    public void A_second_operation_is_ignored_while_one_runs() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "xyz" } };
        var typing = app.Typing.TypeAfterCountdownAsync("ab");

        var text = await app.Typing.ReadClipboardAsync();
        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        await typing;

        Assert.Null(text);
        Assert.Equal(2, app.Platform.Sender.Sent.Count);
    });

    [Fact]
    public void Typing_reports_its_progress_and_result() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcd" } };
        using var progressShown = new ManualResetEventSlim();
        app.Platform.Sender.AfterSend = _ => progressShown.Wait(TimeSpan.FromSeconds(10)); // Types no faster than it is shown.
        var stages = new List<TypingStage>();
        app.Typing.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TypingService.Activity))
            {
                stages.Add(app.Typing.Activity.Stage);
                if (app.Typing.Activity.Stage == TypingStage.Typing)
                {
                    progressShown.Set();
                }
            }
        };

        await app.Typing.ToggleClipboardTypingAsync();

        Assert.Equal([TypingStage.WaitingForKeyRelease, TypingStage.Typing, TypingStage.Completed], stages.Distinct());
        Assert.Equal(1, app.Typing.Activity.Progress);
        Assert.Equal(Strings.Outcome_CompletedCount.Format(4), app.Typing.Activity.Message.Figures);
        Assert.False(app.Typing.CanResume);
    });

    [Fact]
    public void The_result_has_the_last_word_over_progress_that_arrives_late() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "a" } };

        await app.Typing.ToggleClipboardTypingAsync();
        await Task.Yield();

        Assert.Equal(TypingStage.Completed, app.Typing.Activity.Stage);
    });

    [Fact]
    public void An_interrupted_text_is_resumed_even_when_the_clipboard_has_changed() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcdef" } };
        app.InterruptAfter(2);
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.True(app.Typing.CanResume);
        Assert.Equal(Strings.Resume_Action.Format(4), app.Typing.ResumeLabel);
        Assert.Equal(2 / 6d, app.Typing.Activity.Progress);

        app.Clipboard.Text = "something else";
        await app.Typing.ResumeAsync();

        Assert.Equal("abcdef", app.TypedText);
        Assert.Equal(TypingStage.Completed, app.Typing.Activity.Stage);
        Assert.False(app.Typing.CanResume);
    });

    [Theory]
    [InlineData("SELECT a FROM b", 7, "SELECT␣")]
    [InlineData("ab\ncd", 3, "ab↵")]
    public void Losing_the_focus_shows_where_to_check_the_last_character(string text, int typed, string tail) => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = text } };
        app.Platform.Sender.AfterSend = count =>
        {
            if (count == typed)
            {
                app.Platform.Foreground = null;
            }
        };

        await app.Typing.ToggleClipboardTypingAsync();

        Assert.Equal(Strings.Outcome_FocusChanged, app.Typing.Activity.Message.Headline);
        Assert.Equal(Strings.Outcome_CheckLastCharacterHint.Format(tail), app.Typing.Activity.Message.Hint);
    });

    [Fact]
    public void A_click_shows_where_to_check_the_last_character_as_it_may_take_the_focus_away() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcdef" } };
        app.InterruptAfter(2);

        await app.Typing.ToggleClipboardTypingAsync();

        Assert.Equal(Strings.Outcome_CheckLastCharacterHint.Format("ab"), app.Typing.Activity.Message.Hint);
    });

    [Fact]
    public void Another_text_takes_the_place_of_the_interrupted_one() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcdef" } };
        app.InterruptAfter(2);
        await app.Typing.ToggleClipboardTypingAsync();

        app.Clipboard.Text = "xy";
        await app.Typing.ToggleClipboardTypingAsync();

        Assert.Equal("abxy", app.TypedText);
        Assert.False(app.Typing.CanResume);
    });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_text_that_never_begins_leaves_the_interrupted_one_resumable(string? clipboard) => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcdef" } };
        app.InterruptAfter(2);
        await app.Typing.ToggleClipboardTypingAsync();

        app.Clipboard.Text = clipboard;
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.Equal(TypingStage.Stopped, app.Typing.Activity.Stage);
        await app.Typing.ResumeAsync();

        Assert.Equal("abcdef", app.TypedText);
    });

    [Fact]
    public void A_discarded_text_cannot_be_resumed() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcdef" } };
        app.InterruptAfter(2);
        await app.Typing.ToggleClipboardTypingAsync();

        app.Typing.DiscardUnfinished();
        await app.Typing.ResumeAsync();

        Assert.Equal("ab", app.TypedText);
        Assert.Empty(app.Typing.ResumeLabel);
    });

    [Fact]
    public void Resuming_from_the_window_counts_down_first() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay);
        app.InterruptAfter(1);
        var typing = app.Typing.TypeAfterCountdownAsync("abc");
        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        await typing;

        var resuming = app.Typing.ResumeAfterCountdownAsync();
        Assert.Equal(TypingStage.Countdown, app.Typing.Activity.Stage);
        Assert.False(app.Typing.CanResume);
        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        Assert.Equal("a", app.TypedText);
        await app.AdvanceAsync(TimeSpan.FromSeconds(1));
        await resuming;

        Assert.Equal("abc", app.TypedText);
    });

    [Fact]
    public void Progress_is_shown_but_is_no_news() => UiContext.Run(async () =>
    {
        const int Length = 200;
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = new string('a', Length) } };
        using var progressShown = new ManualResetEventSlim();
        app.Platform.Sender.AfterSend = count =>
        {
            if (count == Length)
            {
                progressShown.Wait(TimeSpan.FromSeconds(10)); // Is not done before its progress is shown.
            }
        };
        var progress = new HashSet<string>();
        var news = new List<string>();
        app.Status.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(app.Status.News))
            {
                news.Add(app.Status.News);
            }
            else if (app.Typing.Activity.Stage == TypingStage.Typing && progress.Add(app.Status.Message) && progress.Count == 2)
            {
                progressShown.Set();
            }
        };

        await app.Typing.ToggleClipboardTypingAsync();

        Assert.True(progress.Count >= 2);
        Assert.Equal(3, news.Count); // It waits for the keys, types and is done.
        Assert.Equal(app.Typing.Activity.Message.ToString(), news[^1]);
    });
}
