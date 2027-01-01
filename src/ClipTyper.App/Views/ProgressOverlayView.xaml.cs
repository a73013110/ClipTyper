using ClipTyper.Presentation.Services;
using ClipTyper.Presentation.ViewModels;
using DesktopKit.Presentation.Resources;
using Microsoft.UI.Xaml;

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

    // How each stage looks, for the bindings: the look is the view's, the stage the view model's.
    public static Visibility IsWorking(TypingStage stage) => Shown(stage is not (TypingStage.Completed or TypingStage.Stopped));

    public static Visibility IsDone(TypingStage stage) => Shown(stage is TypingStage.Completed);

    public static Visibility IsStopped(TypingStage stage) => Shown(stage is TypingStage.Stopped);

    public static string Glyph(TypingStage stage) => stage switch
    {
        TypingStage.Completed => Glyphs.Completed,
        TypingStage.Stopped => Glyphs.Info,
        _ => Glyphs.Keyboard,
    };

    /// <summary>Progress once there is some; while typing, from the first character on.</summary>
    public static Visibility HasProgress(TypingActivity activity) =>
        Shown(activity is not null && (activity.Progress > 0 || activity.Stage is TypingStage.Typing));

    private static Visibility Shown(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
}
