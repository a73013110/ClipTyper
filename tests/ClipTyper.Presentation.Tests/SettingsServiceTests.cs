using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;

namespace ClipTyper.Presentation.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public void Loads_the_saved_settings_once_at_construction()
    {
        var app = new TestApp(new AppSettings { CountdownSeconds = 7 });

        Assert.Equal(7, app.Settings.Current.CountdownSeconds);
    }

    [Fact]
    public void A_change_applies_notifies_and_saves_at_once()
    {
        var app = new TestApp();
        var changes = 0;
        app.Settings.Changed += (_, _) => changes++;

        var changed = app.Settings.Update(s => s with { CountdownSeconds = 5 });

        Assert.True(changed);
        Assert.Equal(1, changes);
        Assert.Equal(5, app.Settings.Current.CountdownSeconds);
        Assert.Equal(app.Settings.Current, app.Store.Saved);
    }

    [Fact]
    public void Out_of_range_values_are_clamped_before_they_apply()
    {
        var app = new TestApp();

        _ = app.Settings.Update(s => s with { CountdownSeconds = 999 });

        Assert.Equal(AppSettings.MaxCountdownSeconds, app.Settings.Current.CountdownSeconds);
    }

    [Fact]
    public void A_change_that_changes_nothing_neither_notifies_nor_saves()
    {
        var app = new TestApp();
        var changes = 0;
        app.Settings.Changed += (_, _) => changes++;

        var changed = app.Settings.Update(s => s with { CountdownSeconds = s.CountdownSeconds });

        Assert.False(changed);
        Assert.Equal(0, changes);
        Assert.Equal(0, app.Store.Saves);
    }

    [Fact]
    public void A_failed_save_keeps_the_change_for_this_session_and_says_so()
    {
        var app = new TestApp();
        app.Store.SaveFailure = new IOException("disk full");

        _ = app.Settings.Update(s => s with { CountdownSeconds = 5 });

        Assert.Equal(5, app.Settings.Current.CountdownSeconds);
        Assert.Equal(Strings.Status_SettingsNotSaved.Format("disk full"), app.Status.Message);
    }
}
