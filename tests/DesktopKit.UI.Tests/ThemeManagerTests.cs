using DesktopKit.UI.Theming;

namespace DesktopKit.UI.Tests;

public sealed class ThemeManagerTests
{
    [Theory]
    [InlineData(null, AppTheme.Dark, AppTheme.Dark)]
    [InlineData(null, AppTheme.HighContrast, AppTheme.HighContrast)]
    [InlineData(AppTheme.Light, AppTheme.Dark, AppTheme.Light)]
    [InlineData(AppTheme.Dark, AppTheme.Light, AppTheme.Dark)]
    [InlineData(AppTheme.Dark, AppTheme.HighContrast, AppTheme.HighContrast)]
    public void The_requested_theme_wins_over_windows_except_in_high_contrast(AppTheme? requested, AppTheme system, AppTheme expected) =>
        Assert.Equal(expected, ThemeManager.Resolve(requested, system));
}
