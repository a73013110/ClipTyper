using System.Diagnostics.CodeAnalysis;
using DesktopKit.App.Shell;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace DesktopKit.App;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Shows a page of the main window with a view. The page itself is registered with <c>AddPage</c>; the view is made once,
    /// by the services, and stays while other pages are open, so an editor keeps its text, caret and undo history.
    /// </summary>
    public static IServiceCollection AddPageView<TPage, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TView>(
        this IServiceCollection services)
        where TPage : PageViewModel
        where TView : UIElement
    {
        ArgumentNullException.ThrowIfNull(services);
        return services
            .AddTransient<TView>()
            .AddSingleton(new PageViewRegistration(typeof(TPage), typeof(TView)));
    }

    /// <summary>A window that floats above others; it is made when the app starts, and follows the theme like the main window.</summary>
    public static IServiceCollection AddOverlay<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TOverlay>(
        this IServiceCollection services)
        where TOverlay : OverlayWindow
    {
        ArgumentNullException.ThrowIfNull(services);
        return services
            .AddSingleton<TOverlay>()
            .AddSingleton<OverlayWindow>(provider => provider.GetRequiredService<TOverlay>());
    }
}
