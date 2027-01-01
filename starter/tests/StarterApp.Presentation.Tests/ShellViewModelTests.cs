using DesktopKit.Core.Input;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using StarterApp.Presentation.ViewModels;

namespace StarterApp.Presentation.Tests;

public sealed class ShellViewModelTests
{
    [Fact]
    public void The_hotkey_brings_the_window_forward_also_after_it_was_changed()
    {
        var app = new TestApp();
        var shown = 0;
        app.Window.ShowRequested += (_, _) => shown++;
        var home = new HomeViewModel(app.Settings, app.Status);
        var shell = new ShellViewModel(
            new PageNavigator(new PageViewModel[] { home }), app.Status, app.Hotkeys, app.Window, app.Settings, app.Info);
        shell.Start();
        app.GlobalHotkeys.Press(app.Settings.Current.ShowHotkey);
        Assert.Equal(1, shown);

        var hotkey = Hotkey.Parse("Ctrl+Shift+F9");
        app.Settings.Update(s => s with { ShowHotkey = hotkey });
        app.GlobalHotkeys.Press(hotkey);
        Assert.Equal(2, shown);
        Assert.Equal(["Ctrl", "Shift", "F9"], shell.HotkeyKeys);
        Assert.Equal("StarterApp\n按 Ctrl+Shift+F9 叫出視窗", shell.TrayToolTip.ReplaceLineEndings("\n"));
    }
}
