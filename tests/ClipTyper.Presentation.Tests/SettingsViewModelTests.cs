using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;

namespace ClipTyper.Presentation.Tests;

public sealed class SettingsViewModelTests
{
    private static (TestApp App, SettingsViewModel ViewModel) Create()
    {
        var app = new TestApp();
        app.Hotkeys.Start();
        return (app, new SettingsViewModel(app.Settings, app.Hotkeys, app.LoginStartup, app.Status));
    }

    [Fact]
    public void Editing_a_field_changes_and_saves_the_settings()
    {
        var (app, viewModel) = Create();

        viewModel.CharDelayMs = 42;
        viewModel.InputMode = InputMode.Keyboard;

        Assert.Equal(42, app.Settings.Current.Typing.Pacing.CharDelayMs);
        Assert.Equal(InputMode.Keyboard, app.Store.Saved?.Typing.Mode);
    }

    [Fact]
    public void A_clamped_value_is_shown_as_it_applies()
    {
        var (_, viewModel) = Create();
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.CountdownSeconds = 999;

        Assert.Equal(AppSettings.MaxCountdownSeconds, viewModel.CountdownSeconds);
        Assert.NotEmpty(changed);
    }

    [Fact]
    public void Entering_the_same_out_of_range_value_again_still_refreshes_the_field()
    {
        var (_, viewModel) = Create();
        viewModel.CountdownSeconds = 999;
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.CountdownSeconds = 1000;

        Assert.Equal([nameof(SettingsViewModel.CountdownSeconds)], changed);
    }

    [Fact]
    public void Each_input_mode_has_its_own_description()
    {
        var (_, viewModel) = Create();

        viewModel.InputMode = InputMode.Keyboard;

        Assert.Equal(Strings.InputMode_KeyboardDescription, viewModel.InputModeDescription);
    }

    [Fact]
    public void The_theme_offers_every_preference()
    {
        var (app, viewModel) = Create();
        Assert.Equal(Enum.GetValues<ThemePreference>(), SettingsViewModel.Themes.Select(option => option.Value));

        viewModel.Theme = ThemePreference.Dark;

        Assert.Equal(ThemePreference.Dark, app.Store.Saved?.Theme);
    }

    [Fact]
    public void Starting_at_login_is_off_until_turned_on_and_asked_of_the_system()
    {
        var (app, viewModel) = Create();
        Assert.False(viewModel.StartsAtLogin);

        viewModel.StartsAtLogin = true;
        Assert.True(app.LoginStartup.IsEnabled);

        app.LoginStartup.IsEnabled = false; // Turned off in Windows.
        Assert.False(viewModel.StartsAtLogin);
    }

    [Fact]
    public void A_refused_change_of_starting_at_login_shows_what_still_applies_and_why()
    {
        var (app, viewModel) = Create();
        app.LoginStartup.Failure = new UnauthorizedAccessException("no access");
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.StartsAtLogin = true;

        Assert.False(viewModel.StartsAtLogin);
        Assert.Equal([nameof(SettingsViewModel.StartsAtLogin)], changed);
        Assert.Equal(Strings.Status_LoginStartupNotChanged.Format("no access"), app.Status.Message);
    }

    [Fact]
    public void Recording_releases_the_hotkeys_and_a_valid_combination_ends_it()
    {
        var (app, viewModel) = Create();
        var setting = viewModel.TypeHotkey;

        setting.IsRecording = true;
        Assert.Empty(app.GlobalHotkeys.Active);

        setting.RecordCommand.Execute(new KeyCombination(KeyModifiers.Control | KeyModifiers.Alt, 0x77)); // F8

        Assert.False(setting.IsRecording);
        Assert.Equal("Ctrl+Alt+F8", app.Settings.Current.Hotkey.ToString());
        Assert.Equal([app.Settings.Current.Hotkey], app.GlobalHotkeys.Active);
        Assert.Equal(["Ctrl", "Alt", "F8"], setting.Keys);
        Assert.Equal(Hotkey.DefaultResume, app.Settings.Current.ResumeHotkey);
    }

    [Fact]
    public void An_unsupported_combination_keeps_recording()
    {
        var (app, viewModel) = Create();
        viewModel.TypeHotkey.IsRecording = true;

        viewModel.TypeHotkey.RecordCommand.Execute(new KeyCombination(KeyModifiers.None, 0x41)); // A, with no modifier

        Assert.True(viewModel.TypeHotkey.IsRecording);
        Assert.Equal(Hotkey.Default, app.Settings.Current.Hotkey);
        Assert.Equal(Strings.Status_HotkeyUnsupported, app.Status.Message);
    }

    [Fact]
    public void The_other_hotkey_s_combination_is_refused()
    {
        var (app, viewModel) = Create();
        viewModel.ResumeHotkey.IsRecording = true;

        viewModel.ResumeHotkey.RecordCommand.Execute(new KeyCombination(Hotkey.Default.Modifiers, Hotkey.Default.VirtualKey));

        Assert.True(viewModel.ResumeHotkey.IsRecording);
        Assert.Equal(Hotkey.DefaultResume, app.Settings.Current.ResumeHotkey);
        Assert.Equal(Strings.Status_HotkeyInUse.Format(Hotkey.Default), app.Status.Message);
    }
}
