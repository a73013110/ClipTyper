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

        Assert.Equal(app.Settings.Current.Hotkey, app.GlobalHotkey.Current);
    }

    [Fact]
    public void A_hotkey_held_by_another_program_is_reported()
    {
        var app = new TestApp();
        app.GlobalHotkey.Taken.Add(Hotkey.Default);

        app.Hotkeys.Start();

        Assert.Null(app.GlobalHotkey.Current);
        Assert.Equal(Strings.Status_HotkeyUnavailable.Format(Hotkey.Default), app.Status.Message);
    }

    [Fact]
    public void A_new_hotkey_in_the_settings_is_registered()
    {
        var app = new TestApp();
        app.Hotkeys.Start();
        var hotkey = Parse("Ctrl+Alt+F8");

        _ = app.Settings.Update(s => s with { Hotkey = hotkey });

        Assert.Equal(hotkey, app.GlobalHotkey.Current);
    }

    [Fact]
    public void Other_settings_do_not_register_the_hotkey_again()
    {
        var app = new TestApp();
        app.Hotkeys.Start();

        _ = app.Settings.Update(s => s with { CountdownSeconds = 9 });

        Assert.Single(app.GlobalHotkey.Registrations);
    }

    [Fact]
    public void The_hotkey_is_released_while_suspended_and_registered_again_after()
    {
        var app = new TestApp();
        app.Hotkeys.Start();

        var outer = app.Hotkeys.Suspend();
        var inner = app.Hotkeys.Suspend();
        Assert.Null(app.GlobalHotkey.Current);

        inner.Dispose();
        Assert.Null(app.GlobalHotkey.Current);

        outer.Dispose();
        outer.Dispose(); // A second dispose is harmless.
        Assert.Equal(app.Settings.Current.Hotkey, app.GlobalHotkey.Current);
        Assert.Equal(2, app.GlobalHotkey.Registrations.Count);
    }

    [Fact]
    public Task Pressing_the_hotkey_types_the_clipboard() => TestApp.RunOnClock(() =>
    {
        var app = new TestApp();
        app.Clipboard.Text = "abc";
        app.Hotkeys.Start();

        app.GlobalHotkey.Press();
        app.Time.Advance(TimeSpan.FromSeconds(5)); // The typing engine's start delay.

        Assert.Equal(3, app.Platform.Sender.Sent.Count);
        return Task.CompletedTask;
    });
}
