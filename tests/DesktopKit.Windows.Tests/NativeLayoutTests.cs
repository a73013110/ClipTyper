using System.Runtime.CompilerServices;
using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Tests;

/// <summary>Windows reads these structures by its own layout: Shell_NotifyIcon, RegisterClassEx and SetMenuItemInfo read past a wrong size, or refuse it.</summary>
public sealed class NativeLayoutTests
{
    private static bool Is64Bit => IntPtr.Size == 8;

    [Fact]
    public void Notify_icon_data_matches_the_windows_size() => Assert.Equal(Is64Bit ? 976 : 956, Unsafe.SizeOf<NOTIFYICONDATAW>());

    [Fact]
    public void Window_class_matches_the_windows_size() => Assert.Equal(Is64Bit ? 80 : 48, Unsafe.SizeOf<WNDCLASSEXW>());

    [Fact]
    public void Menu_item_info_matches_the_windows_size() => Assert.Equal(Is64Bit ? 80 : 48, Unsafe.SizeOf<MENUITEMINFOW>());
}
