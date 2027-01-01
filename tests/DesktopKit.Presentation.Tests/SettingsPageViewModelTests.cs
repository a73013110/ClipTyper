using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;

namespace DesktopKit.Presentation.Tests;

public sealed class SettingsPageViewModelTests
{
    private readonly SampleApp _app = new();
    private readonly SampleSettingsPage _page;
    private readonly List<string?> _changed = [];

    public SettingsPageViewModelTests()
    {
        _page = new SampleSettingsPage(_app);
        _page.PropertyChanged += (_, e) => _changed.Add(e.PropertyName);
    }

    [Fact]
    public void A_value_that_is_corrected_back_to_what_it_was_still_refreshes_its_field()
    {
        _page.Count = 999;
        _changed.Clear();

        _page.Count = 1000;

        Assert.Equal(10, _page.Count);
        Assert.Equal([nameof(SampleSettingsPage.Count)], _changed);
    }

    [Fact]
    public void The_theme_offers_every_preference()
    {
        Assert.Equal(Enum.GetValues<ThemePreference>().Length, _page.Theme.Titles.Count);
        Assert.Equal(KitStrings.Theme_System, _page.Theme.Titles[_page.Theme.SelectedIndex]);

        _page.Theme.SelectedIndex = _page.Theme.Titles.ToList().IndexOf(KitStrings.Theme_Dark);

        Assert.Equal(ThemePreference.Dark, _app.Store.Saved?.Theme);
    }

    [Fact]
    public void Starting_at_login_is_asked_of_the_system_each_time_the_page_opens()
    {
        Assert.False(_page.StartsAtLogin);

        _page.StartsAtLogin = true;
        Assert.True(_app.LoginStartup.IsEnabled);

        _app.LoginStartup.IsEnabled = false; // Turned off in Windows.
        _changed.Clear();
        _page.IsOpen = true;
        Assert.False(_page.StartsAtLogin);
        Assert.Contains(string.Empty, _changed); // Every field is read again.
    }

    [Fact]
    public void A_refused_change_of_starting_at_login_shows_what_still_applies_and_why()
    {
        _app.LoginStartup.Failure = new UnauthorizedAccessException("no access");

        _page.StartsAtLogin = true;

        Assert.False(_page.StartsAtLogin);
        Assert.Equal([nameof(SampleSettingsPage.StartsAtLogin)], _changed);
        Assert.Equal(KitStrings.Status_LoginStartupNotChanged.Format("no access"), _app.Status.Message);
    }

    [Fact]
    public void A_valid_combination_is_saved_and_ends_recording()
    {
        var binding = _app.Hotkeys.Bind(() => { });
        binding.Hotkey = _page.Open.Hotkey;
        var keysChanged = false;
        _page.Open.PropertyChanged += (_, e) => keysChanged |= e.PropertyName == nameof(HotkeySettingViewModel.Keys);

        _page.Open.IsRecording = true;
        Assert.Empty(_app.GlobalHotkeys.Active);

        _page.Open.RecordCommand.Execute(new KeyCombination(KeyModifiers.Control | KeyModifiers.Alt, 0x77)); // F8

        Assert.False(_page.Open.IsRecording);
        Assert.Equal(["Ctrl", "Alt", "F8"], _page.Open.Keys);
        Assert.True(keysChanged);
        Assert.Equal(Hotkey.Parse("Ctrl+Alt+F8"), _app.Store.Saved?.Open);
        Assert.Single(_app.GlobalHotkeys.Active);
    }

    [Fact]
    public void An_unsupported_combination_keeps_recording()
    {
        _page.Open.IsRecording = true;

        _page.Open.RecordCommand.Execute(new KeyCombination(KeyModifiers.None, 0x41)); // A, with no modifier

        Assert.True(_page.Open.IsRecording);
        Assert.Equal(0, _app.Store.Saves);
        Assert.Equal(KitStrings.Status_HotkeyUnsupported, _app.Status.Message);
    }

    [Fact]
    public void A_combination_another_hotkey_of_the_page_has_is_refused_but_its_own_is_not()
    {
        var taken = _page.Close.Hotkey;
        _page.Open.IsRecording = true;

        _page.Open.RecordCommand.Execute(new KeyCombination(taken.Modifiers, taken.VirtualKey));

        Assert.True(_page.Open.IsRecording);
        Assert.Equal(KitStrings.Status_HotkeyInUse.Format(taken), _app.Status.Message);

        _page.Open.RecordCommand.Execute(new KeyCombination(_page.Open.Hotkey.Modifiers, _page.Open.Hotkey.VirtualKey));
        Assert.False(_page.Open.IsRecording);
    }

    private sealed class SampleSettingsPage : SettingsPageViewModel<SampleSettings>
    {
        public SampleSettingsPage(SampleApp app)
            : base(app.Settings, app.Hotkeys, app.LoginStartup, app.Status)
        {
            Open = AddHotkey(s => s.Open, (s, hotkey) => s with { Open = hotkey });
            Close = AddHotkey(s => s.Close, (s, hotkey) => s with { Close = hotkey });
        }

        public HotkeySettingViewModel Open { get; }

        public HotkeySettingViewModel Close { get; }

        public int Count
        {
            get => Current.Count;
            set => Update(s => s with { Count = value });
        }
    }
}
