using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>The message box of Windows, for an error that has to be told even when the app's own windows cannot be.</summary>
public static class ErrorDialog
{
    /// <summary>Shows the message and waits until the user closes it, running a message loop meanwhile.</summary>
    public static void Show(string title, string message)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        _ = NativeMethods.MessageBox(0, message, title, NativeMethods.MB_OK | NativeMethods.MB_ICONERROR | NativeMethods.MB_SETFOREGROUND);
    }
}
