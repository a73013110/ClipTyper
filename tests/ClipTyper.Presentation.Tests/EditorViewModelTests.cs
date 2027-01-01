using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.Presentation.Resources;

namespace ClipTyper.Presentation.Tests;

public sealed class EditorViewModelTests
{
    [Fact]
    public async Task Loading_the_clipboard_fills_the_editor()
    {
        var app = new TestApp { Clipboard = { Text = "a\nb" } };
        var viewModel = new EditorViewModel(app.Typing);

        await viewModel.LoadClipboardCommand.ExecuteAsync(null);

        Assert.Equal("a\nb", viewModel.Text);
        Assert.Equal(Strings.Editor_Summary.Format(3, 2), viewModel.Summary);
    }

    [Fact]
    public void An_empty_editor_shows_no_summary()
    {
        var viewModel = new EditorViewModel(new TestApp().Typing) { Text = "abc" };

        viewModel.Text = string.Empty;

        Assert.Empty(viewModel.Summary);
    }

    [Fact]
    public void Nothing_new_can_start_while_typing_runs()
    {
        var app = new TestApp();
        var viewModel = new EditorViewModel(app.Typing) { Text = "abc" };

        _ = app.Typing.TypeAfterCountdownAsync(viewModel.Text);

        Assert.False(viewModel.SendCommand.CanExecute(null));
        Assert.False(viewModel.LoadClipboardCommand.CanExecute(null));

        app.Typing.Stop();
    }
}
