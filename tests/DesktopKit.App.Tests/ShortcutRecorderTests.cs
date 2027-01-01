using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.App.Controls;
using DesktopKit.Core.Input;
using DesktopKit.Testing.Wpf;

namespace DesktopKit.App.Tests;

public sealed class ShortcutRecorderTests
{
    [Fact]
    public void Screen_readers_hear_the_shortcut_and_can_start_recording() => WpfThread.Run(() =>
    {
        var recorder = new ShortcutRecorder { Keys = ["Ctrl", "Shift", "V"] };
        var window = Show(recorder);
        var peer = UIElementAutomationPeer.CreatePeerForElement(recorder);

        var value = (IValueProvider)peer.GetPattern(PatternInterface.Value);
        Assert.Equal("Ctrl+Shift+V", value.Value);
        Assert.True(value.IsReadOnly);

        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
        WpfThread.Settle();
        Assert.True(recorder.IsRecording);
        window.Close();
    });

    [Fact]
    public void Passes_on_the_main_key_and_ends_when_told_to() => WpfThread.Run(() =>
    {
        KeyCombination? recorded = null;
        var recorder = new ShortcutRecorder { Command = new RelayCommand<KeyCombination>(keys => recorded = keys) };
        var window = Show(recorder);
        _ = recorder.Focus();
        Assert.True(recorder.IsRecording);

        Press(recorder, Key.LeftCtrl);
        Assert.Null(recorded);

        Press(recorder, Key.F9);
        Assert.Equal((ushort)0x78, recorded?.VirtualKey);

        Press(recorder, Key.Escape);
        Assert.False(recorder.IsRecording);
        window.Close();
    });

    private static Window Show(ShortcutRecorder recorder)
    {
        var window = new Window { Content = recorder, Left = -10_000, ShowInTaskbar = false };
        window.Show();
        _ = window.Activate();
        return window;
    }

    private static void Press(UIElement element, Key key) => element.RaiseEvent(
        new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(element)!, timestamp: 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
}
