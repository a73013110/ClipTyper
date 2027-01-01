using ClipTyper.Presentation.ViewModels;

namespace ClipTyper.Presentation.Tests;

public sealed class ShellViewModelTests
{
    private static (TestApp App, ShellViewModel Shell) Create()
    {
        var app = new TestApp();
        return (app, new ShellViewModel(
            new EditorViewModel(app.Typing),
            new SettingsViewModel(app.Settings, app.Hotkeys, app.LoginStartup, app.Status),
            new AboutViewModel(app.Info, app.Browser, app.Status),
            app.Typing,
            app.Status,
            app.Settings,
            app.Hotkeys));
    }

    /// <summary>The pages open now, of which there is always exactly one.</summary>
    private static PageViewModel OpenPage(ShellViewModel shell) =>
        Assert.Single(new PageViewModel[] { shell.Editor, shell.SettingsPage, shell.AboutPage }, page => page.IsOpen);

    [Fact]
    public void Starts_with_the_editor()
    {
        var (_, shell) = Create();

        Assert.Same(shell.Editor, OpenPage(shell));
    }

    [Fact]
    public void Opening_a_page_closes_the_one_that_was_open()
    {
        var (_, shell) = Create();

        shell.SettingsPage.IsOpen = true;
        Assert.Same(shell.SettingsPage, OpenPage(shell));

        shell.AboutPage.IsOpen = true;
        Assert.Same(shell.AboutPage, OpenPage(shell));
    }

    [Fact]
    public void Closing_a_page_goes_back_to_the_editor()
    {
        var (_, shell) = Create();
        shell.SettingsPage.IsOpen = true;
        shell.AboutPage.IsOpen = true;

        shell.AboutPage.IsOpen = false;

        Assert.Same(shell.Editor, OpenPage(shell));
    }

    [Fact]
    public void The_editor_gives_way_only_to_another_page()
    {
        var (_, shell) = Create();

        shell.Editor.IsOpen = false;

        Assert.Same(shell.Editor, OpenPage(shell));
    }

    [Fact]
    public void Opening_the_settings_reads_them_again()
    {
        var (app, shell) = Create();
        var shown = shell.SettingsPage.StartsAtLogin;
        shell.SettingsPage.PropertyChanged += (_, e) =>
            shown = string.IsNullOrEmpty(e.PropertyName) ? shell.SettingsPage.StartsAtLogin : shown;

        app.LoginStartup.IsEnabled = true; // Turned on in Windows.
        shell.SettingsPage.IsOpen = true;

        Assert.True(shown);
    }
}
