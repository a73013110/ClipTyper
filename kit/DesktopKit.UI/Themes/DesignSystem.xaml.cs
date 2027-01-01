using Microsoft.UI.Xaml;

namespace DesktopKit.UI.Themes;

/// <summary>The design system's shared styles; see DesignSystem.xaml. Apps merge it after WinUI's own resources.</summary>
public sealed partial class DesignSystem : ResourceDictionary
{
    public DesignSystem() => InitializeComponent();
}
