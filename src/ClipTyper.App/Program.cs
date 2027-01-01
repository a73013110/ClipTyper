using ClipTyper.Windows.Desktop;

namespace ClipTyper.App;

internal static class Program
{
    /// <summary>One copy per Windows session: a second copy could not register the same global hotkey.</summary>
    private const string InstanceName = @"Local\ClipTyper.Instance";

    [STAThread]
    private static int Main(string[] args)
    {
        var options = LaunchOptions.Parse(args);

        // Starting ClipTyper again brings the running copy forward instead, which is also a way back to a window hidden in
        // the notification area. A start at sign-in leaves the running copy as it is.
        using var instance = SingleInstance.Claim(InstanceName, activateRunning: !options.StartInBackground);
        if (instance is null)
        {
            return 0;
        }

        // Disposed after the app's message loop ends, on this (the UI) thread, which owns the window-bound services.
        using var services = Composition.CreateServiceProvider();
        var app = new App(services, instance, options);
        app.InitializeComponent();
        return app.Run();
    }
}
