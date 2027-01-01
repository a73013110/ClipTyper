using Avalonia.Automation;
using Avalonia.Controls;
using DesktopKit.Testing.Avalonia;
using DesktopKit.UI.Controls;

namespace DesktopKit.UI.Tests;

public sealed class SettingRowTests
{
    [Fact]
    public void Names_its_control_for_screen_readers() => UiThread.Run(() =>
    {
        var box = new TextBox();
        var row = new SettingRow { Header = "Width", Content = box };
        Initialize(row);
        Assert.Equal("Width", AutomationProperties.GetName(box));
        Assert.True(string.IsNullOrEmpty(AutomationProperties.GetHelpText(box)));

        row.Description = "In columns.";
        Assert.Equal("In columns.", AutomationProperties.GetHelpText(box));
    });

    [Fact]
    public void Leaves_a_control_that_names_itself() => UiThread.Run(() =>
    {
        var button = new Button { Content = "Open" };
        var named = new ToggleSwitch();
        AutomationProperties.SetName(named, "Mine");
        Initialize(new SettingRow { Header = "Source", Content = button });
        Initialize(new SettingRow { Header = "Source", Content = named });
        Assert.True(string.IsNullOrEmpty(AutomationProperties.GetName(button)));
        Assert.Equal("Mine", AutomationProperties.GetName(named));
    });

    /// <summary>A control is initialized once it is in a window.</summary>
    private static void Initialize(SettingRow row) => new Window { Content = row }.Show();
}
