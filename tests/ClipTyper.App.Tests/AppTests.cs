using Avalonia.Headless;
using ClipTyper.App.Views;
using DesktopKit.Testing.Avalonia;

[assembly: AvaloniaTestApplication(typeof(ClipTyper.App.App))]

namespace ClipTyper.App.Tests;

public sealed class AppTests
{
    [Fact]
    public void Every_page_opens_in_every_theme_with_nothing_wrong()
    {
        var problems = AppInspection.Inspect<ShellWindow>(Composition.ConfigureServices);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
