using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.Presentation.Tests;

public sealed class HotkeyManagerTests
{
    private static readonly Hotkey F8 = Hotkey.Parse("Ctrl+F8");
    private static readonly Hotkey F9 = Hotkey.Parse("Ctrl+F9");

    [Fact]
    public void A_binding_follows_the_hotkey_it_is_given()
    {
        var app = new SampleApp();
        var presses = 0;
        var binding = app.Hotkeys.Bind(() => presses++);
        Assert.Empty(app.GlobalHotkeys.Active);

        binding.Hotkey = F8;
        app.GlobalHotkeys.Press(F8);
        binding.Hotkey = F9;
        app.GlobalHotkeys.Press(F8);
        app.GlobalHotkeys.Press(F9);

        Assert.Equal(2, presses);
        Assert.Equal([F9], app.GlobalHotkeys.Active);

        binding.Hotkey = null;
        Assert.Empty(app.GlobalHotkeys.Active);
    }

    [Fact]
    public void The_same_hotkey_again_is_not_registered_again()
    {
        var app = new SampleApp();
        var binding = app.Hotkeys.Bind(() => { });

        binding.Hotkey = F8;
        binding.Hotkey = F8;

        Assert.Single(app.GlobalHotkeys.Registrations);
    }

    [Fact]
    public void A_hotkey_held_by_another_program_is_reported_once()
    {
        var app = new SampleApp();
        app.GlobalHotkeys.Taken.Add(F8);
        var binding = app.Hotkeys.Bind(() => { });

        binding.Hotkey = F8;
        binding.Hotkey = F8;

        Assert.Null(binding.Registered);
        Assert.Single(app.GlobalHotkeys.Registrations);
        Assert.Equal(KitStrings.Status_HotkeyUnavailable.Format(F8), app.Status.Message);
    }

    [Fact]
    public void All_are_released_while_suspended_and_registered_again_after()
    {
        var app = new SampleApp();
        var binding = app.Hotkeys.Bind(() => { });
        binding.Hotkey = F8;
        var registered = new List<Hotkey?>();
        binding.RegisteredChanged += (_, _) => registered.Add(binding.Registered);

        var outer = app.Hotkeys.Suspend();
        var inner = app.Hotkeys.Suspend();
        Assert.Empty(app.GlobalHotkeys.Active);

        inner.Dispose();
        Assert.Empty(app.GlobalHotkeys.Active);

        binding.Hotkey = F9; // Recorded meanwhile.
        outer.Dispose();
        outer.Dispose(); // A second dispose is harmless.
        Assert.Equal([F9], app.GlobalHotkeys.Active);
        Assert.Equal([null, F9], registered);
    }
}
