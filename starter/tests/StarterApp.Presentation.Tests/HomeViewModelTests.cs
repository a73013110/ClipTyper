using StarterApp.Core.Settings;
using StarterApp.Presentation.ViewModels;

namespace StarterApp.Presentation.Tests;

public sealed class HomeViewModelTests
{
    [Fact]
    public void Greets_by_name_once_there_is_one()
    {
        var app = new TestApp();
        var home = new HomeViewModel(app.Settings, app.Status);
        Assert.Equal("你好", home.Greeting);

        Assert.PropertyChanged(home, nameof(home.Greeting), () => app.Settings.Update(s => s with { UserName = " 小明 " }));
        Assert.Equal("你好，小明", home.Greeting);
    }

    [Fact]
    public void Says_when_the_action_is_done()
    {
        var app = new TestApp();
        new HomeViewModel(app.Settings, app.Status).ActCommand.Execute(null);
        Assert.Equal("動作完成。", app.Status.Message);
    }
}
