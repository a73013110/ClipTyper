using System.Windows.Controls;
using DesktopKit.Testing.Wpf;
using DesktopKit.UI.Controls;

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
}
