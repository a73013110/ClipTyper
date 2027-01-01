using DesktopKit.App;
using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using StarterApp.App.Views;
using StarterApp.Presentation;
using StarterApp.Presentation.ViewModels;

namespace StarterApp.App;

/// <summary>What the app adds to the services of DesktopKit, and what it starts.</summary>
internal static class Composition
{
    public static void ConfigureServices(IServiceCollection services) => services
        .AddPresentation()
        .AddSingleton<IShellViewModel>(provider => provider.GetRequiredService<ShellViewModel>())
        .AddPageView<HomeViewModel, HomeView>()
        .AddPageView<SettingsViewModel, SettingsView>();

    public static void Start(IServiceProvider services) => services.GetRequiredService<ShellViewModel>().Start();
}
