using Avalonia;
using DesktopKit.Testing.Avalonia;
using DesktopKit.UI.Themes;

namespace DesktopKit.UI.Tests;

public sealed class StyleTests
{
    [Fact]
    public void Every_control_theme_works_in_every_state_and_theme() => UiThread.Run(() =>
    {
        var (problems, themes) = ThemeInspection.Inspect(Application.Current!.Styles.OfType<DesignSystem>().Single());
        Assert.NotEqual(0, themes);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    });
}
