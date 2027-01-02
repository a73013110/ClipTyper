using DesktopKit.UI.Interop;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace DesktopKit.UI.Controls;

/// <summary>What the windows have in common that float above those of every program and are no window to the user.</summary>
internal static class FloatingWindow
{
    /// <summary>
    /// Takes the border and the title bar off the window, keeps it above others and out of the taskbar and Alt+Tab, and makes it
    /// layered, which lets it be translucent.
    /// </summary>
    /// <param name="extendedStyle">Further extended window styles (WS_EX).</param>
    /// <returns>The window's handle.</returns>
    public static nint SetUp(Window window, nint extendedStyle = 0)
    {
        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.SetBorderAndTitleBar(false, false);
        window.AppWindow.SetPresenter(presenter);
        window.AppWindow.IsShownInSwitchers = false;

        var handle = WindowNative.GetWindowHandle(window);
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE);
        _ = NativeMethods.SetWindowLongPtr(
            handle, NativeMethods.GWL_EXSTYLE, style | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_LAYERED | extendedStyle);
        return handle;
    }
}
