using System.Windows;
using System.Windows.Threading;

namespace DesktopKit.Testing.Wpf;

/// <summary>
/// The one UI thread of a test process. WPF allows a process a single <see cref="Application"/>, bound to the
/// thread that made it, so every test that needs WPF runs here, one after the other.
/// </summary>
public static class WpfThread
{
    private static readonly Dispatcher Ui = Start();

    /// <summary>Runs a test there and passes on what it throws.</summary>
    public static void Run(Action test) => Ui.Invoke(test);

    /// <summary>Lets layout, bindings and what was queued for after them catch up.</summary>
    public static void Settle() => Ui.Invoke(() => { }, DispatcherPriority.ContextIdle);

    /// <summary>Lets time pass, for animations, while the thread goes on working.</summary>
    public static void Wait(TimeSpan time)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(time, DispatcherPriority.Normal, (_, _) => frame.Continue = false, Ui);
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    private static Dispatcher Start()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            _ = Application.Current; // Its first use is what makes pack:// addresses of resources work.
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "WPF",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }
}
