using ClipTyper.Core.Desktop;
using ClipTyper.Core.Typing;
using ClipTyper.Windows.Desktop;
using ClipTyper.Windows.Typing;
using Microsoft.Extensions.DependencyInjection;

namespace ClipTyper.Windows;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Win32 implementations of the Core ports. The <see cref="MessageWindow"/> and the hotkey bound to it
    /// belong to the thread that first resolves them, so resolve them on the UI thread.
    /// </summary>
    /// <param name="messageWindowClass">Window class name of the app's <see cref="MessageWindow"/>, e.g. <c>MyApp.MessageWindow</c>.</param>
    public static IServiceCollection AddWindowsPlatform(this IServiceCollection services, string messageWindowClass)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(messageWindowClass);
        return services
            .AddSingleton<ITypingPlatform, Win32TypingPlatform>()
            .AddSingleton<IClipboard, Win32Clipboard>()
            .AddSingleton(_ => new MessageWindow(messageWindowClass))
            .AddSingleton(provider => new GlobalHotkey(provider.GetRequiredService<MessageWindow>()))
            .AddSingleton<IGlobalHotkey>(provider => provider.GetRequiredService<GlobalHotkey>());
    }
}
