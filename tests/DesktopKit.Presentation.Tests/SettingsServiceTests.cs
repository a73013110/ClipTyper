using System.Text.Json;
using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.Presentation.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public void Loads_the_saved_settings_once_at_construction()
    {
        var app = new SampleApp(new SampleSettings { Count = 7 });

        Assert.Equal(7, app.Settings.Current.Count);
        Assert.Equal(KitStrings.Status_Ready, app.Status.Message);
    }

    [Fact]
    public void A_change_applies_notifies_and_saves_at_once()
    {
        var app = new SampleApp();
        var changes = 0;
        app.Settings.Changed += (_, _) => changes++;

        var changed = app.Settings.Update(s => s with { Count = 5 });

        Assert.True(changed);
        Assert.Equal(1, changes);
        Assert.Equal(5, app.Settings.Current.Count);
        Assert.Equal(app.Settings.Current, app.Store.Saved);
    }

    [Fact]
    public void Out_of_range_values_are_clamped_before_they_apply()
    {
        var app = new SampleApp();

        _ = app.Settings.Update(s => s with { Count = 999 });

        Assert.Equal(10, app.Settings.Current.Count);
    }

    [Fact]
    public void A_change_that_changes_nothing_neither_notifies_nor_saves()
    {
        var app = new SampleApp();
        var changes = 0;
        app.Settings.Changed += (_, _) => changes++;

        var changed = app.Settings.Update(s => s with { Count = s.Count });

        Assert.False(changed);
        Assert.Equal(0, changes);
        Assert.Equal(0, app.Store.Saves);
    }

    [Fact]
    public void A_failed_save_keeps_the_change_for_this_session_and_says_so()
    {
        var app = new SampleApp();
        app.Store.SaveFailure = new IOException("disk full");

        _ = app.Settings.Update(s => s with { Count = 5 });

        Assert.Equal(5, app.Settings.Current.Count);
        Assert.Equal(KitStrings.Status_SettingsNotSaved.Format("disk full"), app.Status.Message);
    }

    [Fact]
    public void A_damaged_file_is_reported_with_the_line_and_where_it_is_kept()
    {
        var app = new SampleApp(problem: new SettingsProblem(new JsonException("bad"), Line: 3, Backup: "C:\\settings.damaged.json"));

        Assert.Equal(KitStrings.Status_SettingsDamaged.Format(3, "C:\\settings.damaged.json"), app.Status.Message);
    }

    [Fact]
    public void A_file_that_cannot_be_opened_is_reported_with_the_reason()
    {
        var app = new SampleApp(problem: new SettingsProblem(new IOException("in use"), Line: null, Backup: null));

        Assert.Equal(KitStrings.Status_SettingsUnreadable.Format("in use"), app.Status.Message);
    }
}
