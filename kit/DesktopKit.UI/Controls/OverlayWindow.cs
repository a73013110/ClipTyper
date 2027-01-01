using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using DesktopKit.UI.Interop;
using DesktopKit.UI.Motion;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A small window that floats above all others in the bottom-right corner of the screen and never takes the focus, not
/// even when clicked, so it can accompany work in another program. Show and hide it with <see cref="IsOpen"/>; its content
/// slides in and out.
/// </summary>
/// <remarks>
/// It goes to the screen of the window the user works in, each time it opens or its content changes size. Its height
/// follows the content; give it a <c>Width</c>. Windows draws its frame: rounded corners and a shadow that
/// lies outside the window, so clicks on the shadow reach the program below. Make its buttons <c>Focusable="False"</c>,
/// because a focused button would want the keyboard.
/// </remarks>
public class OverlayWindow : Window
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<OverlayWindow, bool>(nameof(IsOpen));

    /// <summary>Stops what moves now, so the overlay can turn back halfway.</summary>
    private Action? _stopMotion;

    public OverlayWindow()
    {
        WindowDecorations = WindowDecorations.BorderOnly;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        SizeToContent = SizeToContent.Height;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;

        // Without activation, not even by a click, and out of Alt+Tab.
        Win32Properties.AddWindowStylesCallback(
            this, (style, extendedStyle) => (style, extendedStyle | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW));
        Win32Properties.AddWndProcHookCallback(this, WindowProc);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>What moves and fades when the overlay comes and goes.</summary>
    private Control? Layer => Presenter;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty)
        {
            if (change.NewValue is true)
            {
                Open();
            }
            else
            {
                Leave();
            }
        }
    }

    private void Open()
    {
        var motion = Restart();
        if (!IsVisible)
        {
            // Show() on a window that is already shown would activate it.
            Show();
            MoveToCorner();
            if (Layer is { } layer)
            {
                _ = MotionSystem.EnterAsync(layer, motion);
            }
        }
        else
        {
            // It was there, or on its way out, and only has to turn back. The user may be on another screen by now.
            MoveToCorner();
            if (Layer is { } layer)
            {
                MotionSystem.Reset(layer);
            }
        }

        Layer?.IsHitTestVisible = true;
    }

    private async void Leave()
    {
        var motion = Restart();
        if (!IsVisible || Layer is not { } layer)
        {
            Hide();
            return;
        }

        layer.IsHitTestVisible = false; // What is on its way out does nothing any more.
        await MotionSystem.LeaveAsync(layer, motion);
        if (!motion.IsCancellationRequested && !IsOpen)
        {
            Hide();
        }
    }

    private CancellationToken Restart()
    {
        _stopMotion?.Invoke();
        var motion = new CancellationTokenSource();
        _stopMotion = motion.Cancel;
        return motion.Token;
    }

    private nint WindowProc(nint hwnd, uint message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case NativeMethods.WM_MOUSEACTIVATE:
                handled = true;
                return NativeMethods.MA_NOACTIVATE;
            case NativeMethods.WM_SIZE:
                Dispatcher.UIThread.Post(MoveToCorner); // Other content, or a screen with different scaling.
                break;
        }

        return 0;
    }

    /// <summary>In screen pixels, on the screen of the window in the foreground, which is where the user looks.</summary>
    private unsafe void MoveToCorner()
    {
        if (!OperatingSystem.IsWindows() || TryGetPlatformHandle()?.Handle is not { } handle || handle == 0
            || !NativeMethods.GetWindowRect(handle, out var window))
        {
            return;
        }

        var monitor = NativeMethods.MonitorFromWindow(NativeMethods.GetForegroundWindow(), NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { Size = (uint)sizeof(NativeMethods.MONITORINFO) };
        if (!NativeMethods.GetMonitorInfo(monitor, &info))
        {
            return;
        }

        // A little off the edges, as Windows places its own notifications; also puts the window back above other topmost ones.
        var margin = (int)Math.Round(12 * DesktopScaling);
        _ = NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HWND_TOPMOST,
            info.WorkArea.Right - (window.Right - window.Left) - margin,
            info.WorkArea.Bottom - (window.Bottom - window.Top) - margin,
            0,
            0,
            NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }
}
