using DesktopKit.UI.Interop;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Shows a WinUI menu at a point of the screen, for something that is in no window, such as an icon in the notification area.
/// </summary>
/// <remarks>
/// A flyout needs a window to belong to, and closes with a click elsewhere or Esc only while that window is active. This one
/// is fully transparent and lets clicks through, and it is there only as long as the menu is.
/// </remarks>
public sealed partial class ScreenMenu : Window
{
    private readonly Grid _anchor = new();
    private readonly MenuFlyout _menu;
    private readonly nint _handle;
    private bool _fromKeyboard;

    public ScreenMenu(MenuFlyout menu)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        _menu.ShouldConstrainToRootBounds = false;
        _menu.Opened += OnMenuOpened;
        _menu.Closed += OnMenuClosed;
        Closed += (_, _) => _menu.Closed -= OnMenuClosed;
        Content = _anchor;

        // A flyout can only open on what WinUI has loaded, which the first time is a moment after the window is shown.
        _anchor.Loaded += (_, _) => Open();

        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        presenter.SetBorderAndTitleBar(false, false);
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;
        _handle = WindowNative.GetWindowHandle(this);
        var style = NativeMethods.GetWindowLongPtr(_handle, NativeMethods.GWL_EXSTYLE);
        _ = NativeMethods.SetWindowLongPtr(_handle, NativeMethods.GWL_EXSTYLE, style | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_LAYERED);
        _ = NativeMethods.SetLayeredWindowAttributes(_handle, 0, 0, NativeMethods.LWA_ALPHA);
    }

    /// <summary>Opens the menu above the point, or wherever there is room for it beside the point.</summary>
    /// <param name="x">In screen pixels, like <paramref name="y"/>.</param>
    /// <param name="fromKeyboard">Whether to mark the item that has the focus, as menus do for those who use the keyboard.</param>
    public void ShowAt(int x, int y, ElementTheme theme, bool fromKeyboard)
    {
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

    // After WinUI has given the first item the focus, which it marks whatever the menu was asked for with.
    private void OnMenuOpened(object? sender, object e) => _ = DispatcherQueue.TryEnqueue(
        () => _menu.Items[0].Focus(_fromKeyboard ? FocusState.Keyboard : FocusState.Pointer));

    private void OnMenuClosed(object? sender, object e) => AppWindow.Hide();

    private void Open() =>
        _menu.ShowAt(_anchor, new FlyoutShowOptions { Position = new Point(0, 0), Placement = FlyoutPlacementMode.TopEdgeAlignedLeft });
}
