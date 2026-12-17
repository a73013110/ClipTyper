using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;

namespace ClipTyper.Presentation.Tests;

public sealed class SettingsViewModelTests
{
    private static (TestApp App, SettingsViewModel ViewModel) Create()
    {
        var app = new TestApp();
        app.Hotkeys.Start();
        return (app, new SettingsViewModel(app.Settings, app.Hotkeys, app.Status));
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
    public void Recording_releases_the_hotkey_and_a_valid_combination_ends_it()
    {
        var (app, viewModel) = Create();

        viewModel.IsRecordingHotkey = true;
        Assert.Null(app.GlobalHotkey.Current);

        viewModel.RecordHotkeyCommand.Execute(new KeyCombination(KeyModifiers.Control | KeyModifiers.Alt, 0x77)); // F8

        Assert.False(viewModel.IsRecordingHotkey);
        Assert.Equal("Ctrl+Alt+F8", app.Settings.Current.Hotkey.ToString());
        Assert.Equal(app.Settings.Current.Hotkey, app.GlobalHotkey.Current);
        Assert.Equal(["Ctrl", "Alt", "F8"], viewModel.HotkeyKeys);
    }

    [Fact]
    public void An_unsupported_combination_keeps_recording()
    {
        var (app, viewModel) = Create();
        viewModel.IsRecordingHotkey = true;

        viewModel.RecordHotkeyCommand.Execute(new KeyCombination(KeyModifiers.None, 0x41)); // A, with no modifier

        Assert.True(viewModel.IsRecordingHotkey);
        Assert.Equal(Hotkey.Default, app.Settings.Current.Hotkey);
        Assert.Equal(Strings.Status_HotkeyUnsupported, app.Status.Message);
    }
}
