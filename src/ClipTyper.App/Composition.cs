using ClipTyper.App.Views;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation;
using ClipTyper.Presentation.Services;
using ClipTyper.Presentation.ViewModels;
using ClipTyper.Windows.Typing;
using DesktopKit.App;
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
        .AddPageView<EditorViewModel, EditorView>()
        .AddPageView<SettingsViewModel, SettingsView>()
        .AddOverlay<ProgressOverlay>(); // Shows itself when there is progress to show.

    public static void Start(IServiceProvider services) => services.GetRequiredService<HotkeyService>().Start();
}
