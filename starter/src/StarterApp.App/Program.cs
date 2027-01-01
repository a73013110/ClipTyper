using DesktopKit.App;
using StarterApp.App.Views;

namespace StarterApp.App;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args) =>
        DesktopHost.Run<App, ShellWindow>(args, Composition.ConfigureServices, Composition.Start);
}
