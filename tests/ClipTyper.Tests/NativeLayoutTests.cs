using System.Runtime.CompilerServices;
using ClipTyper.Windows.Native;

namespace ClipTyper.Tests;

/// <summary>
/// SendInput rejects every call whose <c>cbSize</c> differs from Windows' own <c>sizeof(INPUT)</c>, and Shell_NotifyIcon
/// reads its structure by the Windows layout.
/// </summary>
public class NativeLayoutTests
{
    [Fact]
    public void Input_struct_matches_the_windows_size() =>
        Assert.Equal(IntPtr.Size == 8 ? 40 : 28, Unsafe.SizeOf<INPUT>());

    [Fact]
    public void Keyboard_input_starts_after_the_type_field() =>
        Assert.Equal(IntPtr.Size == 8 ? 24 : 16, Unsafe.SizeOf<KEYBDINPUT>());

    [Fact]
    public void Notify_icon_data_matches_the_windows_size() =>
        Assert.Equal(IntPtr.Size == 8 ? 976 : 956, Unsafe.SizeOf<NOTIFYICONDATAW>());

    [Fact]
    public void Color_ref_puts_red_in_the_low_byte() =>
        Assert.Equal(0x00332211u, ClipTyper.Windows.DesktopTheme.ToColorRef(0x11, 0x22, 0x33));
}
