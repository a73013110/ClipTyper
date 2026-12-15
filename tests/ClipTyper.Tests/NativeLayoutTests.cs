using System.Runtime.CompilerServices;
using ClipTyper.Windows.Native;

namespace ClipTyper.Tests;

/// <summary>SendInput rejects every call whose <c>cbSize</c> differs from Windows' own <c>sizeof(INPUT)</c>.</summary>
public class NativeLayoutTests
{
    [Fact]
    public void Input_struct_matches_the_windows_size() =>
        Assert.Equal(IntPtr.Size == 8 ? 40 : 28, Unsafe.SizeOf<INPUT>());

    [Fact]
    public void Keyboard_input_starts_after_the_type_field() =>
        Assert.Equal(IntPtr.Size == 8 ? 24 : 16, Unsafe.SizeOf<KEYBDINPUT>());
}
