using DesktopKit.Windows.Desktop;

namespace DesktopKit.Windows.Tests;

public sealed class DefaultWebBrowserTests
{
    /// <summary>The Windows shell would run the program or open the file.</summary>
    [Theory]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("ms-settings:about")]
    [InlineData("calc.exe")]
    public void Refuses_what_is_no_web_address(string address) =>
        Assert.Throws<ArgumentException>(() => new DefaultWebBrowser().Open(new Uri(address, UriKind.RelativeOrAbsolute)));
}
