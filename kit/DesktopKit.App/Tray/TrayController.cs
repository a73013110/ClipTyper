using System.ComponentModel;
using System.Windows;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.Windows.Desktop;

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
    private readonly IShellViewModel _shell;
    private readonly MessageWindow _messages;
    private readonly NotifyIcon _icon;
    private readonly string _appName;
    private WindowState _restoreState = WindowState.Normal;
    private bool _disposed;

    public TrayController(Window window, IShellViewModel shell, MessageWindow messages, string appName)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _appName = appName ?? throw new ArgumentNullException(nameof(appName));

        _icon = new NotifyIcon(messages, shell.TrayToolTip);
        _icon.Selected += OnIconSelected;
        _icon.ContextMenuRequested += OnContextMenuRequested;
        shell.PropertyChanged += OnShellPropertyChanged;
        window.StateChanged += OnWindowStateChanged;
        window.Closed += OnWindowClosed;
    }

    /// <summary>Shows the window as it was before it went to the notification area, in front of other windows.</summary>
    public void ShowWindow()
    {
        if (_disposed)
        {
            return;
        }

        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = _restoreState;
        }

        _ = _window.Activate();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _shell.PropertyChanged -= OnShellPropertyChanged;
        _window.StateChanged -= OnWindowStateChanged;
        _window.Closed -= OnWindowClosed;
        _icon.Dispose();
    }

    private void OnIconSelected(object? sender, EventArgs e) => ShowWindow();

    private void OnContextMenuRequested(object? sender, EventArgs e)
    {
        // A new menu each time: it belongs to no window, so one kept from before would not follow a theme change.
        var menu = new TrayMenu(_appName);
        menu.OpenRequested += (_, _) => ShowWindow();
        menu.ExitRequested += (_, _) => _window.Close();

        // The menu closes when focus leaves it only if its process owns the foreground window.
        _messages.Activate();
        menu.IsOpen = true;
    }

    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IShellViewModel.TrayToolTip) or null or "")
        {
            _icon.ToolTip = _shell.TrayToolTip;
        }
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.Hide(); // Off the taskbar; the icon and the global hotkey stay.
        }
        else
        {
            _restoreState = _window.WindowState;
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e) => Dispose();
}
