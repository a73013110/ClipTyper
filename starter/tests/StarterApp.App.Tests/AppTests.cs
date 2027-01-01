using StarterApp.App.Views;
using DesktopKit.Testing.Wpf;

namespace StarterApp.App.Tests;

public sealed class AppTests
{
    [Fact]
    public void Every_page_opens_in_every_theme_with_nothing_wrong() =>
        Assert.Empty(AppInspection.Inspect<App, ShellWindow>(Composition.ConfigureServices));
}
