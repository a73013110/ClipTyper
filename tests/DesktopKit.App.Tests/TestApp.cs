using Avalonia;
using Avalonia.Headless;
using DesktopKit.App.Themes;
using DesktopKit.App.Views;

[assembly: AvaloniaTestApplication(typeof(DesktopKit.App.Tests.TestApp))]

namespace DesktopKit.App.Tests;

/// <summary>An app with nothing but DesktopKit's styles and views, as an app adds them.</summary>
public sealed class TestApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new Kit());
        DataTemplates.Add(new KitViews());
    }
}
