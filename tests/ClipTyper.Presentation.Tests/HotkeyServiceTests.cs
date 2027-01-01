using ClipTyper.Core.Input;
using ClipTyper.Presentation.Resources;

namespace ClipTyper.Presentation.Tests;

public sealed class HotkeyServiceTests
{
    private static Hotkey Parse(string text) => Hotkey.TryParse(text, out var hotkey) ? hotkey : throw new ArgumentException(text);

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
        app.GlobalHotkeys.Taken.Add(Hotkey.Default);

        app.Hotkeys.Start();

        Assert.Empty(app.GlobalHotkeys.Active);
        Assert.Equal(Strings.Status_HotkeyUnavailable.Format(Hotkey.Default), app.Status.Message);
    }

    [Fact]
    public void A_new_hotkey_in_the_settings_is_registered()
    {
        var app = new TestApp();
        app.Hotkeys.Start();
        var hotkey = Parse("Ctrl+Alt+F8");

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
    public void The_hotkey_is_released_while_suspended_and_registered_again_after()
    {
        var app = new TestApp();
        app.Hotkeys.Start();

        var outer = app.Hotkeys.Suspend();
        var inner = app.Hotkeys.Suspend();
        Assert.Empty(app.GlobalHotkeys.Active);

        inner.Dispose();
        Assert.Empty(app.GlobalHotkeys.Active);

        outer.Dispose();
        outer.Dispose(); // A second dispose is harmless.
        Assert.Equal([app.Settings.Current.Hotkey], app.GlobalHotkeys.Active);
        Assert.Equal(2, app.GlobalHotkeys.Registrations.Count);
    }

    [Fact]
    public void Pressing_the_hotkey_types_the_clipboard() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abc" } };
        app.Hotkeys.Start();

        app.GlobalHotkeys.Press(Hotkey.Default);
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
        Assert.Equal([Hotkey.Default], app.GlobalHotkeys.Active);

        app.InterruptAfter(1);
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.Equal([Hotkey.Default, Hotkey.DefaultResume], app.GlobalHotkeys.Active);
        Assert.Equal(Hotkey.DefaultResume, app.Hotkeys.ActiveResumeHotkey);

        app.GlobalHotkeys.Press(Hotkey.DefaultResume);
        Assert.Equal([Hotkey.Default], app.GlobalHotkeys.Active); // Released while it types.
        while (app.Typing.IsBusy)
        {
            await Task.Yield();
        }

        Assert.Equal("abcd", app.TypedText);
        Assert.Equal([Hotkey.Default], app.GlobalHotkeys.Active);
        Assert.Null(app.Hotkeys.ActiveResumeHotkey);
    });

    [Fact]
    public void A_resume_hotkey_held_by_another_program_is_reported_and_not_offered() => UiContext.Run(async () =>
    {
        var app = new TestApp(TestApp.NoStartDelay) { Clipboard = { Text = "abcd" } };
        app.GlobalHotkeys.Taken.Add(Hotkey.DefaultResume);
        app.Hotkeys.Start();
        app.InterruptAfter(1);

        await app.Typing.ToggleClipboardTypingAsync();

        Assert.Null(app.Hotkeys.ActiveResumeHotkey);
        Assert.Equal(Strings.Status_HotkeyUnavailable.Format(Hotkey.DefaultResume), app.Status.Message);
    });
}
