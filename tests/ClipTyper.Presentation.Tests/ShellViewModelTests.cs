using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.Testing;

namespace ClipTyper.Presentation.Tests;

public sealed class ShellViewModelTests
{
    private static (TestApp App, ShellViewModel Shell) Create()
    {
        var app = new TestApp(TestApp.NoStartDelay);
        app.Hotkeys.Start();
        var editor = new EditorViewModel(app.Typing);
        return (app, new ShellViewModel(
            new PageNavigator([editor]), editor, app.Typing, app.Status, app.Settings, app.Hotkeys));
    }

    [Fact]
    public void The_hint_and_the_tool_tip_follow_the_hotkey()
    {
        var (app, shell) = Create();
        var changed = new List<string?>();
        shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _ = app.Settings.Update(s => s with { Hotkey = Hotkey.Parse("Ctrl+Alt+F8") });

        Assert.Equal(["Ctrl", "Alt", "F8"], shell.HotkeyKeys);
        Assert.Equal(Strings.Tray_ToolTip.Format("Ctrl+Alt+F8"), shell.TrayToolTip);
        Assert.Contains(nameof(ShellViewModel.HotkeyKeys), changed);
        Assert.Contains(nameof(ShellViewModel.TrayToolTip), changed);
    }

    [Fact]
    public void The_tool_tip_offers_to_resume_only_while_that_works() => UiContext.Run(async () =>
    {
        var (app, shell) = Create();
        var resume = Strings.Tray_ToolTipResume.Format(app.Settings.Current.ResumeHotkey);
        Assert.DoesNotContain(resume, shell.TrayToolTip);

        app.Clipboard.Text = "abcd";
        app.InterruptAfter(1);
        await app.Typing.ToggleClipboardTypingAsync();
        Assert.EndsWith(resume, shell.TrayToolTip);

        app.Typing.DiscardUnfinished();
        Assert.DoesNotContain(resume, shell.TrayToolTip);
    });
}
