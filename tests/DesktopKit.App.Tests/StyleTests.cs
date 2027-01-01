using Avalonia;
using DesktopKit.App.Themes;
using DesktopKit.Testing.Avalonia;

namespace DesktopKit.App.Tests;

public sealed class StyleTests
{
    [Fact]
    public void Every_control_theme_works_in_every_state_and_theme() => UiThread.Run(() =>
    {
        var (problems, themes) = ThemeInspection.Inspect(Application.Current!.Styles.OfType<Kit>().Single());
        Assert.NotEqual(0, themes);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    });
}
