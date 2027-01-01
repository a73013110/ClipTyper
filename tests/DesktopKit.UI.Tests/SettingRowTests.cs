using System.Windows.Automation;
using System.Windows.Controls;
using DesktopKit.Testing.Wpf;
using DesktopKit.UI.Controls;

namespace DesktopKit.UI.Tests;

public sealed class SettingRowTests
{
    [Fact]
    public void Names_its_control_for_screen_readers() => WpfThread.Run(() =>
    {
        var box = new TextBox();
        var row = new SettingRow { Header = "Width", Content = box };
        Initialize(row);
        Assert.Equal("Width", AutomationProperties.GetName(box));
        Assert.Empty(AutomationProperties.GetHelpText(box));

        row.Description = "In columns.";
        Assert.Equal("In columns.", AutomationProperties.GetHelpText(box));
    });

    [Fact]
    public void Leaves_a_control_that_names_itself() => WpfThread.Run(() =>
    {
        var button = new Button { Content = "Open" };
        var named = new CheckBox();
        AutomationProperties.SetName(named, "Mine");
        Initialize(new SettingRow { Header = "Source", Content = button });
        Initialize(new SettingRow { Header = "Source", Content = named });
        Assert.Empty(AutomationProperties.GetName(button));
        Assert.Equal("Mine", AutomationProperties.GetName(named));
    });

    /// <summary>As XAML does once it has read an element.</summary>
    private static void Initialize(SettingRow row)
    {
        row.BeginInit();
        row.EndInit();
    }
}
