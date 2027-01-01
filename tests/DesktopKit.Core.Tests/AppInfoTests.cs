namespace DesktopKit.Presentation.Tests;

public sealed class AppInfoTests
{
    /// <summary>Every assembly of the solution gets the same properties, so this one stands in for the program.</summary>
    [Fact]
    public void The_build_writes_everything_the_about_page_shows()
    {
        var info = AppInfo.FromAssembly(typeof(AppInfo).Assembly);

        Assert.NotEmpty(info.Name);
        Assert.NotEmpty(info.Description);
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$", info.Version);
        Assert.NotEmpty(info.Copyright);
        Assert.NotEmpty(info.License);
        Assert.Equal(Uri.UriSchemeHttps, info.Repository.Scheme);
        Assert.Equal($"{info.Repository}/blob/HEAD/LICENSE", info.LicensePage.AbsoluteUri);
        Assert.Equal($"{info.Repository}/blob/HEAD/THIRD-PARTY-NOTICES.txt", info.ThirdPartyNoticesPage.AbsoluteUri);
    }

    [Theory]
    [InlineData("1.2.3", "1.2.3", null)]
    [InlineData("1.2.3+0123abc", "1.2.3", "0123abc")]
    [InlineData("1.2.3-beta.1+0123abc", "1.2.3-beta.1", "0123abc")]
    public void The_commit_is_told_apart_from_the_version(string stamped, string version, string? commit) =>
        Assert.Equal((version, commit), AppInfo.ParseVersion(stamped));

    [Fact]
    public void An_assembly_without_the_properties_is_refused() =>
        Assert.Throws<InvalidOperationException>(() => AppInfo.FromAssembly(typeof(FactAttribute).Assembly));
}
