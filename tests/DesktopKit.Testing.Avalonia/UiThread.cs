using System.Reflection;
using Avalonia.Headless;
using Avalonia.Threading;

namespace DesktopKit.Testing.Avalonia;

/// <summary>
/// The one UI thread of a test process, with the headless platform in place of Windows. A test assembly names its
/// application with <c>[assembly: AvaloniaTestApplication(typeof(App))]</c>; each test gets a new instance of it.
/// </summary>
public static class UiThread
{
    /// <summary>Runs a test there and passes on what it throws.</summary>
    public static void Run(Action test) => Session.Dispatch(test, CancellationToken.None).GetAwaiter().GetResult();

    /// <inheritdoc cref="Run(Action)"/>
    public static void Run(Func<Task> test) =>
        Session.Dispatch(async () =>
        {
            await test();
            return true;
        }, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Lets layout, bindings, rendering and what was queued for after them catch up.</summary>
    public static void Settle()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }

        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Lets time pass, for animations, while the thread goes on working.</summary>
    public static void Wait(TimeSpan time)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, time);
        Dispatcher.UIThread.PushFrame(frame);
        Settle();
    }

    /// <summary>The test assembly is the program that runs the tests.</summary>
    private static HeadlessUnitTestSession Session => HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetEntryAssembly());
}
