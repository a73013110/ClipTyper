using System.Runtime.CompilerServices;
using ClipTyper.Windows.Native;

namespace ClipTyper.Windows.Tests;

/// <summary>
/// Windows reads these structures by its own layout: SendInput rejects every call whose <c>cbSize</c> differs from
/// <c>sizeof(INPUT)</c>, and Shell_NotifyIcon and RegisterClassEx read past a wrong size.
/// </summary>
public sealed class NativeLayoutTests
{
    private static bool Is64Bit => IntPtr.Size == 8;

    [Fact]
    public void Input_struct_matches_the_windows_size() => Assert.Equal(Is64Bit ? 40 : 28, Unsafe.SizeOf<INPUT>());

    [Fact]
    public void Keyboard_input_starts_after_the_type_field() => Assert.Equal(Is64Bit ? 24 : 16, Unsafe.SizeOf<KEYBDINPUT>());

    [Fact]
    public void Notify_icon_data_matches_the_windows_size() => Assert.Equal(Is64Bit ? 976 : 956, Unsafe.SizeOf<NOTIFYICONDATAW>());

    [Fact]
    public void Window_class_matches_the_windows_size() => Assert.Equal(Is64Bit ? 80 : 48, Unsafe.SizeOf<WNDCLASSEXW>());
}
