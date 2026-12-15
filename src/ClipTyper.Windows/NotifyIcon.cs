using ClipTyper.Windows.Native;

namespace ClipTyper.Windows;

/// <summary>What the user did with a <see cref="NotifyIcon"/>.</summary>
public enum NotifyIconAction
{
    /// <summary>The message was not about the icon, or nothing that needs an answer.</summary>
    None,

    /// <summary>Clicked the icon, or chose it with the keyboard and pressed Enter or Space.</summary>
    Selected,

    /// <summary>Right-clicked the icon, or pressed the menu key or Shift+F10 on it.</summary>
    ContextMenuRequested,
}

/// <summary>
/// This program's icon in the notification area (system tray). Explorer reports clicks to the window the icon is bound
/// to; pass that window's messages to <see cref="ProcessMessage"/>. The icon comes back by itself when Explorer restarts,
/// and <see cref="Dispose"/> removes it, so no icon is left behind after the program exits.
/// </summary>
public sealed unsafe class NotifyIcon : IDisposable
{
    private const int ToolTipCapacity = 128; // szTip, including the terminating null.

    // Explorer broadcasts this to every top-level window when it creates the taskbar, e.g. after it restarts.
    private static readonly uint s_taskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");

    private readonly nint _window;
    private readonly uint _id;
    private readonly uint _callbackMessage;
    private readonly nint _icon;
    private string _toolTip;
    private bool _shown;
    private bool _disposed;

    /// <param name="window">A top-level window (it may be hidden) that receives the icon's messages.</param>
    /// <param name="id">Any id unique among this window's icons.</param>
    /// <param name="callbackMessage">A message private to the window, e.g. <c>WM_APP + n</c>, that carries the icon's events.</param>
    /// <param name="toolTip">Text shown when pointing at the icon; longer than 127 characters is cut.</param>
    public NotifyIcon(nint window, uint id, uint callbackMessage, string toolTip)
    {
        ArgumentNullException.ThrowIfNull(toolTip);
        _window = window;
        _id = id;
        _callbackMessage = callbackMessage;
        _toolTip = toolTip;
        _icon = LoadSmallProgramIcon();

        // Run as administrator (to type into elevated windows), the window would not get these from Explorer otherwise.
        _ = NativeMethods.ChangeWindowMessageFilterEx(window, s_taskbarCreated, NativeMethods.MSGFLT_ALLOW, 0);
        _ = NativeMethods.ChangeWindowMessageFilterEx(window, callbackMessage, NativeMethods.MSGFLT_ALLOW, 0);
        Show();
    }

    public string ToolTip
    {
        get => _toolTip;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != _toolTip)
            {
                _toolTip = value;
                if (_shown)
                {
                    _ = Send(NativeMethods.NIM_MODIFY);
                }
            }
        }
    }

    /// <summary>
    /// Makes the bound window the foreground window; call it just before opening a menu for the icon. Windows closes such
    /// a menu on a click elsewhere, or on Esc, only while the menu's program is in the foreground.
    /// </summary>
    public void PrepareMenu() => _ = NativeMethods.SetForegroundWindow(_window);

    /// <summary>Handles a message of the bound window and returns what the user did with the icon.</summary>
    public NotifyIconAction ProcessMessage(int message, nint wParam, nint lParam)
    {
        if (_disposed)
        {
            return NotifyIconAction.None;
        }

        if (s_taskbarCreated != 0 && (uint)message == s_taskbarCreated)
        {
            Show(); // The icon went away with the old taskbar.
            return NotifyIconAction.None;
        }

        // NOTIFYICON_VERSION_4: the low word of lParam is the event, the high word the icon id.
        if ((uint)message != _callbackMessage || (uint)((lParam >> 16) & 0xFFFF) != _id)
        {
            return NotifyIconAction.None;
        }

        return (int)(lParam & 0xFFFF) switch
        {
            NativeMethods.NIN_SELECT or NativeMethods.NIN_KEYSELECT => NotifyIconAction.Selected,
            NativeMethods.WM_CONTEXTMENU => NotifyIconAction.ContextMenuRequested,
            _ => NotifyIconAction.None,
        };
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_shown)
        {
            _ = Send(NativeMethods.NIM_DELETE);
            _shown = false;
        }

        if (_icon != 0)
        {
            _ = NativeMethods.DestroyIcon(_icon);
        }
    }

    /// <summary>
    /// The exe's icon (its ApplicationIcon) at the small-icon size the notification area draws, picked from the sizes in
    /// the .ico the same way as the window's own icon.
    /// </summary>
    private static nint LoadSmallProgramIcon()
    {
        nint icon = 0;
        if (Environment.ProcessPath is { } exe)
        {
            _ = NativeMethods.ExtractIconEx(exe, 0, null, &icon, 1);
        }

        return icon;
    }

    /// <summary>Adds the icon; fails quietly while there is no taskbar, which reports itself with TaskbarCreated later.</summary>
    private void Show() => _shown = Send(NativeMethods.NIM_ADD) && Send(NativeMethods.NIM_SETVERSION);

    private bool Send(uint command)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = _window,
            uID = _id,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP | NativeMethods.NIF_SHOWTIP,
            uCallbackMessage = _callbackMessage,
            hIcon = _icon,
            uVersion = NativeMethods.NOTIFYICON_VERSION_4,
        };
        _toolTip.AsSpan(0, Math.Min(_toolTip.Length, ToolTipCapacity - 1)).CopyTo(new Span<char>(data.szTip, ToolTipCapacity));
        return NativeMethods.Shell_NotifyIcon(command, &data);
    }
}
