using System.Windows;
using System.Windows.Threading;
using ClipTyper.App.Theming;
using ClipTyper.App.Tray;
using ClipTyper.App.ViewModels;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Typing;
using ClipTyper.Windows;

namespace ClipTyper.App;

public partial class App : Application
{
    private const string InstanceName = @"Local\ClipTyper.Instance";
    private SingleInstance? _instance;
    private SystemTray? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // A second copy could not register the same global hotkey. Starting ClipTyper again brings the running copy
        // forward instead, which is also a way back to a window hidden in the notification area.
        _instance = SingleInstance.Claim(InstanceName, () => Dispatcher.InvokeAsync(() => _tray?.ShowWindow()));
        if (_instance is null)
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        var theme = new ThemeManager(Resources);
        var viewModel = new MainViewModel(
            new TypingCoordinator(new Win32TypingPlatform()),
            new SettingsStore(SettingsStore.DefaultPath));
        var window = new MainWindow(viewModel);
        theme.Track(window);

        var tray = new SystemTray(window, viewModel.TrayToolTip);
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.TrayToolTip))
            {
                tray.ToolTip = viewModel.TrayToolTip;
            }
        };
        _tray = tray;

        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show($"發生未預期的錯誤：\n{e.Exception.Message}", "ClipTyper", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
