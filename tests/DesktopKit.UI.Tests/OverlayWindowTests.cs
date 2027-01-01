using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using DesktopKit.Testing.Wpf;
using DesktopKit.UI.Controls;
using DesktopKit.UI.Theming;

namespace DesktopKit.UI.Tests;

public sealed class OverlayWindowTests
{
    [Fact]
    public void Reopening_an_overlay_on_its_way_out_keeps_it() => WpfThread.Run(() =>
    {
        var overlay = new OverlayWindow { Width = 200, Content = new Border { Height = 40 } };
        overlay.IsOpen = true;
        Assert.True(overlay.IsVisible);

        overlay.IsOpen = false;
        overlay.IsOpen = true;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5));
        Assert.True(overlay.IsVisible);

        overlay.IsOpen = false;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5));
        Assert.False(overlay.IsVisible);
        overlay.Close();
    });

    [Fact]
    public void Only_the_card_of_an_overlay_catches_clicks_not_its_shadow() => WpfThread.Run(() =>
    {
        var overlay = CreateWithCard();
        overlay.IsOpen = true;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5));

        var card = (FrameworkElement)overlay.Content;
        var from = card.PointToScreen(default);
        var to = card.PointToScreen(new Point(card.ActualWidth, card.ActualHeight));
        Assert.Equal(Handle(overlay), WindowAt((from.X + to.X) / 2, (from.Y + to.Y) / 2));

        // On each side, from just outside the card to where the shadow ends.
        for (var distance = 2; distance < card.Margin.Left; distance += 2)
        {
            Assert.DoesNotContain(WindowAt((from.X + to.X) / 2, to.Y + distance), OwnWindows());
            Assert.DoesNotContain(WindowAt((from.X + to.X) / 2, from.Y - distance), OwnWindows());
            Assert.DoesNotContain(WindowAt(from.X - distance, (from.Y + to.Y) / 2), OwnWindows());
            Assert.DoesNotContain(WindowAt(to.X + distance, (from.Y + to.Y) / 2), OwnWindows());
        }

        overlay.Close();
    });

    private static OverlayWindow CreateWithCard()
    {
        var resources = new ResourceDictionary
        {
            MergedDictionaries =
            {
                new ResourceDictionary { Source = new Uri("pack://application:,,,/DesktopKit.UI;component/Themes/DesignSystem.xaml") },
            },
        };
        _ = new ThemeManager(resources, AppTheme.Light);
        return new OverlayWindow
        {
            Resources = resources,
            Width = 240,
            Content = new ContentControl { Style = (Style)resources["Flyout"], Content = new Border { Height = 40 } },
        };
    }

    private static nint Handle(Window window) => new WindowInteropHelper(window).Handle;

    private static IEnumerable<nint> OwnWindows() => PresentationSource.CurrentSources.OfType<HwndSource>().Select(source => source.Handle);

    /// <summary>The window that a click at a point of the screen goes to.</summary>
    private static nint WindowAt(double x, double y) => WindowFromPoint(new POINT { X = (int)x, Y = (int)y });

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}
