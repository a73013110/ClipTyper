using System.Windows.Media;
using DesktopKit.UI.Theming;

namespace DesktopKit.UI.Tests;

public sealed class WindowFrameTests
{
    [Fact]
    public void Color_ref_puts_red_in_the_low_byte() =>
        Assert.Equal(0x00332211u, WindowFrame.ToColorRef(Color.FromArgb(0xFF, 0x11, 0x22, 0x33)));
}
