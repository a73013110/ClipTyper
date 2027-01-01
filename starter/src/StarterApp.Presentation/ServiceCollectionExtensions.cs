using DesktopKit.Presentation;
using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using StarterApp.Core.Settings;
using StarterApp.Presentation.ViewModels;

namespace StarterApp.Presentation;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the app's settings, services and view models. The host registers the services of DesktopKit.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services
            .AddSettings(SettingsJsonContext.Default.AppSettings)
            .AddSingleton<ShellViewModel>()
            .AddPage<HomeViewModel>()
            .AddPage<SettingsViewModel>()
            .AddPage<AboutViewModel>();
    }
}
