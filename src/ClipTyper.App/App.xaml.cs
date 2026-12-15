using System.Windows;
using System.Windows.Threading;
using ClipTyper.App.Theming;
using ClipTyper.App.ViewModels;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Typing;
using ClipTyper.Windows;

namespace ClipTyper.App;

public partial class App : Application
{
    private const string SingleInstanceMutexName = @"Local\ClipTyper.SingleInstance";
    private Mutex? _singleInstance;
    private ThemeManager? _theme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // A second instance could not register the same global hotkey, so only one may run.
        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            MessageBox.Show("ClipTyper 已在執行中。", "ClipTyper", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        _theme = new ThemeManager(Resources);

        var viewModel = new MainViewModel(
            new TypingCoordinator(new Win32TypingPlatform()),
            new SettingsStore(SettingsStore.DefaultPath));
        MainWindow = new MainWindow(viewModel);
        _theme.Track(MainWindow);
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_singleInstance is not null)
        {
            _singleInstance.ReleaseMutex();
            _singleInstance.Dispose();
        }

        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show($"發生未預期的錯誤：\n{e.Exception.Message}", "ClipTyper", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
