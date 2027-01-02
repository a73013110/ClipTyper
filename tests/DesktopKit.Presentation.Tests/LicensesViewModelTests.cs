using DesktopKit.Presentation.Resources;

namespace DesktopKit.Presentation.Tests;

public sealed class LicensesViewModelTests
{
    private readonly SampleApp _app = new();

    [Fact]
    public void Reads_the_licenses_when_opened_and_starts_with_the_program()
    {
        var page = _app.Licenses;
        Assert.Empty(page.Components);

        page.IsOpen = true;

        Assert.Equal(["MyApp", "Package"], page.Components.Select(component => component.Name));
        Assert.Same(page.Components[0], page.Selected);
        Assert.Equal("Do as you like.", page.Text);
    }

    [Fact]
    public void Keeps_the_choice_while_another_page_is_open()
    {
        var page = _app.Licenses;
        page.IsOpen = true;
        page.Selected = page.Components[1];

        page.IsOpen = false;
        page.IsOpen = true;

        Assert.Same(page.Components[1], page.Selected);
    }

    [Fact]
    public void Terms_that_came_without_their_text_are_a_link_away()
    {
        var page = _app.Licenses;
        page.IsOpen = true;
        page.Selected = page.Components[1];

        page.OpenWebsiteCommand.Execute(null);

        var terms = new Uri("https://example.com/terms");
        Assert.Equal(KitStrings.Licenses_Elsewhere.Format(terms), page.Text);
        Assert.Equal([terms], _app.Browser.Opened);
    }
}
