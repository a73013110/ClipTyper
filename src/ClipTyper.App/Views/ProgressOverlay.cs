using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.UI.Controls;

namespace ClipTyper.App.Views;

/// <summary>
/// Shows how typing goes in the bottom-right corner while another program has the focus, and after an interruption how to
/// go on. It comes and goes with <see cref="ProgressOverlayViewModel.IsOpen"/>.
/// </summary>
public sealed partial class ProgressOverlay : OverlayWindow
{
    public ProgressOverlay(ProgressOverlayViewModel viewModel)
        : this(new ProgressOverlayView(viewModel))
    {
    }

    private ProgressOverlay(ProgressOverlayView view)
        : base(view, view.Card) => Title = Strings.Overlay_Title;
}
