using ClipTyper.Core.Settings.Serialization;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Services;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.Presentation;
using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace ClipTyper.Presentation;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers ClipTyper's settings, services and view models. The host registers what they need: the services of
    /// DesktopKit, and an <see cref="ITypingPlatform"/>.
    /// </summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services
            .AddSettings(SettingsJsonContext.Default.AppSettings)
            .AddSingleton<TypingCoordinator>()
            .AddSingleton<TypingService>()
            .AddSingleton<HotkeyService>()
            .AddSingleton<ProgressOverlayViewModel>()
            .AddSingleton<ShellViewModel>()
            .AddPage<EditorViewModel>()
            .AddPage<SettingsViewModel>()
            .AddPage<AboutViewModel>();
    }
}
