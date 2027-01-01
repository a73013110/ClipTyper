using ClipTyper.Windows.Typing;

namespace ClipTyper.Windows.Tests;

public sealed class SwallowedKeysTests
{
    private const uint Ctrl = 0xA2;
    private const uint V = 0x56;

    [Fact]
    public void Nothing_held_is_released_already() => Assert.True(new SwallowedKeys().WaitForReleaseAsync().IsCompleted);

    [Fact]
    public async Task Waits_for_every_key_including_those_pressed_meanwhile()
    {
        var keys = new SwallowedKeys();
        keys.Press(Ctrl);
        var released = keys.WaitForReleaseAsync();
        keys.Press(V);
        keys.Press(V); // Repeats while held.

        Assert.True(keys.Release(Ctrl));
        Assert.False(released.IsCompleted);

        Assert.True(keys.Release(V));
        await released.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void A_key_that_went_down_before_is_left_alone() => Assert.False(new SwallowedKeys().Release(Ctrl));
}
