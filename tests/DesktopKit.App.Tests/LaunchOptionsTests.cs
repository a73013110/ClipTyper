namespace DesktopKit.App.Tests;

public sealed class LaunchOptionsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true, "--background")]
    [InlineData(true, "--other", "--BACKGROUND")]
    public void Starts_in_the_background_only_when_asked_to(bool expected, params string[] args) =>
        Assert.Equal(expected, LaunchOptions.Parse(args).StartInBackground);
}
