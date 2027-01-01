using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;
using DesktopKit.Testing;

namespace ClipTyper.Presentation.Tests;

public sealed class HotkeyServiceTests
{
    [Fact]
    public void Start_registers_the_saved_hotkey()
    {
        var app = new TestApp();

        app.Hotkeys.Start();

        Assert.Equal([app.Settings.Current.Hotkey], app.GlobalHotkeys.Active);
    }

    [Fact]
    public void A_hotkey_held_by_another_program_is_reported()
    {
        var app = new TestApp();
        app.GlobalHotkeys.Taken.Add(AppSettings.DefaultHotkey);

        app.Hotkeys.Start();

        Assert.Empty(app.GlobalHotkeys.Active);
        Assert.Equal(KitStrings.Status_HotkeyUnavailable.Format(AppSettings.DefaultHotkey), app.Status.Message);
    }

    [Fact]
    public void A_new_hotkey_in_the_settings_is_registered()
    {
        var app = new TestApp();
        app.Hotkeys.Start();
        var hotkey = Hotkey.Parse("Ctrl+Alt+F8");

        _ = app.Settings.Update(s => s with { Hotkey = hotkey });

        Assert.Equal([hotkey], app.GlobalHotkeys.Active);
    }

    [Fact]
    public void Other_settings_do_not_register_the_hotkey_again()
    {
        var app = new TestApp();
        app.Hotkeys.Start();

        _ = app.Settings.Update(s => s with { CountdownSeconds = 9 });

        Assert.Single(app.GlobalHotkeys.Registrations);
    }

    [Fact]
    public void Pressing_the_hotkey_types_the_clipboard() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abc" } };
        app.Hotkeys.Start();

        app.GlobalHotkeys.Press(AppSettings.DefaultHotkey);
        while (app.Typing.IsBusy)
        {
            await Task.Yield();
        }

        Assert.Equal("abc", app.TypedText);
    });

    [Fact]
    public void The_resume_hotkey_is_registered_only_while_there_is_something_to_resume() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcd" } };
        app.Hotkeys.Start();
        Assert.Equal([AppSettings.DefaultHotkey], app.GlobalHotkeys.Active);

        app.InterruptAfter(1);
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.Equal([AppSettings.DefaultHotkey, AppSettings.DefaultResumeHotkey], app.GlobalHotkeys.Active);
        Assert.Equal(AppSettings.DefaultResumeHotkey, app.Hotkeys.ActiveResumeHotkey);

        app.GlobalHotkeys.Press(AppSettings.DefaultResumeHotkey);
        Assert.Equal([AppSettings.DefaultHotkey], app.GlobalHotkeys.Active); // Released while it types.
        while (app.Typing.IsBusy)
        {
            await Task.Yield();
        }

        Assert.Equal("abcd", app.TypedText);
        Assert.Equal([AppSettings.DefaultHotkey], app.GlobalHotkeys.Active);
        Assert.Null(app.Hotkeys.ActiveResumeHotkey);
    });

    [Fact]
    public void A_resume_hotkey_held_by_another_program_is_reported_and_not_offered() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcd" } };
        app.GlobalHotkeys.Taken.Add(AppSettings.DefaultResumeHotkey);
        app.Hotkeys.Start();
        app.InterruptAfter(1);

        await app.Typing.ToggleClipboardTypingAsync();

        Assert.Null(app.Hotkeys.ActiveResumeHotkey);
        Assert.Equal(KitStrings.Status_HotkeyUnavailable.Format(AppSettings.DefaultResumeHotkey), app.Status.Message);
    });
}
