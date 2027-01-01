using DesktopKit.UI.Interop;
using DesktopKit.UI.Motion;
using DesktopKit.UI.Theming;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A small window that floats above all others in the bottom-right corner of the screen and never takes the focus, not
/// even when clicked, so it can accompany work in another program. Its content's <see cref="OverlayCard"/> shows and hides
/// it with <see cref="OverlayCard.IsOpen"/>, and its size follows the card.
/// </summary>
/// <remarks>
/// It goes to the screen of the window the user works in, each time it opens or its content changes size. Windows draws its
/// rounded corners and shadow, which let clicks through; what is on the card slides in, unless the user has turned animation
/// effects off. Give its buttons <c>AllowFocusOnInteraction="False"</c>, because a focused button would want the keyboard.
/// </remarks>
public partial class OverlayWindow : Window
{
    /// <summary>From the edges of the work area, as Windows keeps its notifications.</summary>
    private const double Margin = 12;

    private readonly FrameworkElement _content;
    private readonly OverlayCard _card;
    private readonly nint _handle;
    private readonly HashSet<nint> _hooked = [];

    /// <param name="content">What the window shows.</param>
    /// <param name="card">The card in <paramref name="content"/> that says whether it is open.</param>
    protected OverlayWindow(FrameworkElement content, OverlayCard card)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _card = card ?? throw new ArgumentNullException(nameof(card));
        content.HorizontalAlignment = HorizontalAlignment.Left;
        content.VerticalAlignment = VerticalAlignment.Top;
        Content = content;
        _handle = WindowNative.GetWindowHandle(this);

        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.SetBorderAndTitleBar(true, false); // A thin border, with its shadow, and no title bar.
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;

        // Never activated, not even by a click, and neither on the taskbar nor in Alt+Tab.
        var style = NativeMethods.GetWindowLongPtr(_handle, NativeMethods.GWL_EXSTYLE);
        _ = NativeMethods.SetWindowLongPtr(
            _handle, NativeMethods.GWL_EXSTYLE, style | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW);
        WindowFrame.SetRoundCorners(_handle);
        WindowHook.Of(_handle).Add(OnMessage);
        _hooked.Add(_handle);

        if (OverlayBackdrop.IsSupported)
        {
            SystemBackdrop = new OverlayBackdrop();
        }

        card.HasBackdrop = SystemBackdrop is not null;
        card.IsOpenChanged += OnIsOpenChanged;
        card.SizeChanged += (_, _) => Fit();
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
            AppWindow.Hide();
            return;
        }

        Fit();
        if (!AppWindow.IsVisible)
        {
            AppWindow.Show(false); // Without activating it.
            KeepChildrenInactive(_handle);
            if (_card.Content is UIElement inside)
            {
                MotionSystem.Enter(inside); // The card itself stays, as it is the window's background where there is no acrylic.
            }
        }

        MoveToCorner(); // Its size may be the same as last time, but the user may be on another screen.
    }

    /// <summary>Makes the window as large as its content, in screen pixels, whose size per WinUI unit differs between screens.</summary>
    private void Fit()
    {
        _content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var scale = NativeMethods.GetDpiForWindow(_handle) / 96.0;
        var width = (int)Math.Ceiling(_content.DesiredSize.Width * scale);
        var height = (int)Math.Ceiling(_content.DesiredSize.Height * scale);
        if (width == 0 || height == 0)
        {
            return;
        }

        if (AppWindow.ClientSize.Width != width || AppWindow.ClientSize.Height != height)
        {
            AppWindow.ResizeClient(new SizeInt32(width, height));
            MoveToCorner();
        }
    }

    private unsafe void MoveToCorner()
    {
        var monitor = NativeMethods.MonitorFromWindow(NativeMethods.GetForegroundWindow(), NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { Size = (uint)sizeof(NativeMethods.MONITORINFO) };
        if (!NativeMethods.GetMonitorInfo(monitor, &info))
        {
            return;
        }

        var margin = (int)Math.Round(Margin * NativeMethods.GetDpiForWindow(_handle) / 96.0);
        var size = AppWindow.Size;

        // Also puts the window back above other topmost windows that came later.
        _ = NativeMethods.SetWindowPos(
            _handle,
            NativeMethods.HWND_TOPMOST,
            info.WorkArea.Right - size.Width - margin,
            info.WorkArea.Bottom - size.Height - margin,
            0,
            0,
            NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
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
            case NativeMethods.WM_DPICHANGED:
                // Moved to a screen with other scaling: once WinUI has taken the new scale, fit again.
                _ = DispatcherQueue.TryEnqueue(Fit);
                break;
        }

        return 0;
    }
}
