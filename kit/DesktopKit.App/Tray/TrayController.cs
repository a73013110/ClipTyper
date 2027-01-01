using System.ComponentModel;
using DesktopKit.App.Native;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Controls;
using DesktopKit.UI.Interop;
using DesktopKit.UI.Theming;
using DesktopKit.Windows.Desktop;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinRT.Interop;

namespace DesktopKit.App.Tray;

/// <summary>
/// Gives the main window an icon in the notification area and keeps the window there while it is minimized, so the
/// program works on in the background. Clicking the icon shows the window again; its menu opens the window or one of its pages,
/// or exits. Closing the window still exits, and the icon goes with it.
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
    private readonly ThemeManager _themes;
    private readonly NotifyIcon _icon;
    private readonly string _appName;
    private readonly SynchronizationContext _context;
    private ScreenMenu? _menu;
    private bool _disposed;

    public TrayController(Window window, IShellViewModel shell, MessageWindow messages, string appName, ThemeManager themes, SynchronizationContext context)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        ArgumentNullException.ThrowIfNull(messages);
        _appName = appName ?? throw new ArgumentNullException(nameof(appName));
        _themes = themes ?? throw new ArgumentNullException(nameof(themes));
        _handle = WindowNative.GetWindowHandle(window);
        _context = context ?? throw new ArgumentNullException(nameof(context));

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
        _menu?.Close();
    }

    private void OnIconSelected(object? sender, EventArgs e) => ShowWindow();

    // After the icon's message has been handled, rather than inside it.
    private void OnContextMenuRequested(object? sender, NotifyIconMenuEventArgs e) => _context.Post(_ =>
    {
        if (!_disposed)
        {
            _menu ??= new ScreenMenu(CreateMenu());
            _menu.ShowAt(e.X, e.Y, _themes.ElementTheme, e.FromKeyboard);
        }
    }, null);

    /// <summary>The window, its pages, and the way out. Tools find an item by its automation id.</summary>
    private MenuFlyout CreateMenu()
    {
        var menu = new MenuFlyout();
        menu.Items.Add(CreateItem("TrayOpen", KitStrings.Tray_Open.Format(_appName), Glyphs.OpenWindow, ShowWindow));
        menu.Items[0].FontWeight = FontWeights.Bold; // What clicking the icon does, as Windows menus show it.
        foreach (var page in _shell.Navigator.Others)
        {
            menu.Items.Add(CreateItem($"Tray{page.Id}", page.Title, page.Icon, () =>
            {
                page.IsOpen = true;
                ShowWindow();
            }));
        }

        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(CreateItem("TrayExit", KitStrings.Tray_Exit, Glyphs.Exit, _window.Close));
        return menu;
    }

    private static MenuFlyoutItem CreateItem(string id, string text, string glyph, Action choose)
    {
        var item = new MenuFlyoutItem { Text = text, Icon = new FontIcon { Glyph = glyph } };
        AutomationProperties.SetAutomationId(item, id);
        item.Click += (_, _) => choose();
        return item;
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
            _context.Post(_ => NativeMethods.ShowWindow(_handle, NativeMethods.SW_HIDE), null);
        }

        return 0;
    }

    private void OnWindowClosed(object sender, WindowEventArgs args) => Dispose();
}
