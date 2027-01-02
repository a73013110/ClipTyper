using System.Diagnostics.CodeAnalysis;
using DesktopKit.App.Shell;
using DesktopKit.App.Tray;
using DesktopKit.App.Views;
using DesktopKit.Core;
using DesktopKit.Core.Desktop;
using DesktopKit.Core.Licensing;
using DesktopKit.Core.Logging;
using DesktopKit.Core.Settings;
using DesktopKit.Presentation;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Controls;
using DesktopKit.UI.Theming;
using DesktopKit.Windows;
using DesktopKit.Windows.Desktop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace DesktopKit.App;

/// <summary>
/// Runs a desktop app: one copy at a time, its services composed and checked, its windows in the user's theme, an icon in
/// the notification area, and every error that nobody handled in the log.
/// </summary>
public static class DesktopHost
{
    /// <summary>Call from <c>Main</c>, on an STA thread. Returns the exit code.</summary>
    /// <typeparam name="TApp">The WinUI application: the resources of the app's views.</typeparam>
    /// <typeparam name="TWindow">The main window. Closing it ends the app; minimizing it leaves the icon.</typeparam>
    /// <param name="args">The command line.</param>
    /// <param name="configure">
    /// Registers what is the app's own: its settings, its pages and their views, and an <see cref="IShellViewModel"/>.
    /// </param>
    /// <param name="starting">Starts what has to run from the beginning, before the window is shown.</param>
    public static int Run<TApp, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TWindow>(
        string[] args, Action<IServiceCollection> configure, Action<IServiceProvider>? starting = null)
        where TApp : Application, new()
        where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(configure);
        var options = LaunchOptions.Parse(args);
        var info = AppInfo.FromAssembly(typeof(TApp).Assembly);

        // Starting the app again brings the running copy forward instead, which is also a way back to a window hidden in the
        // notification area. A start at sign-in leaves the running copy as it is.
        using var instance = SingleInstance.Claim($@"Local\{info.Name}.Instance", activateRunning: !options.StartInBackground);
        if (instance is null)
        {
            return 0;
        }

        var folders = AppFolders.For(info.Name);
        using var logging = new LoggerFactory(
            [new FileLoggerProvider(folders.LogFile, TimeProvider.System)], new LoggerFilterOptions { MinLevel = LogLevel.Information });
        var errors = new ErrorReporter(logging.CreateLogger(info.Name), info, folders.LogFile);
        var exitCode = 0;
        ServiceProvider? services = null;

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(initialization =>
        {
            // Continuations of the view models' async work come back to this, the UI thread.
            var queue = DispatcherQueue.GetForCurrentThread();
            var context = new UiSynchronizationContext(queue, errors.Report);
            SynchronizationContext.SetSynchronizationContext(context);

            // Windows that float above others, and a main window hidden in the notification area, must not end the app.
            var app = new TApp { DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown };
            app.UnhandledException += errors.OnUnhandledException;
            _ = queue.TryEnqueue(() =>
            {
                try
                {
                    services = Compose<TWindow>(info, LicenseCatalog.FromAssembly(typeof(TApp).Assembly), folders, logging, configure);
                    Start<TWindow>(app, services, context, instance, options, starting);
                }
                catch (Exception ex)
                {
                    // Without its window there is nothing the user could go on with, or close.
                    errors.Report(ex);
                    exitCode = 1;
                    app.Exit();
                }
            });
        });

        // After the message loop has ended, on this (the UI) thread, which owns the window-bound services.
        services?.Dispose();
        return exitCode;
    }

    /// <summary>The composition root: the services of DesktopKit, then the app's own.</summary>
    /// <remarks>Building checks that every service can be created, so a missing registration fails here and in the tests.</remarks>
    public static ServiceProvider Compose<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TWindow>(
        AppInfo info, LicenseCatalog licenses, AppFolders folders, ILoggerFactory logging, Action<IServiceCollection> configure)
        where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(configure);
        var services = new ServiceCollection()
            .AddSingleton(TimeProvider.System)
            .AddSingleton(info)
            .AddSingleton(licenses)
            .AddSingleton(folders)
            .AddSingleton(logging)
            .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
            .AddWindowsDesktop(info.Name, loginArguments: LaunchOptions.BackgroundArgument)
            .AddDesktopPresentation()
            .AddSingleton<PageViews>()
            .AddPageView<AboutViewModel, AboutView>()
            .AddPageView<LicensesViewModel, LicensesView>()
            .AddSingleton<TWindow>();
        configure(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static void Start<TWindow>(
        Application app,
        IServiceProvider services,
        SynchronizationContext context,
        SingleInstance instance,
        LaunchOptions options,
        Action<IServiceProvider>? starting)
        where TWindow : Window
    {
        var settings = services.GetRequiredService<ISettingsService>();
        var themes = new ThemeManager(ToAppTheme(settings.Theme));
        settings.Changed += (_, _) => themes.RequestedTheme = ToAppTheme(settings.Theme);

        var window = services.GetRequiredService<TWindow>();
        themes.Track(window);
        window.Closed += (_, _) => app.Exit();
        foreach (var overlay in services.GetServices<OverlayWindow>())
        {
            themes.Track(overlay);
        }

        // Goes with the window, before the message window it needs.
        var tray = new TrayController(
            window,
            services.GetRequiredService<IShellViewModel>(),
            services.GetRequiredService<MessageWindow>(),
            services.GetRequiredService<AppInfo>().Name,
            themes,
            context);
        services.GetRequiredService<WindowService>().ShowRequested += (_, _) => tray.ShowWindow();
        starting?.Invoke(services);
        services.GetRequiredService<ILoginStartup>().Repair();
        instance.Listen(() => context.Post(_ => tray.ShowWindow(), null));

        if (!options.StartInBackground)
        {
            window.Activate();
        }
    }

    /// <summary>The design system knows nothing of settings; <see langword="null"/> tells it to follow Windows.</summary>
    private static AppTheme? ToAppTheme(ThemePreference preference) => preference switch
    {
        ThemePreference.Light => AppTheme.Light,
        ThemePreference.Dark => AppTheme.Dark,
        _ => null,
    };
}
