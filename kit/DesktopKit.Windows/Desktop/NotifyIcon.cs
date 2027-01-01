using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>Where on the screen, in pixels, the menu of a <see cref="NotifyIcon"/> belongs: at the pointer, or at the icon when asked for with the keyboard.</summary>
public sealed class NotifyIconMenuEventArgs(int x, int y, bool fromKeyboard) : EventArgs
{
    public int X { get; } = x;

    public int Y { get; } = y;

    public bool FromKeyboard { get; } = fromKeyboard;
}

/// <summary>
/// The app's icon in the notification area (system tray), showing the exe's own icon. It comes back by itself when
/// Explorer restarts, and <see cref="Dispose"/> removes it, so no icon is left behind after the app exits.
/// </summary>
public sealed unsafe class NotifyIcon : IDisposable
{
    /// <summary>The private message, <c>WM_APP + 1</c>, that carries the icon's events to the window.</summary>
    public const uint CallbackMessage = NativeMethods.WM_APP + 1;

    private const int ToolTipCapacity = 128; // szTip, including the terminating null.

    // Explorer broadcasts this to every top-level window when it creates the taskbar, e.g. after it restarts.
    private static readonly uint s_taskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");

    private readonly MessageWindow _window;
    private readonly uint _id;
    private readonly nint _icon;
    private string _toolTip;
    private bool _shown;
    private bool _rightClicked;
    private bool _disposed;

    /// <param name="window">Receives the icon's messages; the events are raised on its thread.</param>
    /// <param name="toolTip">Text shown when pointing at the icon; longer than 127 characters is cut.</param>
    /// <param name="id">Any id unique among the window's icons.</param>
    public NotifyIcon(MessageWindow window, string toolTip, uint id = 1)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _toolTip = toolTip ?? throw new ArgumentNullException(nameof(toolTip));
        _id = id;
        _icon = LoadSmallProgramIcon();

        // When the app runs as administrator, the window would not get these from Explorer otherwise.
        window.AllowMessageFromLowerPrivilege(s_taskbarCreated);
        window.AllowMessageFromLowerPrivilege(CallbackMessage);
        window.AddHook(OnMessage);
        Show();
    }

    /// <summary>Clicked the icon, or chose it with the keyboard and pressed Enter or Space.</summary>
    public event EventHandler? Selected;

    /// <summary>Right-clicked the icon, or pressed the menu key or Shift+F10 on it.</summary>
    public event EventHandler<NotifyIconMenuEventArgs>? ContextMenuRequested;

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

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _window.RemoveHook(OnMessage);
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
    /// the .ico the same way as a window's own icon.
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

    private nint OnMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (s_taskbarCreated != 0 && message == s_taskbarCreated)
        {
            Show(); // The icon went away with the old taskbar.
            return 0;
        }

        // NOTIFYICON_VERSION_4: the low word of lParam is the event, the high word the icon id. wParam is the point, its
        // coordinates signed, as a screen can lie left of or above the first.
        if (message != CallbackMessage || (uint)((lParam >> 16) & 0xFFFF) != _id)
        {
            return 0;
        }

        handled = true;
        switch ((int)(lParam & 0xFFFF))
        {
            case NativeMethods.NIN_SELECT or NativeMethods.NIN_KEYSELECT:
                Selected?.Invoke(this, EventArgs.Empty);
                break;
            case NativeMethods.WM_RBUTTONUP: // Comes right before the request for the menu, unless that is from the keyboard.
                _rightClicked = true;
                break;
            case NativeMethods.WM_CONTEXTMENU:
                var request = new NotifyIconMenuEventArgs((short)(wParam & 0xFFFF), (short)((wParam >> 16) & 0xFFFF), fromKeyboard: !_rightClicked);
                _rightClicked = false;
                ContextMenuRequested?.Invoke(this, request);
                break;
        }

        return 0;
    }

    /// <summary>Adds the icon; fails quietly while there is no taskbar, which reports itself with TaskbarCreated later.</summary>
    private void Show() => _shown = Send(NativeMethods.NIM_ADD) && Send(NativeMethods.NIM_SETVERSION);

    private bool Send(uint command)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = _window.Handle,
            uID = _id,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP | NativeMethods.NIF_SHOWTIP,
            uCallbackMessage = CallbackMessage,
            hIcon = _icon,
            uVersion = NativeMethods.NOTIFYICON_VERSION_4,
        };
        _toolTip.AsSpan(0, Math.Min(_toolTip.Length, ToolTipCapacity - 1)).CopyTo(new Span<char>(data.szTip, ToolTipCapacity));
        return NativeMethods.Shell_NotifyIcon(command, &data);
    }
}
