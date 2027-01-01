using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace DesktopKit.UI.Themes;

/// <summary>The design system, as one element of an app's styles.</summary>
public sealed class DesignSystem : Styles
{
    public DesignSystem() => AvaloniaXamlLoader.Load(this);
}
