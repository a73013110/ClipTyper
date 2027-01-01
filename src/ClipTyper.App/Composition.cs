using ClipTyper.App.Views;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation;
using ClipTyper.Presentation.Services;
using ClipTyper.Presentation.ViewModels;
using ClipTyper.Windows.Typing;
using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace ClipTyper.App;

/// <summary>What ClipTyper adds to the services of DesktopKit, and what it starts.</summary>
internal static class Composition
{
    public static void ConfigureServices(IServiceCollection services) => services
        .AddSingleton<ITypingPlatform, Win32TypingPlatform>()
        .AddPresentation()
        .AddSingleton<IShellViewModel>(provider => provider.GetRequiredService<ShellViewModel>())
        .AddSingleton<ShellWindow>()
        .AddSingleton<ProgressOverlay>();

    public static void Start(IServiceProvider services)
    {
        _ = services.GetRequiredService<ProgressOverlay>(); // Shows itself when there is progress to show.
        services.GetRequiredService<HotkeyService>().Start();
    }
}
