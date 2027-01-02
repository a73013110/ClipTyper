using DesktopKit.UI.Interop;
using DesktopKit.UI.Motion;
using DesktopKit.UI.Theming;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using WinRT.Interop;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A small window that floats above all others in the bottom-right corner of the screen and never takes the focus, not
/// even when clicked, so it can accompany work in another program. Its content's <see cref="OverlayCard"/> shows and hides
/// it with <see cref="OverlayCard.IsOpen"/>, and its size follows the card.
/// </summary>
/// <remarks>
/// It goes to the screen of the window the user works in, each time it opens or its content changes size. Windows draws its
/// rounded corners and shadow, which let clicks through. The whole window fades and slides in and out, unless the user has
/// turned animation effects off. Give its buttons <c>AllowFocusOnInteraction="False"</c>, because a focused button would want the keyboard.
/// </remarks>
public partial class OverlayWindow : Window
{
    /// <summary>From the edges of the work area, as Windows keeps its notifications.</summary>
    private const double Margin = 12;

    private readonly FrameworkElement _content;
    private readonly OverlayCard _card;
    private readonly nint _handle;
    private readonly HashSet<nint> _hooked = [];
    private readonly Transition _presence;

    /// <param name="content">What the window shows.</param>
    /// <param name="card">The card in <paramref name="content"/> that says whether it is open.</param>
    protected OverlayWindow(FrameworkElement content, OverlayCard card)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _card = card ?? throw new ArgumentNullException(nameof(card));

        // A canvas lets what is on it be as large as it wants, whatever the size of the window, which follows it.
        var canvas = new Canvas();
        canvas.Children.Add(content);
        Content = canvas;
        _handle = WindowNative.GetWindowHandle(this);

        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.SetBorderAndTitleBar(false, false);
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;

        // Never activated, not even by a click, and neither on the taskbar nor in Alt+Tab. Layered, so that it can fade.
        var style = NativeMethods.GetWindowLongPtr(_handle, NativeMethods.GWL_EXSTYLE);
        _ = NativeMethods.SetWindowLongPtr(
            _handle, NativeMethods.GWL_EXSTYLE, style | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_LAYERED);
        WindowFrame.SetRoundCorners(_handle);
        WindowHook.Of(_handle).Add(OnMessage);
        _hooked.Add(_handle);

        // Has Windows ask for the frame again, now that OnMessage answers.
        _ = NativeMethods.SetWindowPos(
            _handle, 0, 0, 0, 0, 0,
            NativeMethods.SWP_FRAMECHANGED | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);

        if (OverlayBackdrop.IsSupported)
        {
            SystemBackdrop = new OverlayBackdrop();
        }

        _presence = new Transition(ShowPresence);
        card.HasBackdrop = SystemBackdrop is not null;
        card.IsOpenChanged += OnIsOpenChanged;
        card.SizeChanged += (_, _) => Place();
        Closed += (_, _) => _presence.Stop();
    }

    /// <summary>Called by <see cref="ThemeManager"/>.</summary>
    internal void ApplyTheme(AppTheme theme) => (SystemBackdrop as OverlayBackdrop)?.SetTheme(
        theme switch
        {
            AppTheme.Light => SystemBackdropTheme.Light,
            AppTheme.Dark => SystemBackdropTheme.Dark,
            _ => SystemBackdropTheme.Default,
        },
        theme == AppTheme.HighContrast);

    private void OnIsOpenChanged(object? sender, EventArgs e)
    {
        if (!_card.IsOpen)
        {
            _presence.Run(0, MotionSystem.Normal, AppWindow.Hide);
            return;
        }

        if (!AppWindow.IsVisible)
        {
            ShowPresence(_presence.Value); // Still where it left from.
            Place();
            AppWindow.Show(false); // Without activating it.
            KeepChildrenInactive(_handle);
        }

        Place(); // Its size may be the same as last time, but the user may be on another screen.
        _presence.Run(1, MotionSystem.Entrance);
    }

    /// <summary>0 is gone and 1 fully there; in between, the window is translucent and a little below its place.</summary>
    private void ShowPresence(double presence)
    {
        _ = NativeMethods.SetLayeredWindowAttributes(_handle, 0, (byte)Math.Round(presence * byte.MaxValue), NativeMethods.LWA_ALPHA);
        Place();
    }

    /// <summary>
    /// Makes the window as large as its content and puts it in the corner, above topmost windows that came later. In screen
    /// pixels, whose size per WinUI unit differs between screens.
    /// </summary>
    private unsafe void Place()
    {
        var monitor = NativeMethods.MonitorFromWindow(NativeMethods.GetForegroundWindow(), NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { Size = (uint)sizeof(NativeMethods.MONITORINFO) };
        _content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var scale = NativeMethods.GetDpiForWindow(_handle) / 96.0;
        var width = (int)Math.Ceiling(_content.DesiredSize.Width * scale);
        var height = (int)Math.Ceiling(_content.DesiredSize.Height * scale);
        if (width == 0 || height == 0 || !NativeMethods.GetMonitorInfo(monitor, &info))
        {
            return;
        }

        var margin = (int)Math.Round(Margin * scale);
        var slide = (int)Math.Round((1 - _presence.Value) * MotionSystem.SlideDistance * scale);
        _ = NativeMethods.SetWindowPos(
            _handle,
            NativeMethods.HWND_TOPMOST,
            info.WorkArea.Right - width - margin,
            info.WorkArea.Bottom - height - margin + slide,
            width,
            height,
            NativeMethods.SWP_NOACTIVATE);
    }

    /// <summary>
    /// WinUI takes pointer input in windows of its own inside this one, which would activate it on a click before this one
    /// hears of it. They come with the content, so they are looked for each time the window is shown.
    /// </summary>
    private void KeepChildrenInactive(nint parent)
    {
        for (var child = NativeMethods.GetWindow(parent, NativeMethods.GW_CHILD); child != 0;
             child = NativeMethods.GetWindow(child, NativeMethods.GW_HWNDNEXT))
        {
            if (_hooked.Add(child))
            {
                WindowHook.TryOf(child)?.Add(OnChildMessage);
            }

            KeepChildrenInactive(child);
        }
    }

    private static nint OnChildMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != NativeMethods.WM_MOUSEACTIVATE)
        {
            return 0;
        }

        handled = true;
        return NativeMethods.MA_NOACTIVATE;
    }

    private nint OnMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case NativeMethods.WM_MOUSEACTIVATE:
                handled = true;
                return NativeMethods.MA_NOACTIVATE;
            case NativeMethods.WM_NCCALCSIZE when wParam != 0:
                // No frame: without a border and a title bar there are still 3 pixels of one on each side, which would be cut off
                // the card. The edge and the shadow come from Windows' rounded corners, not from the frame.
                handled = true;
                return 0;
            case NativeMethods.WM_DPICHANGED:
                // Moved to a screen with other scaling: once WinUI has taken the new scale, size it again.
                _ = DispatcherQueue.TryEnqueue(Place);
                break;
        }

        return 0;
    }
}
