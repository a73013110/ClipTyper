using System.ComponentModel;
using DesktopKit.App.Native;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Interop;
using DesktopKit.UI.Theming;
using DesktopKit.Windows.Desktop;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace DesktopKit.App.Tray;

/// <summary>
/// Gives the main window an icon in the notification area and keeps the window there while it is minimized, so the
/// program works on in the background. Clicking the icon, or Open in its menu, shows the window again; Exit closes it.
/// Closing the window still exits, and the icon goes with it.
/// </summary>
/// <remarks>
/// The icon lives on the hidden <see cref="MessageWindow"/> rather than on the main window, so it neither depends on
/// the main window's handle nor on the order in which the two are created.
/// </remarks>
internal sealed class TrayController : IDisposable
{
    private readonly Window _window;
    private readonly nint _handle;
    private readonly IShellViewModel _shell;
    private readonly MessageWindow _messages;
    private readonly ThemeManager _themes;
    private readonly NotifyIcon _icon;
    private readonly string _appName;
    private readonly DispatcherQueue _queue;
    private bool _disposed;

    public TrayController(Window window, IShellViewModel shell, MessageWindow messages, string appName, ThemeManager themes)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _appName = appName ?? throw new ArgumentNullException(nameof(appName));
        _themes = themes ?? throw new ArgumentNullException(nameof(themes));
        _handle = WindowNative.GetWindowHandle(window);
        _queue = window.DispatcherQueue;

        _icon = new NotifyIcon(messages, shell.TrayToolTip);
        _icon.Selected += OnIconSelected;
        _icon.ContextMenuRequested += OnContextMenuRequested;
        shell.PropertyChanged += OnShellPropertyChanged;
        WindowHook.Of(_handle).Add(OnMessage);
        window.Closed += OnWindowClosed;
    }

    /// <summary>Shows the window as it was before it went to the notification area, in front of other windows.</summary>
    public void ShowWindow()
    {
        if (_disposed)
        {
            return;
        }

        if (NativeMethods.IsIconic(_handle))
        {
            _ = NativeMethods.ShowWindow(_handle, NativeMethods.SW_RESTORE); // Normal or maximized, as before.
        }

        _window.Activate();
        _ = NativeMethods.SetForegroundWindow(_handle);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _shell.PropertyChanged -= OnShellPropertyChanged;
        _window.Closed -= OnWindowClosed;
        _icon.Dispose();
    }

    private void OnIconSelected(object? sender, EventArgs e) => ShowWindow();

    // After the icon's message has been handled, rather than in a menu loop inside it.
    private void OnContextMenuRequested(object? sender, EventArgs e) => _ = _queue.TryEnqueue(ShowMenu);

    private void ShowMenu()
    {
        if (_disposed)
        {
            return;
        }

        PopupMenu.Show(
            _messages,
            [
                new PopupMenuItem(KitStrings.Tray_Open.Format(_appName), ShowWindow, PopupMenuIcon.Restore, IsDefault: true),
                null,
                new PopupMenuItem(KitStrings.Tray_Exit, _window.Close, PopupMenuIcon.Close),
            ],
            darkMode: _themes.Theme == AppTheme.Dark);
    }

    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IShellViewModel.TrayToolTip) or null or "")
        {
            _icon.ToolTip = _shell.TrayToolTip;
        }
    }

    private nint OnMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WM_SIZE && wParam == NativeMethods.SIZE_MINIMIZED)
        {
            // Off the taskbar, once Windows is done minimizing; the icon and the global hotkey stay.
            _ = _queue.TryEnqueue(() => NativeMethods.ShowWindow(_handle, NativeMethods.SW_HIDE));
        }

        return 0;
    }

    private void OnWindowClosed(object sender, WindowEventArgs args) => Dispose();
}
