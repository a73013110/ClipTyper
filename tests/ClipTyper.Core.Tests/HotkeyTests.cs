using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;

namespace ClipTyper.Core.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Shift+V", "Ctrl+Shift+V")]
    [InlineData("shift + control + v", "Ctrl+Shift+V")]
    [InlineData("Win+Alt+F12", "Ctrl+Alt+F12", false)]
    [InlineData("Alt+Win+0", "Alt+Win+0")]
    [InlineData("F9", "F9")]
    [InlineData("Ctrl+Space", "Ctrl+Space")]
    public void Parses_and_formats(string text, string expected, bool shouldMatch = true)
    {
        Assert.True(Hotkey.TryParse(text, out var hotkey));
        Assert.Equal(shouldMatch, expected == hotkey.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("V")]
    [InlineData("Shift+V")]
    [InlineData("Ctrl+Ctrl+V")]
    [InlineData("Ctrl+Escape")]
    [InlineData("Hyper+V")]
    [InlineData("Ctrl+")]
    public void Rejects_invalid_or_unsafe_hotkeys(string text) => Assert.False(Hotkey.TryParse(text, out _));

    [Fact]
    public void Default_is_ctrl_shift_v()
    {
        Assert.Equal(KeyModifiers.Control | KeyModifiers.Shift, Hotkey.Default.Modifiers);
        Assert.Equal('V', Hotkey.Default.VirtualKey);
        Assert.False(default(Hotkey).IsValid);
    }

    [Fact]
    public void Key_labels_list_modifiers_in_a_fixed_order_then_the_key()
    {
        Assert.True(Hotkey.TryParse("Shift+Win+Ctrl+F5", out var hotkey));
        Assert.Equal(["Ctrl", "Shift", "Win", "F5"], hotkey.GetKeyLabels());
        Assert.Empty(default(Hotkey).GetKeyLabels());
    }
}
