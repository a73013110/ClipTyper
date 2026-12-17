using ClipTyper.Core.Settings;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;

namespace ClipTyper.Presentation.Tests;

public sealed class TypingServiceTests
{
    private static readonly AppSettings NoStartDelay = new()
    {
        CountdownSeconds = 2,
        Typing = new TypingOptions { Pacing = new PacingOptions { StartDelayMs = 0 } },
    };

    [Fact]
    public async Task Reading_an_empty_clipboard_says_so()
    {
        var app = new TestApp();

        var text = await app.Typing.ReadClipboardAsync();

        Assert.Null(text);
        Assert.Equal(Strings.Status_ClipboardEmpty, app.Status.Message);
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
    public Task Typing_waits_for_the_countdown_and_shows_each_second() => TestApp.RunOnClock(async () =>
    {
        var app = new TestApp(NoStartDelay);
        var typing = app.Typing.TypeAfterCountdownAsync("ab");

        Assert.True(app.Typing.IsBusy);
        Assert.Equal(Strings.Status_Countdown.Format(2, app.Settings.Current.Hotkey), app.Status.Message);

        app.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(Strings.Status_Countdown.Format(1, app.Settings.Current.Hotkey), app.Status.Message);
        Assert.Empty(app.Platform.Sender.Sent);

        app.Time.Advance(TimeSpan.FromSeconds(1));
        await typing;

        Assert.False(app.Typing.IsBusy);
        Assert.Equal(2, app.Platform.Sender.Sent.Count);
    });

    [Fact]
    public Task The_toggle_stops_a_countdown_in_progress() => TestApp.RunOnClock(async () =>
    {
        var app = new TestApp(NoStartDelay);
        var typing = app.Typing.TypeAfterCountdownAsync("ab");

        await app.Typing.ToggleClipboardTypingAsync();
        await typing;

        Assert.False(app.Typing.IsBusy);
        Assert.Empty(app.Platform.Sender.Sent);
        Assert.Equal(Strings.Status_Cancelled, app.Status.Message);
    });

    [Fact]
    public Task A_second_operation_is_ignored_while_one_runs() => TestApp.RunOnClock(async () =>
    {
        var app = new TestApp(NoStartDelay) { Clipboard = { Text = "xyz" } };
        var typing = app.Typing.TypeAfterCountdownAsync("ab");

        var text = await app.Typing.ReadClipboardAsync();
        app.Time.Advance(TimeSpan.FromSeconds(1));
        app.Time.Advance(TimeSpan.FromSeconds(1));
        await typing;

        Assert.Null(text);
        Assert.Equal(2, app.Platform.Sender.Sent.Count);
    });
}
