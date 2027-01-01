using DesktopKit.Core.Desktop;
using DesktopKit.Windows.Desktop;
using Microsoft.Extensions.DependencyInjection;

namespace DesktopKit.Windows;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the ports of DesktopKit.Core for Windows. The <see cref="MessageWindow"/> and the hotkeys bound to it belong
    /// to the thread that first resolves them, so resolve them on the UI thread.
    /// </summary>
    /// <param name="appName">
    /// Names what the app leaves in Windows: the class of its <see cref="MessageWindow"/> (<c>MyApp.MessageWindow</c>) and
    /// its entry among the apps that start at sign-in.
    /// </param>
    /// <param name="loginArguments">Passed to the app when Windows starts it at sign-in.</param>
    public static IServiceCollection AddWindowsDesktop(this IServiceCollection services, string appName, string loginArguments)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        ArgumentNullException.ThrowIfNull(loginArguments);
        return services
            .AddSingleton<IClipboard, Win32Clipboard>()
            .AddSingleton<IWebBrowser, DefaultWebBrowser>()
            .AddSingleton<ILoginStartup>(new RunKeyLoginStartup(appName, loginArguments))
            .AddSingleton(_ => new MessageWindow($"{appName}.MessageWindow"))
            .AddSingleton<IGlobalHotkeys, GlobalHotkeys>();
    }
}
