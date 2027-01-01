using System.Windows;
using System.Windows.Threading;
using ClipTyper.App.Tray;
using ClipTyper.App.Views;
using ClipTyper.Core.Desktop;
using ClipTyper.Core.Settings;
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
    private readonly LaunchOptions _options;

    internal App(IServiceProvider services, SingleInstance instance, LaunchOptions options)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _instance = instance ?? throw new ArgumentNullException(nameof(instance));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var settings = _services.GetRequiredService<SettingsService>();
        var themes = new ThemeManager(Resources, ToAppTheme(settings.Current.Theme));
        settings.Changed += (_, _) => themes.RequestedTheme = ToAppTheme(settings.Current.Theme);

        var window = _services.GetRequiredService<ShellWindow>();
        MainWindow = window;
        themes.Track(window);

        var tray = _services.GetRequiredService<TrayController>();
        _ = _services.GetRequiredService<ProgressOverlay>(); // Shows itself when there is progress to show.
        _services.GetRequiredService<HotkeyService>().Start();
        _services.GetRequiredService<ILoginStartup>().Repair();
        _instance.Listen(() => Dispatcher.InvokeAsync(tray.ShowWindow));

        if (!_options.StartInBackground)
        {
            window.Show();
        }
    }

    /// <summary>The design system knows nothing of this app's settings; <see langword="null"/> tells it to follow Windows.</summary>
    private static AppTheme? ToAppTheme(ThemePreference preference) => preference switch
    {
        ThemePreference.Light => AppTheme.Light,
        ThemePreference.Dark => AppTheme.Dark,
        _ => null,
    };

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(Strings.Error_Unexpected.Format(e.Exception.Message), "ClipTyper", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
