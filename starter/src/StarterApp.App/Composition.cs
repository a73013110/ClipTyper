using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using StarterApp.Presentation;
using StarterApp.Presentation.ViewModels;

namespace StarterApp.App;

/// <summary>What the app adds to the services of DesktopKit, and what it starts.</summary>
internal static class Composition
{
    public static void ConfigureServices(IServiceCollection services) => services
        .AddPresentation()
        .AddSingleton<IShellViewModel>(provider => provider.GetRequiredService<ShellViewModel>());

    public static void Start(IServiceProvider services) => services.GetRequiredService<ShellViewModel>().Start();
}
