using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>The exe's own icon (its ApplicationIcon) on a window, for its taskbar button and Alt+Tab.</summary>
public static unsafe class ProgramIcon
{
    /// <summary>Gives the window the exe's icon, in the large and the small size. The icons last as long as the program.</summary>
    public static void ApplyTo(nint window)
    {
        if (Environment.ProcessPath is not { } exe)
        {
            return;
        }

        nint large = 0;
        nint small = 0;
        if (NativeMethods.ExtractIconEx(exe, 0, &large, &small, 1) == 0)
        {
            return;
        }

        _ = NativeMethods.SendMessage(window, NativeMethods.WM_SETICON, NativeMethods.ICON_BIG, large);
        _ = NativeMethods.SendMessage(window, NativeMethods.WM_SETICON, NativeMethods.ICON_SMALL, small);
    }
}
