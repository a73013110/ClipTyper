using System.ComponentModel;
using ClipTyper.Core.Text;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>The editor page: text to type, filled from the clipboard or by hand, and sent after a countdown.</summary>
public sealed partial class EditorViewModel : PageViewModel
{
    private readonly TypingService _typing;

    public EditorViewModel(TypingService typing)
    {
        _typing = typing ?? throw new ArgumentNullException(nameof(typing));
        _typing.PropertyChanged += OnTypingPropertyChanged;
    }

    public override string Id => "Editor";

    public override string Title => Strings.Editor_Title;

    public override string Icon => Glyphs.Edit;

    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>Character and line count of the text, e.g. "1,234 個字元 · 56 行"; empty when there is no text.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = string.Empty;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task LoadClipboardAsync()
    {
        if (await _typing.ReadClipboardAsync() is { } text)
        {
            Text = text;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private Task SendAsync() => _typing.TypeAfterCountdownAsync(Text);

    private bool CanStart() => !_typing.IsBusy;

    partial void OnTextChanged(string value) =>
        Summary = value.Length == 0
            ? string.Empty
            : Strings.Editor_Summary.Format(TextSize.Characters(value), TextSize.Lines(value));

    private void OnTypingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TypingService.IsBusy))
        {
            LoadClipboardCommand.NotifyCanExecuteChanged();
            SendCommand.NotifyCanExecuteChanged();
        }
    }
}
