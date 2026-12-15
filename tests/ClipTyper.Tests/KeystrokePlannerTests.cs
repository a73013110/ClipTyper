using System.Text;
using ClipTyper.Core.Input;

namespace ClipTyper.Tests;

public class KeystrokePlannerTests
{
    private static readonly FakeUsLayout Layout = new();

    [Fact]
    public void Ascii_is_typed_with_keys_and_shift_only_where_needed()
    {
        var plan = KeystrokePlanner.Create("aB(", InputMode.Auto, Layout);

        Assert.True(plan.IsSuccess);
        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Key, k.Kind));
        Assert.Equal(
            [KeyModifiers.None, KeyModifiers.Shift, KeyModifiers.Shift],
            plan.Keystrokes.Select(k => k.Chord.Modifiers));
    }

    [Fact]
    public void Enter_and_tab_use_their_fixed_keys()
    {
        var plan = KeystrokePlanner.Create("\n\t", InputMode.UnicodeOnly, Layout);

        Assert.Equal([KeyChord.Enter, KeyChord.Tab], plan.Keystrokes.Select(k => k.Chord));
        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Key, k.Kind));
        Assert.True(plan.Keystrokes[0].IsNewline);
    }

    [Fact]
    public void Characters_missing_from_the_layout_fall_back_to_unicode()
    {
        var plan = KeystrokePlanner.Create("é中", InputMode.Auto, Layout);

        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Unicode, k.Kind));
        Assert.Equal("é中", string.Concat(plan.Keystrokes.Select(k => k.Character.ToString())));
    }

    [Fact]
    public void AltGr_chords_are_never_typed_as_keys()
    {
        var euro = ((char)0x20AC).ToString();
        var plan = KeystrokePlanner.Create(euro, InputMode.Auto, Layout);

        Assert.Equal(KeystrokeKind.Unicode, Assert.Single(plan.Keystrokes).Kind);
    }

    [Fact]
    public void Supplementary_characters_become_one_unicode_keystroke()
    {
        var emoji = char.ConvertFromUtf32(0x1F600);
        var plan = KeystrokePlanner.Create(emoji, InputMode.Auto, Layout);

        var keystroke = Assert.Single(plan.Keystrokes);
        Assert.Equal(KeystrokeKind.Unicode, keystroke.Kind);
        Assert.Equal(0x1F600, keystroke.Character.Value);
    }

    [Fact]
    public void Unicode_only_mode_does_not_use_the_layout()
    {
        var plan = KeystrokePlanner.Create("ab", InputMode.UnicodeOnly, Layout);

        Assert.All(plan.Keystrokes, k => Assert.Equal(KeystrokeKind.Unicode, k.Kind));
    }

    [Fact]
    public void Keyboard_only_mode_rejects_unmappable_text_listing_each_character_once()
    {
        var euro = (char)0x20AC;
        var plan = KeystrokePlanner.Create($"a中é中{euro}", InputMode.KeyboardOnly, Layout);

        Assert.False(plan.IsSuccess);
        Assert.Empty(plan.Keystrokes);
        Assert.Equal([new Rune('中'), new Rune('é'), new Rune(euro)], plan.UnsupportedCharacters);
    }

    [Fact]
    public void Keyboard_only_mode_accepts_mappable_text()
    {
        var plan = KeystrokePlanner.Create("SELECT *\nFROM t;", InputMode.KeyboardOnly, Layout);

        Assert.True(plan.IsSuccess);
        Assert.Equal(16, plan.Keystrokes.Count);
    }
}
