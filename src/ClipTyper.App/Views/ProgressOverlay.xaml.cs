using ClipTyper.Presentation.ViewModels;
using DesktopKit.UI.Controls;

namespace ClipTyper.App.Views;

/// <summary>Floats above other windows while the app types. All behavior lives in <see cref="ProgressOverlayViewModel"/>.</summary>
public partial class ProgressOverlay : OverlayWindow
{
    public ProgressOverlay(ProgressOverlayViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
    }
}
