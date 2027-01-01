using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace DesktopKit.App.Themes;

/// <summary>The design system and the styles of DesktopKit.App's own parts, for an app's <c>Application.Styles</c>.</summary>
public sealed class Kit : Styles
{
    public Kit() => AvaloniaXamlLoader.Load(this);
}
