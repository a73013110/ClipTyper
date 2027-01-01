using ClipTyper.Presentation.ViewModels;

namespace ClipTyper.App.Views;

public sealed partial class EditorView
{
    public EditorView(EditorViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
    }

    public EditorViewModel ViewModel { get; }
}
