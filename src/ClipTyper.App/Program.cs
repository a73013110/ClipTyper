using ClipTyper.Windows.Desktop;

namespace ClipTyper.App;

internal static class Program
{
    /// <summary>One copy per Windows session: a second copy could not register the same global hotkey.</summary>
    private const string InstanceName = @"Local\ClipTyper.Instance";

    [STAThread]
    private static int Main()
    {
        // Starting ClipTyper again brings the running copy forward instead, which is also a way back to a window hidden in
        // the notification area.
        using var instance = SingleInstance.Claim(InstanceName);
        if (instance is null)
        {
            return 0;
        }

        // Disposed after the app's message loop ends, on this (the UI) thread, which owns the window-bound services.
        using var services = Composition.CreateServiceProvider();
        var app = new App(services, instance);
        app.InitializeComponent();
        return app.Run();
    }
}
