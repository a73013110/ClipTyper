using DesktopKit.Core.Input;

namespace DesktopKit.Core.Tests;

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
    public void A_hotkey_written_in_code_has_to_be_one()
    {
        var hotkey = Hotkey.Parse("Ctrl+Shift+V");

        Assert.Equal(KeyModifiers.Control | KeyModifiers.Shift, hotkey.Modifiers);
        Assert.Equal('V', hotkey.VirtualKey);
        Assert.Throws<FormatException>(() => Hotkey.Parse("V"));
    }

    [Fact]
    public void The_default_value_is_no_hotkey() => Assert.False(default(Hotkey).IsValid);

    [Fact]
    public void Key_labels_list_modifiers_in_a_fixed_order_then_the_key()
    {
        Assert.True(Hotkey.TryParse("Shift+Win+Ctrl+F5", out var hotkey));
        Assert.Equal(["Ctrl", "Shift", "Win", "F5"], hotkey.GetKeyLabels());
        Assert.Empty(default(Hotkey).GetKeyLabels());
    }
}
