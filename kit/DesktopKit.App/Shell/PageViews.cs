using DesktopKit.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace DesktopKit.App.Shell;

/// <summary>Which view shows which page: <see cref="ServiceCollectionExtensions.AddPageView"/> adds one.</summary>
/// <param name="Page">The type of the page's view model.</param>
/// <param name="View">The type of its view, made by the services, so it can take the view model in its constructor.</param>
public sealed record PageViewRegistration(Type Page, Type View);

/// <summary>Makes the view of each page of the main window.</summary>
public sealed class PageViews
{
    private readonly IServiceProvider _services;
    private readonly Dictionary<Type, Type> _views;

    public PageViews(IServiceProvider services, IEnumerable<PageViewRegistration> registrations)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        ArgumentNullException.ThrowIfNull(registrations);
        _views = [];
        foreach (var registration in registrations)
        {
            _views[registration.Page] = registration.View; // A later registration replaces an earlier one.
        }
    }

    /// <summary>The view of a page; throws when none is registered for it.</summary>
    public UIElement Create(PageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return _views.TryGetValue(page.GetType(), out var view)
            ? (UIElement)_services.GetRequiredService(view)
            : throw new InvalidOperationException($"The page {page.Id} has no view. Register one with AddPageView.");
    }
}
