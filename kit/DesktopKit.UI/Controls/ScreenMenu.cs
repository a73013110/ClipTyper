using DesktopKit.UI.Interop;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Windows.Graphics;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Shows a WinUI menu at a point of the screen, for something that is in no window, such as an icon in the notification area.
/// </summary>
/// <remarks>
/// A flyout needs a window to belong to, and closes with a click elsewhere or Esc only while that window is active. This one
/// is fully transparent and lets clicks through, and it is there only as long as the menu is. A flyout that is still closing
/// cannot open, so a menu asked for meanwhile, as by a second right-click, waits until the last one is gone.
/// </remarks>
public sealed partial class ScreenMenu : Window
{
    private readonly Grid _anchor = new();
    private readonly MenuFlyout _menu;
    private readonly nint _handle;
    private bool _fromKeyboard;
    private bool _isMenuShown;
    private Action? _showNext;

    public ScreenMenu(MenuFlyout menu)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        _menu.ShouldConstrainToRootBounds = false;
        _menu.Opened += OnMenuOpened;
        _menu.Closed += OnMenuClosed;
        Closed += (_, _) =>
        {
            _menu.Closed -= OnMenuClosed;
            _showNext = null;
        };
        Content = _anchor;

        // A flyout can only open on what WinUI has loaded, which the first time is a moment after the window is shown.
        _anchor.Loaded += (_, _) => Open();

        _handle = FloatingWindow.SetUp(this);
        _ = NativeMethods.SetLayeredWindowAttributes(_handle, 0, 0, NativeMethods.LWA_ALPHA);
    }

    /// <summary>
    /// Opens the menu above the point, or wherever there is room for it beside the point. If it is open elsewhere, it moves here.
    /// </summary>
    /// <param name="x">In screen pixels, like <paramref name="y"/>.</param>
    /// <param name="fromKeyboard">Whether to mark the item that has the focus, as menus do for those who use the keyboard.</param>
    public void ShowAt(int x, int y, ElementTheme theme, bool fromKeyboard)
    {
        if (_isMenuShown)
        {
            _showNext = () => ShowAt(x, y, theme, fromKeyboard);
            _menu.Hide();
            return;
        }

        _fromKeyboard = fromKeyboard;
        _anchor.RequestedTheme = theme;
        AppWindow.MoveAndResize(new RectInt32(x, y, 1, 1)); // Windows makes it somewhat larger.
        Activate();
        _ = NativeMethods.SetForegroundWindow(_handle);
        if (_anchor.IsLoaded)
        {
            Open();
        }
    }

    private void OnMenuOpened(object? sender, object e)
    {
        _isMenuShown = true;

        // After WinUI has given the first item the focus, which it marks whatever the menu was asked for with.
        _ = DispatcherQueue.TryEnqueue(() => _menu.Items[0].Focus(_fromKeyboard ? FocusState.Keyboard : FocusState.Pointer));
    }

    /// <summary>The menu is gone only now, not yet when <see cref="FlyoutBase.IsOpen"/> says so.</summary>
    private void OnMenuClosed(object? sender, object e)
    {
        if (_showNext is null)
        {
            _isMenuShown = false;
            AppWindow.Hide();
        }
        else
        {
            _ = DispatcherQueue.TryEnqueue(ShowNext); // A flyout does not open from within its own Closed event either.
        }
    }

    private void ShowNext()
    {
        var showNext = _showNext;
        _showNext = null;
        _isMenuShown = false;
        showNext?.Invoke();
    }

    private void Open() =>
        _menu.ShowAt(_anchor, new FlyoutShowOptions { Position = new Point(0, 0), Placement = FlyoutPlacementMode.TopEdgeAlignedLeft });
}
