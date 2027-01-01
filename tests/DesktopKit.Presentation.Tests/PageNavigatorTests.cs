using DesktopKit.Presentation.ViewModels;

namespace DesktopKit.Presentation.Tests;

public sealed class PageNavigatorTests
{
    private readonly SamplePage _home = new("Home");
    private readonly SamplePage _first = new("First");
    private readonly SamplePage _second = new("Second");
    private readonly PageNavigator _navigator;

    public PageNavigatorTests() => _navigator = new PageNavigator([_home, _first, _second]);

    /// <summary>The page open now, of which there is always exactly one.</summary>
    private PageViewModel OpenPage => Assert.Single(_navigator.Pages, page => page.IsOpen);

    [Fact]
    public void Starts_with_the_first_page_and_offers_the_others()
    {
        Assert.Same(_home, OpenPage);
        Assert.Equal([_first, _second], _navigator.Others);
    }

    [Fact]
    public void Opening_a_page_closes_the_one_that_was_open()
    {
        _first.IsOpen = true;
        Assert.Same(_first, OpenPage);

        _second.IsOpen = true;
        Assert.Same(_second, OpenPage);
        Assert.Equal(1, _second.Openings);
    }

    [Fact]
    public void Closing_a_page_goes_back_to_the_first()
    {
        _first.IsOpen = true;
        _second.IsOpen = true;

        _second.IsOpen = false;

        Assert.Same(_home, OpenPage);
    }

    [Fact]
    public void The_first_page_gives_way_only_to_another()
    {
        _home.IsOpen = false;

        Assert.Same(_home, OpenPage);
    }

    [Fact]
    public void Without_a_page_there_is_no_app() => Assert.Throws<ArgumentException>(() => new PageNavigator([]));

    private sealed class SamplePage(string id) : PageViewModel
    {
        public int Openings { get; private set; }

        public override string Id => id;

        public override string Title => id;

        public override string Icon => "?";

        protected override void OnOpening() => Openings++;
    }
}
