using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using DesktopKit.UI.Interop;

namespace DesktopKit.UI.Controls;

/// <summary>
/// The shadow of an <see cref="OverlayWindow"/>, in a window of its own that stays right behind it until it closes. Windows
/// gives a click to whatever drew the pixel, however faint, unless the whole window lets clicks through; so the overlay,
/// which has buttons, cannot draw its own shadow without keeping the clicks on it from the program below.
/// </summary>
internal sealed class OverlayShadow : IDisposable
{
    private readonly nint _overlay;
    private readonly HwndSource _source;

    private OverlayShadow(nint overlay, UIElement content)
    {
        _overlay = overlay;
        _source = new HwndSource(new HwndSourceParameters
        {
            WindowStyle = NativeMethods.WS_POPUP,
            ExtendedWindowStyle = (int)(NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOPMOST
                | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW),
            UsesPerPixelTransparency = true,
        })
        {
            SizeToContent = SizeToContent.WidthAndHeight,
            RootVisual = content,
        };
    }

    /// <summary>
    /// Gives an overlay its shadow. Returns what draws it: animate it along with the overlay's content, and make it a logical
    /// child of the overlay, so that it finds the same resources.
    /// </summary>
    public static FrameworkElement Attach(OverlayWindow overlay, HwndSource source)
    {
        var content = new Control { Focusable = false };
        content.SetResourceReference(FrameworkElement.StyleProperty, "Flyout.Shadow");
        content.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(Window.ActualWidth)) { Source = overlay });
        content.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Window.ActualHeight)) { Source = overlay });

        var shadow = new OverlayShadow(source.Handle, content);
        source.AddHook(shadow.OnOverlayMessage);
        shadow._source.AddHook(shadow.OnMessage);
        overlay.Closed += (_, _) => shadow.Dispose();
        return content;
    }

    public void Dispose() => _source.Dispose();

    private nint OnOverlayMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WM_WINDOWPOSCHANGED)
        {
            Follow(); // It was moved, resized, shown, hidden or put above others.
        }

        return 0;
    }

    private nint OnMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WM_SIZE)
        {
            Follow(); // On a screen with different scaling, WPF resizes the window from where it then is.
        }

        return 0;
    }

    private void Follow()
    {
        if (NativeMethods.GetWindowRect(_overlay, out var overlay))
        {
            _ = NativeMethods.SetWindowPos(
                _source.Handle,
                _overlay,
                overlay.Left,
                overlay.Top,
                0,
                0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE
                    | (NativeMethods.IsWindowVisible(_overlay) ? NativeMethods.SWP_SHOWWINDOW : NativeMethods.SWP_HIDEWINDOW));
        }
    }
}
