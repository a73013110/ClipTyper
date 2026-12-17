using System.Runtime.InteropServices;

namespace ClipTyper.UI.Interop;

internal static unsafe partial class NativeMethods
{
    public const uint DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    public const uint DWMWA_CAPTION_COLOR = 35;
    public const uint DWMWA_COLOR_DEFAULT = 0xFFFFFFFF;

    public const int WM_SYSCOLORCHANGE = 0x0015;
    public const int WM_SETTINGCHANGE = 0x001A;
    public const int WM_THEMECHANGED = 0x031A;

    [LibraryImport("dwmapi.dll")]
    public static partial int DwmSetWindowAttribute(nint hwnd, uint dwAttribute, void* pvAttribute, uint cbAttribute);
}
