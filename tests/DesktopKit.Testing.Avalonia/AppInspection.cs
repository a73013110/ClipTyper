using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using DesktopKit.App;
using DesktopKit.Core;
using DesktopKit.Core.Desktop;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace DesktopKit.Testing.Avalonia;

/// <summary>
/// Opens an app's window as the app would, on the headless platform, and goes through all its pages in every theme. Covers
/// a new page without a new test. The test assembly names the app: <c>[assembly: AvaloniaTestApplication(typeof(App))]</c>.
/// </summary>
public static class AppInspection
{
    /// <summary>
    /// Finds services that cannot be created, pages without a view, bindings that lead nowhere, controls a screen reader
    /// has no name for, and headings without a text. The clipboard, the browser, global hotkeys and starting at sign-in are
    /// stand-ins, so nothing of the desktop it runs on changes.
    /// </summary>
    /// <param name="configure">What the app passes to <see cref="DesktopHost"/>.</param>
    /// <returns>One line for each thing that is wrong.</returns>
    public static IReadOnlyList<string> Inspect<TWindow>(Action<IServiceCollection> configure)
        where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(configure);
        var problems = new SortedSet<string>(StringComparer.Ordinal);
        UiThread.Run(() =>
        {
            var directory = Directory.CreateTempSubdirectory();
            using var errors = new LogErrors();
            try
            {
                using var services = DesktopHost.Compose<TWindow>(
                    AppInfo.FromAssembly(typeof(TWindow).Assembly),
                    new AppFolders(directory.FullName, directory.FullName),
                    NullLoggerFactory.Instance,
                    collection =>
                    {
                        configure(collection);
                        collection
                            .Replace(ServiceDescriptor.Singleton<IClipboard, FakeClipboard>())
                            .Replace(ServiceDescriptor.Singleton<IWebBrowser, FakeWebBrowser>())
                            .Replace(ServiceDescriptor.Singleton<ILoginStartup, FakeLoginStartup>())
                            .Replace(ServiceDescriptor.Singleton<IGlobalHotkeys, FakeGlobalHotkeys>());
                    });
                var themes = new ThemeManager(Application.Current!);
                var window = services.GetRequiredService<TWindow>();
                themes.Track(window); // Before it is shown, as DesktopHost does.
                window.Show();

                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    themes.RequestedTheme = theme;
                    foreach (var page in services.GetRequiredService<PageNavigator>().Pages)
                    {
                        page.IsOpen = true;
                        UiThread.Settle();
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

    private static IEnumerable<string> InspectPage(Window window, PageViewModel page)
    {
        var elements = window.GetVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible).ToList();
        if (!elements.OfType<UserControl>().Any(view => view.DataContext == page))
        {
            yield return "no view is shown; is there a data template for its view model?";
        }

        foreach (var control in elements)
        {
            if (control is { Focusable: true, IsEffectivelyEnabled: true } and not ScrollViewer && KeyboardNavigation.GetIsTabStop(control)
                && string.IsNullOrWhiteSpace(ControlAutomationPeer.CreatePeerForElement(control).GetName()))
            {
                yield return $"{Describe(control)} has no name for screen readers.";
            }

            if (control is TextBlock { Text: null or "" } text && AutomationProperties.GetHeadingLevel(text) > 0)
            {
                yield return "a heading has no text.";
            }
        }
    }

    private static string Describe(Control control)
    {
        var id = AutomationProperties.GetAutomationId(control);
        return $"{control.GetType().Name} {(string.IsNullOrEmpty(id) ? control.Name : id)}".TrimEnd();
    }
}
