using ClipTyper.App.Views;
using DesktopKit.App;

namespace ClipTyper.App;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args) =>
        DesktopHost.Run<App, ShellWindow>(args, Composition.ConfigureServices, Composition.Start);
}
