using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using DesktopKit.Testing.Avalonia;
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

    [Fact]
    public void A_window_follows_the_theme() => UiThread.Run(() =>
    {
        var app = Application.Current!;
        var themes = new ThemeManager(app, AppTheme.Dark);
        var window = new Window();
        themes.Track(window);
        window.Show();
        Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
        Assert.Equal(Color.Parse("#1B1B1E"), ((ISolidColorBrush)window.Background!).Color); // No Mica here.

        // The user's contrast colors on Windows, whichever contrast theme is chosen there; a black one elsewhere.
        themes.RequestedTheme = AppTheme.HighContrast;
        var colors = HighContrastPalette.Current;
        Assert.Equal(HighContrastPalette.IsDark(colors) ? ThemeManager.HighContrastDark : ThemeManager.HighContrastLight, window.ActualThemeVariant);
        Assert.Equal(colors.Window, ((ISolidColorBrush)window.Background!).Color);

        themes.RequestedTheme = AppTheme.Light;
        Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
        Assert.Equal(Color.Parse("#F3F3F6"), ((ISolidColorBrush)window.Background!).Color);
        window.Close();
    });
}
