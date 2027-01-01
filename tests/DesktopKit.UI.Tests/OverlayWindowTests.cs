using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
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
    public void The_shadow_of_an_overlay_lets_clicks_through_to_the_window_behind() => WpfThread.Run(() =>
    {
        var behind = new Window
        {
            WindowStyle = WindowStyle.None,
            WindowState = WindowState.Maximized,
            Background = Brushes.White,
            ShowActivated = false,
            Topmost = true, // Above whatever else is on the screen; the overlay goes on top of it.
        };
        behind.Show();
        var overlay = CreateWithCard();
        overlay.IsOpen = true;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5));

        var card = (FrameworkElement)overlay.Content;
        var from = card.PointToScreen(default);
        var to = card.PointToScreen(new Point(card.ActualWidth, card.ActualHeight));
        var middle = new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2);
        Assert.Equal(Handle(overlay), WindowAt(middle.X, middle.Y));
        Assert.InRange(Brightness(middle.X, to.Y + 4), 100, 250); // There is a shadow.
        for (var distance = 2; distance < card.Margin.Left; distance += 2)
        {
            Assert.Equal(Handle(behind), WindowAt(middle.X, from.Y - distance));
            Assert.Equal(Handle(behind), WindowAt(middle.X, to.Y + distance));
            Assert.Equal(Handle(behind), WindowAt(from.X - distance, middle.Y));
            Assert.Equal(Handle(behind), WindowAt(to.X + distance, middle.Y));
        }

        overlay.IsOpen = false;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5));
        Assert.Equal(255, Brightness(middle.X, to.Y + 4)); // It went with the overlay.
        overlay.Close();
        behind.Close();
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

    /// <summary>The window that a click at a point of the screen goes to.</summary>
    private static nint WindowAt(double x, double y) => WindowFromPoint(new POINT { X = (int)x, Y = (int)y });

    /// <summary>Of a gray pixel of the screen, from 0 to 255.</summary>
    private static int Brightness(double x, double y)
    {
        var screen = GetDC(0);
        var color = GetPixel(screen, (int)x, (int)y);
        _ = ReleaseDC(0, screen);
        return (int)(color & 0xFF);
    }

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(POINT point);

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint hwnd, nint dc);

    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(nint dc, int x, int y);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}
