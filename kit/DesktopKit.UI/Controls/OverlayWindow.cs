using System.Collections;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DesktopKit.UI.Interop;
using DesktopKit.UI.Motion;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A small window that floats above all others in the bottom-right corner of the screen and never takes the focus, not
/// even when clicked, so it can accompany work in another program. Show and hide it with <see cref="IsOpen"/>; it slides in
/// and out.
/// </summary>
/// <remarks>
/// It goes to the screen of the window the user works in, each time it opens or its content changes size. Its height
/// follows the content; give it a <see cref="FrameworkElement.Width"/>, and the content a margin to keep it off the edges.
/// Make its buttons <c>Focusable="False"</c>, because a focused button would want the keyboard. The content is a card of the
/// style <c>Flyout</c>; its shadow comes with the overlay and lets clicks through (<see cref="OverlayShadow"/>).
/// </remarks>
public class OverlayWindow : Window
{
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen), typeof(bool), typeof(OverlayWindow), new FrameworkPropertyMetadata(false, OnIsOpenChanged));

    private FrameworkElement? _shadow;

    public OverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.Height;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
    }

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    protected override IEnumerator LogicalChildren => new[] { Content, _shadow }.Where(child => child is not null).GetEnumerator();

    /// <summary>What moves and fades when the overlay comes and goes.</summary>
    private IEnumerable<UIElement> Layers => new[] { Content, _shadow }.OfType<UIElement>();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE);

        // Without activation, and out of Alt+Tab.
        _ = NativeMethods.SetWindowLongPtr(
            handle, NativeMethods.GWL_EXSTYLE, style | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW);
        var source = HwndSource.FromHwnd(handle);
        source.AddHook(WindowProc);

        _shadow = OverlayShadow.Attach(this, source);
        AddLogicalChild(_shadow);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (OverlayWindow)d;
        if (e.NewValue is true)
        {
            window.Open();
        }
        else
        {
            window.Leave();
        }
    }

    private void Open()
    {
        var wasHidden = !IsVisible; // Otherwise it was on its way out, and only has to turn back.
        foreach (var layer in Layers)
        {
            MotionSystem.Reset(layer);
            layer.IsHitTestVisible = true;
        }

        Show();
        MoveToCorner(); // Its size may be the same as last time, but the user may be on another screen.
        if (wasHidden && MotionSystem.IsEnabled)
        {
            foreach (var layer in Layers)
            {
                MotionSystem.Enter(layer);
            }
        }
    }

    private void Leave()
    {
        if (!IsVisible || !MotionSystem.IsEnabled)
        {
            Hide();
            return;
        }

        foreach (var layer in Layers)
        {
            layer.IsHitTestVisible = false; // What is on its way out does nothing any more.
            MotionSystem.Leave(layer, () =>
            {
                if (!IsOpen)
                {
                    Hide();
                }
            });
        }
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case NativeMethods.WM_MOUSEACTIVATE:
                handled = true;
                return NativeMethods.MA_NOACTIVATE;
            case NativeMethods.WM_SIZE:
                MoveToCorner(); // Other content, or a screen with different scaling.
                break;
        }

        return 0;
    }

    /// <summary>In screen pixels rather than WPF units, whose size differs between screens with different scaling.</summary>
    private unsafe void MoveToCorner()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == 0 || !NativeMethods.GetWindowRect(handle, out var window))
        {
            return;
        }

        var monitor = NativeMethods.MonitorFromWindow(NativeMethods.GetForegroundWindow(), NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { Size = (uint)sizeof(NativeMethods.MONITORINFO) };
        if (!NativeMethods.GetMonitorInfo(monitor, &info))
        {
            return;
        }

        // Also puts the window back above other topmost windows that came later.
        _ = NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HWND_TOPMOST,
            info.WorkArea.Right - (window.Right - window.Left),
            info.WorkArea.Bottom - (window.Bottom - window.Top),
            0,
            0,
            NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }
}
