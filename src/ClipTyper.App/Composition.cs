using System.IO;
using ClipTyper.App.Tray;
using ClipTyper.App.Views;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation;
using ClipTyper.Presentation.Services;
using ClipTyper.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace ClipTyper.App;

/// <summary>The composition root: the one place that knows every concrete type and how they fit together.</summary>
internal static class Composition
{
    private const string AppName = "ClipTyper";

    public static ServiceProvider CreateServiceProvider() =>
        new ServiceCollection()
            .AddSingleton(TimeProvider.System)
            .AddSingleton<ISettingsStore>(new JsonSettingsStore(SettingsPath))
            .AddWindowsPlatform(AppName, loginArguments: LaunchOptions.BackgroundArgument)
            .AddPresentation(AppInfo.FromAssembly(typeof(Composition).Assembly))
            .AddSingleton<ShellWindow>()
            .AddSingleton<ProgressOverlay>()
            .AddSingleton<TrayController>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    /// <summary>%APPDATA%\ClipTyper\settings.json: roams with the user's profile, as settings should.</summary>
    private static string SettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName, "settings.json");
}
