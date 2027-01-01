using Avalonia;
using Avalonia.Markup.Xaml;

namespace ClipTyper.App;

/// <summary>The styles and views of ClipTyper. <see cref="DesktopKit.App.DesktopHost"/> runs it.</summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
}
