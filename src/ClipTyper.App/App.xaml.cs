using System.Windows;
using System.Windows.Threading;
using ClipTyper.App.Tray;
using ClipTyper.App.Views;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using ClipTyper.UI.Theming;
using ClipTyper.Windows.Desktop;
using Microsoft.Extensions.DependencyInjection;

namespace ClipTyper.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly SingleInstance _instance;

    internal App(IServiceProvider services, SingleInstance instance)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _instance = instance ?? throw new ArgumentNullException(nameof(instance));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var themes = new ThemeManager(Resources);
        var window = _services.GetRequiredService<ShellWindow>();
        themes.Track(window);

        var tray = _services.GetRequiredService<TrayController>();
        _services.GetRequiredService<HotkeyService>().Start();
        _instance.Listen(() => Dispatcher.InvokeAsync(tray.ShowWindow));

        MainWindow = window;
        window.Show();
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(Strings.Error_Unexpected.Format(e.Exception.Message), "ClipTyper", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
