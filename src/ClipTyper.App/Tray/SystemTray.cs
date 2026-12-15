using System.Windows;
using System.Windows.Interop;
using ClipTyper.Windows;

namespace ClipTyper.App.Tray;

/// <summary>
/// Gives a window an icon in the notification area and keeps the window there while it is minimized, so the program
/// works on in the background. Clicking the icon, or 開啟 in its menu, shows the window again; 結束 in the menu closes it.
/// Closing the window still exits, and the icon goes with it.
/// </summary>
internal sealed class SystemTray
{
    private const uint IconId = 1;
    private const uint CallbackMessage = 0x8000 + 1; // WM_APP + 1: private to the window.

    private readonly Window _window;
    private string _toolTip;
    private NotifyIcon? _icon;
    private WindowState _restoreState = WindowState.Normal;

    public SystemTray(Window window, string toolTip)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _toolTip = toolTip ?? throw new ArgumentNullException(nameof(toolTip));
        window.SourceInitialized += OnSourceInitialized;
        window.StateChanged += OnStateChanged;
        window.Closed += OnClosed;
    }

    /// <summary>Text shown when pointing at the icon.</summary>
    public string ToolTip
    {
        get => _toolTip;
        set
        {
            _toolTip = value ?? throw new ArgumentNullException(nameof(value));
            _icon?.ToolTip = value;
        }
    }

    /// <summary>Shows the window as it was before it went to the notification area, in front of other windows.</summary>
    public void ShowWindow()
    {
        // No icon: the window has not been shown yet, or it is closed.
        if (_icon is null)
        {
            return;
        }

        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = _restoreState;
        }

        _window.Activate();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(_window).Handle;
        HwndSource.FromHwnd(handle).AddHook(WindowProc);
        _icon = new NotifyIcon(handle, IconId, CallbackMessage, _toolTip);
    }

    private void OnStateChanged(object? sender, EventArgs e)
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

    private void OnClosed(object? sender, EventArgs e)
    {
        _icon?.Dispose();
        _icon = null;
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (_icon?.ProcessMessage(message, wParam, lParam))
        {
            case NotifyIconAction.Selected:
                ShowWindow();
                handled = true;
                break;
            case NotifyIconAction.ContextMenuRequested:
                ShowMenu();
                handled = true;
                break;
        }

        return 0;
    }

    private void ShowMenu()
    {
        // A new menu each time: it belongs to no window, so one kept from before would not follow a theme change.
        var menu = new TrayMenu();
        menu.OpenRequested += (_, _) => ShowWindow();
        menu.ExitRequested += (_, _) => _window.Close();
        _icon?.PrepareMenu();
        menu.IsOpen = true;
    }
}
