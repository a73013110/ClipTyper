using ClipTyper.Presentation.ViewModels;

namespace ClipTyper.App.Views;

/// <summary>What the progress overlay shows; <see cref="ProgressOverlay"/> is the window around it.</summary>
public sealed partial class ProgressOverlayView
{
    public ProgressOverlayView(ProgressOverlayViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
    }

    public ProgressOverlayViewModel ViewModel { get; }
}
