using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;

namespace ClipTyper.Presentation.Tests;

public sealed class SettingsViewModelTests
{
    private static (TestApp App, SettingsViewModel ViewModel) Create()
    {
        var app = new TestApp();
        app.Hotkeys.Start();
        return (app, new SettingsViewModel(app.Settings, app.HotkeyManager, app.LoginStartup, app.Status));
    }

    [Fact]
    public void Editing_a_field_changes_and_saves_the_settings()
    {
        var (app, viewModel) = Create();

        viewModel.CharDelayMs = 42;
        viewModel.InputMode.SelectedIndex = viewModel.InputMode.Titles.ToList().IndexOf(Strings.InputMode_Keyboard);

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

        viewModel.InputMode.SelectedIndex = viewModel.InputMode.Titles.ToList().IndexOf(Strings.InputMode_Keyboard);

        Assert.Equal(Strings.InputMode_KeyboardDescription, viewModel.InputMode.Description);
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
        Assert.Equal(AppSettings.DefaultResumeHotkey, app.Settings.Current.ResumeHotkey);
    }

    [Fact]
    public void The_other_hotkey_s_combination_is_refused()
    {
        var (app, viewModel) = Create();
        viewModel.ResumeHotkey.IsRecording = true;

        viewModel.ResumeHotkey.RecordCommand.Execute(new KeyCombination(AppSettings.DefaultHotkey.Modifiers, AppSettings.DefaultHotkey.VirtualKey));

        Assert.True(viewModel.ResumeHotkey.IsRecording);
        Assert.Equal(AppSettings.DefaultResumeHotkey, app.Settings.Current.ResumeHotkey);
        Assert.Equal(KitStrings.Status_HotkeyInUse.Format(AppSettings.DefaultHotkey), app.Status.Message);
    }
}
