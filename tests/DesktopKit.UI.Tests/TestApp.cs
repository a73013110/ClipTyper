using Avalonia;
using Avalonia.Headless;
using DesktopKit.UI.Themes;

[assembly: AvaloniaTestApplication(typeof(DesktopKit.UI.Tests.TestApp))]

namespace DesktopKit.UI.Tests;

/// <summary>An app with nothing but the design system, as an app adds it.</summary>
public sealed class TestApp : Application
{
    public override void Initialize() => Styles.Add(new DesignSystem());
}
