using DesktopKit.App.Native;
using DesktopKit.UI.Interop;
using DesktopKit.Windows.Desktop;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;

namespace DesktopKit.App.Shell;

/// <summary>
/// The frame of an app's main window: its content reaches into the title bar, where the app draws its own (a
/// <see cref="Microsoft.UI.Xaml.Controls.TitleBar"/>), under Windows' own buttons; the exe's icon; and its size, centered on
/// the screen, with the smallest size it keeps. Sizes are in WinUI units, as on a screen at 100 %.
/// </summary>
public static class ShellChrome
{
    public static void Apply(Window window, UIElement titleBar, Size size, Size minimumSize)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(titleBar);
        window.ExtendsContentIntoTitleBar = true;
        window.SetTitleBar(titleBar);
        window.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

        var handle = WindowNative.GetWindowHandle(window);
        ProgramIcon.ApplyTo(handle);

        var scale = NativeMethods.GetDpiForWindow(handle) / 96.0;
        var width = (int)Math.Round(size.Width * scale);
        var height = (int)Math.Round(size.Height * scale);
        var area = DisplayArea.GetFromWindowId(window.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        window.AppWindow.MoveAndResize(new RectInt32(
            area.X + Math.Max(0, (area.Width - width) / 2),
            area.Y + Math.Max(0, (area.Height - height) / 2),
            Math.Min(width, area.Width),
            Math.Min(height, area.Height)));

        WindowHook.Of(handle).Add((uint message, nint wParam, nint lParam, ref bool handled) =>
        {
            if (message == NativeMethods.WM_GETMINMAXINFO)
            {
                KeepMinimumSize(handle, lParam, minimumSize);
            }

            return 0;
        });
    }

    /// <summary>In screen pixels of the screen the window is on now, which may have other scaling than where it opened.</summary>
    private static unsafe void KeepMinimumSize(nint window, nint lParam, Size minimumSize)
    {
        var scale = NativeMethods.GetDpiForWindow(window) / 96.0;
        var info = (NativeMethods.MINMAXINFO*)lParam;
        info->MinTrackSize.X = (int)Math.Round(minimumSize.Width * scale);
        info->MinTrackSize.Y = (int)Math.Round(minimumSize.Height * scale);
    }
}
