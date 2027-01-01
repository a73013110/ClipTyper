using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Services;
using ClipTyper.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace ClipTyper.Presentation;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the application services and view models. The host registers the ports they need: the Core
    /// <c>ISettingsStore</c>, <c>IClipboard</c>, <c>IGlobalHotkeys</c>, <c>ILoginStartup</c>, <c>IWebBrowser</c> and
    /// <c>ITypingPlatform</c>, and a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="app">What the about page shows.</param>
    public static IServiceCollection AddPresentation(this IServiceCollection services, AppInfo app)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(app);
        return services
            .AddSingleton(app)
            .AddSingleton<TypingCoordinator>()
            .AddSingleton<StatusService>()
            .AddSingleton<SettingsService>()
            .AddSingleton<TypingService>()
            .AddSingleton<HotkeyService>()
            .AddSingleton<ShellViewModel>()
            .AddSingleton<EditorViewModel>()
            .AddSingleton<SettingsViewModel>()
            .AddSingleton<AboutViewModel>()
            .AddSingleton<ProgressOverlayViewModel>();
    }
}
