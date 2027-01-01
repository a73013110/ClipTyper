using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.App.Controls;
using DesktopKit.Core.Input;
using DesktopKit.Testing.Avalonia;

namespace DesktopKit.App.Tests;

public sealed class ShortcutRecorderTests
{
    [Fact]
    public void Screen_readers_hear_the_shortcut_and_can_start_recording() => UiThread.Run(() =>
    {
        var recorder = new ShortcutRecorder { Keys = ["Ctrl", "Shift", "V"] };
        var window = Show(recorder);
        var peer = ControlAutomationPeer.CreatePeerForElement(recorder);

        var value = peer.GetProvider<IValueProvider>()!;
        Assert.Equal("Ctrl+Shift+V", value.Value);
        Assert.True(value.IsReadOnly);

        peer.GetProvider<IInvokeProvider>()!.Invoke();
        UiThread.Settle();
        Assert.True(recorder.IsRecording);
        window.Close();
    });

    [Fact]
    public void Passes_on_the_main_key_and_ends_when_told_to() => UiThread.Run(() =>
    {
        KeyCombination? recorded = null;
        var recorder = new ShortcutRecorder { Command = new RelayCommand<KeyCombination>(keys => recorded = keys) };
        var window = Show(recorder);
        Assert.True(recorder.Focus());
        Assert.True(recorder.IsRecording);

        window.KeyPress(Key.LeftCtrl, RawInputModifiers.Control, PhysicalKey.ControlLeft, null);
        Assert.Null(recorded);

        window.KeyPress(Key.F9, RawInputModifiers.Control, PhysicalKey.F9, null);
        Assert.Equal((ushort)0x78, recorded?.VirtualKey);
        Assert.Equal(DesktopKit.Core.Input.KeyModifiers.Control, recorded?.Modifiers);

        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.False(recorder.IsRecording);
        window.Close();
    });

    [Theory]
    [InlineData(Key.A, 0x41)]
    [InlineData(Key.Z, 0x5A)]
    [InlineData(Key.D0, 0x30)]
    [InlineData(Key.D9, 0x39)]
    [InlineData(Key.F1, 0x70)]
    [InlineData(Key.F24, 0x87)]
    [InlineData(Key.Space, 0x20)]
    [InlineData(Key.Insert, 0x2D)]
    [InlineData(Key.Pause, 0x13)]
    [InlineData(Key.OemPlus, 0)]
    public void Knows_the_virtual_keys_a_hotkey_can_have(Key key, int virtualKey) =>
        Assert.Equal(virtualKey, ShortcutRecorder.ToVirtualKey(key));

    private static Window Show(ShortcutRecorder recorder)
    {
        var window = new Window { Content = recorder };
        window.Show();
        UiThread.Settle();
        return window;
    }
}
