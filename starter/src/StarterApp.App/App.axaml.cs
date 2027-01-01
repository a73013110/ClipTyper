using Avalonia;
using Avalonia.Markup.Xaml;

namespace StarterApp.App;

/// <summary>The styles and views of the app. <see cref="DesktopKit.App.DesktopHost"/> runs it.</summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
}
