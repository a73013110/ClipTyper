using Avalonia.Headless;
using DesktopKit.Testing.Avalonia;
using StarterApp.App.Views;

[assembly: AvaloniaTestApplication(typeof(StarterApp.App.App))]

namespace StarterApp.App.Tests;

public sealed class AppTests
{
    [Fact]
    public void Every_page_opens_in_every_theme_with_nothing_wrong()
    {
        var problems = AppInspection.Inspect<ShellWindow>(Composition.ConfigureServices);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
