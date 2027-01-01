using Microsoft.UI.Xaml;

namespace DesktopKit.App.Themes;

/// <summary>What every app built on DesktopKit merges into its resources; see Kit.xaml.</summary>
public sealed partial class Kit : ResourceDictionary
{
    public Kit() => InitializeComponent();
}
