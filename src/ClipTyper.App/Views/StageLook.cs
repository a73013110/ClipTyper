using ClipTyper.Presentation.Services;
using DesktopKit.Presentation.Resources;
using Microsoft.UI.Xaml;

namespace ClipTyper.App.Views;

/// <summary>How each stage of typing looks, for the bindings of the overlay: the look is the view's, the stage the view model's.</summary>
public static class StageLook
{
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
