using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using DesktopKit.App;
using DesktopKit.Core;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DesktopKit.Testing.Wpf;

/// <summary>
/// Opens an app's window as the app would, out of sight, and goes through all its pages in every theme. Covers a new page
/// without a new test.
/// </summary>
public static class AppInspection
{
    /// <summary>
    /// Finds services that cannot be created, pages without a view, bindings that lead nowhere, controls a screen reader
    /// has no name for, and headings without a text.
    /// </summary>
    /// <param name="configure">What the app passes to <see cref="DesktopHost"/>.</param>
    /// <returns>One line for each thing that is wrong.</returns>
    public static IReadOnlyList<string> Inspect<TApp, TWindow>(Action<IServiceCollection> configure)
        where TApp : Application, new()
        where TWindow : Window
    {
        var problems = new SortedSet<string>(StringComparer.Ordinal);
        WpfThread.Run(() =>
        {
            var directory = Directory.CreateTempSubdirectory();
            using var errors = new BindingErrors();
            try
            {
                using var services = DesktopHost.Compose<TWindow>(
                    AppInfo.FromAssembly(typeof(TApp).Assembly),
                    new AppFolders(directory.FullName, directory.FullName),
                    NullLoggerFactory.Instance,
                    configure);
                var app = new TApp { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var themes = new ThemeManager(app.Resources);
                var window = services.GetRequiredService<TWindow>();
                themes.Track(window); // Before it is shown, as DesktopHost does.
                ShowOutOfSight(window);

                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    themes.RequestedTheme = theme;
                    foreach (var page in services.GetRequiredService<PageNavigator>().Pages)
                    {
                        page.IsOpen = true;
                        WpfThread.Settle();
                        problems.UnionWith(InspectPage(window, page).Select(problem => $"{page.Id} ({theme}): {problem}"));
                    }
                }

                window.Close();
                problems.UnionWith(errors.Messages);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        });
        return [.. problems];
    }

    private static void ShowOutOfSight(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = window.Top = -10_000;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.Show();
    }

    private static IEnumerable<string> InspectPage(Window window, PageViewModel page)
    {
        var elements = VisibleElements(window).ToList();
        if (!elements.OfType<UserControl>().Any(view => view.DataContext == page))
        {
            yield return "no view is shown; is there a DataTemplate for its view model?";
        }

        foreach (var element in elements)
        {
            if (element is Control { IsTabStop: true, Focusable: true } control && element is not ScrollViewer
                && string.IsNullOrWhiteSpace(UIElementAutomationPeer.CreatePeerForElement(control)?.GetName()))
            {
                yield return $"{Describe(control)} has no name for screen readers.";
            }

            if (element is TextBlock { Text.Length: 0 } text
                && AutomationProperties.GetHeadingLevel(text) != AutomationHeadingLevel.None)
            {
                yield return "a heading has no text.";
            }
        }
    }

    private static string Describe(Control control)
    {
        var id = AutomationProperties.GetAutomationId(control);
        return $"{control.GetType().Name} {(id.Length > 0 ? id : control.Name)}".TrimEnd();
    }

    private static IEnumerable<UIElement> VisibleElements(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            if (VisualTreeHelper.GetChild(parent, i) is UIElement { Visibility: Visibility.Visible } child)
            {
                yield return child;
                foreach (var descendant in VisibleElements(child))
                {
                    yield return descendant;
                }
            }
        }
    }
}
