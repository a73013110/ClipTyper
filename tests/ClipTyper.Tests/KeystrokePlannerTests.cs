using System.Text;
using ClipTyper.Core.Input;

namespace ClipTyper.Tests;

public class KeystrokePlannerTests
{
    private static readonly FakeUsLayout Layout = new();

    [Theory]
    [InlineData(InputMode.Unicode)]
    [InlineData(InputMode.Keyboard)]
    public void Enter_and_tab_are_always_their_fixed_keys(InputMode mode)
    {
        var plan = KeystrokePlanner.Create("\n\t", mode, Layout);

        Assert.Equal([KeyChord.Enter, KeyChord.Tab], plan.Keystrokes.Select(k => k.Chord));
        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Key, k.Kind));
        Assert.True(plan.Keystrokes[0].IsNewline);
    }

    [Fact]
    public void Unicode_mode_sends_every_text_character_as_itself()
    {
        // Shifted symbols, letters, full-width punctuation and CJK all take the same path, so no character
        // depends on Shift or on the layout, and the order cannot change between two kinds of input.
        const string Text = "#Finish<>Cases\uFF09\u4E2D";
        var plan = KeystrokePlanner.Create(Text, InputMode.Unicode, Layout);

        Assert.True(plan.IsSuccess);
        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Unicode, k.Kind));
        Assert.Equal(Text, string.Concat(plan.Keystrokes.Select(k => k.Character.ToString())));
    }

    [Fact]
    public void Unicode_mode_keeps_line_breaks_after_any_character_in_order()
    {
        const string Text = "a\uFF09\nB\n\u4E2D\n";
        var plan = KeystrokePlanner.Create(Text, InputMode.Unicode, Layout);

        Assert.Equal(
            [KeystrokeKind.Unicode, KeystrokeKind.Unicode, KeystrokeKind.Key, KeystrokeKind.Unicode, KeystrokeKind.Key, KeystrokeKind.Unicode, KeystrokeKind.Key],
            plan.Keystrokes.Select(k => k.Kind));
        Assert.Equal(Text, string.Concat(plan.Keystrokes.Select(k => k.Character.ToString())));
    }

    [Fact]
    public void Supplementary_characters_become_one_unicode_keystroke()
    {
        var emoji = char.ConvertFromUtf32(0x1F600);
        var plan = KeystrokePlanner.Create(emoji, InputMode.Unicode, Layout);

        var keystroke = Assert.Single(plan.Keystrokes);
        Assert.Equal(KeystrokeKind.Unicode, keystroke.Kind);
        Assert.Equal(0x1F600, keystroke.Character.Value);
    }

    [Fact]
    public void Keyboard_mode_presses_keys_with_shift_only_where_needed()
    {
        var plan = KeystrokePlanner.Create("aB(", InputMode.Keyboard, Layout);

        Assert.True(plan.IsSuccess);
        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Key, k.Kind));
        Assert.Equal(
            [KeyModifiers.None, KeyModifiers.Shift, KeyModifiers.Shift],
            plan.Keystrokes.Select(k => k.Chord.Modifiers));
    }

    [Fact]
    public void Keyboard_mode_rejects_unmappable_text_listing_each_character_once()
    {
        var euro = (char)0x20AC; // AltGr on many layouts: never typed as a key.
        var plan = KeystrokePlanner.Create($"a\u4E2D\u00E9\u4E2D{euro}", InputMode.Keyboard, Layout);

        Assert.False(plan.IsSuccess);
        Assert.Empty(plan.Keystrokes);
        Assert.Equal([new Rune('\u4E2D'), new Rune('\u00E9'), new Rune(euro)], plan.UnsupportedCharacters);
    }

    [Fact]
    public void Keyboard_mode_accepts_mappable_text()
    {
        var plan = KeystrokePlanner.Create("SELECT *\nFROM t;", InputMode.Keyboard, Layout);

        Assert.True(plan.IsSuccess);
        Assert.Equal(16, plan.Keystrokes.Count);
    }
}
