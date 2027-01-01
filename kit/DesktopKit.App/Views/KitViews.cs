using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DesktopKit.Presentation.ViewModels;

namespace DesktopKit.App.Views;

/// <summary>The views of the pages DesktopKit provides, for an app's <c>Application.DataTemplates</c>.</summary>
public sealed class KitViews : IDataTemplate
{
    public bool Match(object? data) => data is AboutViewModel;

    public Control? Build(object? param) => param switch
    {
        AboutViewModel => new AboutView(),
        _ => null,
    };
}
