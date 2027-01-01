using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.Testing;

namespace ClipTyper.Presentation.Tests;

public sealed class ProgressOverlayViewModelTests
{
    private static (TestApp App, ProgressOverlayViewModel Overlay) Create(string? clipboard, bool showOverlay = true)
    {
        var app = new TestApp(TestApp.NoStartDelay with { ShowProgressOverlay = showOverlay }) { Clipboard = { Text = clipboard } };
        var overlay = new ProgressOverlayViewModel(app.Typing, app.Hotkeys, app.Settings, app.Time);
        app.Hotkeys.Start();
        return (app, overlay);
    }

    [Fact]
    public void Opens_while_typing_and_closes_a_moment_after_it_is_done() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create("abc");
        Assert.False(overlay.IsOpen);

        await app.Typing.ToggleClipboardTypingAsync();
        Assert.True(overlay.IsOpen);

        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration);
        Assert.False(overlay.IsOpen);
    });

    [Fact]
    public void A_failure_stays_longer_and_opens_it_again_the_next_time() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create(clipboard: null);

        for (var i = 0; i < 2; i++)
        {
            await app.Typing.ToggleClipboardTypingAsync();
            await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration);
            Assert.True(overlay.IsOpen);

            await app.AdvanceAsync(ProgressOverlayViewModel.StoppedDuration);
            Assert.False(overlay.IsOpen);
        }
    });

    [Fact]
    public void Waits_for_the_pointer_to_leave() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create("abc");
        await app.Typing.ToggleClipboardTypingAsync();
        overlay.IsPointerOver = true;

        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration);
        Assert.True(overlay.IsOpen);

        overlay.IsPointerOver = false;
        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration / 2);
        Assert.True(overlay.IsOpen);

        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration / 2);
        Assert.False(overlay.IsOpen);
    });

    [Fact]
    public void Stays_while_there_is_something_to_resume_and_resumes_it() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create("abcd");
        app.InterruptAfter(1);
        await app.Typing.ToggleClipboardTypingAsync();

        await app.AdvanceAsync(TimeSpan.FromHours(1));
        Assert.True(overlay.IsOpen);
        Assert.Equal(AppSettings.DefaultResumeHotkey.GetKeyLabels(), overlay.ResumeKeys);
        Assert.Equal(Strings.Overlay_GiveUp, overlay.DismissLabel);

        await overlay.ResumeCommand.ExecuteAsync(null);
        Assert.Equal("abcd", app.TypedText);
        Assert.Empty(overlay.ResumeKeys);
        Assert.Equal(Strings.Overlay_Close, overlay.DismissLabel);

        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration);
        Assert.False(overlay.IsOpen);
    });

    [Fact]
    public void Closing_it_gives_the_rest_up() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create("abcd");
        app.InterruptAfter(1);
        await app.Typing.ToggleClipboardTypingAsync();

        overlay.DismissCommand.Execute(null);

        Assert.False(overlay.IsOpen);
        Assert.False(app.Typing.CanResume);
        Assert.Equal([AppSettings.DefaultHotkey], app.GlobalHotkeys.Active);
    });

    [Fact]
    public void A_new_text_keeps_it_open_past_the_end_of_the_one_before() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create("abc");
        await app.Typing.ToggleClipboardTypingAsync();
        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration / 2);

        await app.Typing.ToggleClipboardTypingAsync();
        await app.AdvanceAsync(ProgressOverlayViewModel.CompletedDuration / 2);

        Assert.True(overlay.IsOpen);
    });

    [Fact]
    public void Never_opens_when_turned_off_and_closes_when_turned_off_later() => UiContext.Run(async () =>
    {
        var (app, overlay) = Create("abc", showOverlay: false);
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.False(overlay.IsOpen);

        _ = app.Settings.Update(s => s with { ShowProgressOverlay = true });
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.True(overlay.IsOpen);

        _ = app.Settings.Update(s => s with { ShowProgressOverlay = false });
        Assert.False(overlay.IsOpen);
    });
}
