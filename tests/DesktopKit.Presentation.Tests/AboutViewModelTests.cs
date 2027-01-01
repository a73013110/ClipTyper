using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;

namespace DesktopKit.Presentation.Tests;

public sealed class AboutViewModelTests
{
    private static AboutViewModel Create(SampleApp app) => new(app.Info, app.Browser, app.Status);

    [Fact]
    public void Shows_the_abbreviated_commit_and_the_repository_without_its_scheme()
    {
        var viewModel = Create(new SampleApp());

        Assert.Equal(KitStrings.About_Commit.Format("0123456"), viewModel.Build);
        Assert.Equal("example.com/me/my-app", viewModel.RepositoryName);
    }

    [Fact]
    public void Says_nothing_of_a_commit_the_build_did_not_know()
    {
        var app = new SampleApp();

        Assert.Null(new AboutViewModel(app.Info with { Commit = null }, app.Browser, app.Status).Build);
    }

    [Fact]
    public void A_link_opens_in_the_browser()
    {
        var app = new SampleApp();

        Create(app).OpenLinkCommand.Execute(app.Info.LicensePage);

        Assert.Equal([app.Info.LicensePage], app.Browser.Opened);
        Assert.Equal(KitStrings.Status_Ready, app.Status.Message);
    }

    [Fact]
    public void Without_a_browser_the_status_says_where_to_go()
    {
        var app = new SampleApp();
        app.Browser.IsMissing = true;

        Create(app).OpenLinkCommand.Execute(app.Info.Repository);

        Assert.Equal(KitStrings.Status_BrowserUnavailable.Format(app.Info.Repository), app.Status.Message);
    }
}
