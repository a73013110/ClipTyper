using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization.Metadata;
using DesktopKit.Core;
using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace DesktopKit.Presentation;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers what every app's view models share. The host registers what they need: the ports of DesktopKit.Core,
    /// <see cref="AppInfo"/>, <see cref="AppFolders"/>, a <see cref="TimeProvider"/> and logging.
    /// </summary>
    public static IServiceCollection AddDesktopPresentation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services
            .AddSingleton<StatusService>()
            .AddSingleton<HotkeyManager>()
            .AddSingleton<WindowService>()
            .AddSingleton<PageNavigator>();
    }

    /// <summary>Registers the app's settings, kept as JSON in <see cref="AppFolders.SettingsFile"/>.</summary>
    /// <param name="json">From the app's source-generated serializer context.</param>
    public static IServiceCollection AddSettings<TSettings>(this IServiceCollection services, JsonTypeInfo<TSettings> json)
        where TSettings : class, IAppSettings<TSettings>, new()
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(json);
        return services
            .AddSingleton<ISettingsStore<TSettings>>(provider => new JsonSettingsStore<TSettings>(
                provider.GetRequiredService<AppFolders>().SettingsFile, json, provider.GetRequiredService<TimeProvider>()))
            .AddSingleton<SettingsService<TSettings>>()
            .AddSingleton<ISettingsService>(provider => provider.GetRequiredService<SettingsService<TSettings>>());
    }

    /// <summary>Adds a page to the main window, after those added before it. The first one is home.</summary>
    public static IServiceCollection AddPage<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage>(
        this IServiceCollection services)
        where TPage : PageViewModel
    {
        ArgumentNullException.ThrowIfNull(services);
        return services
            .AddSingleton<TPage>()
            .AddSingleton<PageViewModel>(provider => provider.GetRequiredService<TPage>());
    }

    /// <summary>Adds the about page, and the licenses page it leads to.</summary>
    public static IServiceCollection AddAboutPage(this IServiceCollection services) =>
        services.AddPage<AboutViewModel>().AddPage<LicensesViewModel>();
}
