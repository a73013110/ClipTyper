using ClipTyper.Presentation.Services;
using DesktopKit.Presentation.Resources;
using DesktopKit.UI.Controls;
using Microsoft.UI.Xaml;

namespace ClipTyper.App.Views;

/// <summary>How each stage of typing looks, for the bindings of the overlay and the main window: the look is the view's, the stage the view model's.</summary>
public static class StageLook
{
    /// <summary>The badge of the overlay, which shows only while there is something to tell.</summary>
    public static Tone BadgeTone(TypingStage stage) => stage switch
    {
        TypingStage.Completed => Tone.Success,
        TypingStage.Stopped => Tone.Critical,
        _ => Tone.Accent,
    };

    public static string BadgeGlyph(TypingStage stage) => stage switch
    {
        TypingStage.Countdown => Glyphs.Timer,
        TypingStage.Completed => Glyphs.Completed,
        TypingStage.Stopped => Glyphs.Pause,
        _ => Glyphs.Keyboard,
    };

    /// <summary>The dot before the main window's status line: lit while typing runs, then in the color of how it ended.</summary>
    public static Tone StatusTone(bool isBusy, TypingStage stage) =>
        isBusy ? Tone.Accent
        : stage is TypingStage.Idle ? Tone.Neutral
        : BadgeTone(stage);

    /// <summary>Progress once there is some; while typing, from the first character on.</summary>
    public static Visibility HasProgress(TypingActivity activity) =>
        activity is not null && (activity.Progress > 0 || activity.Stage is TypingStage.Typing) ? Visibility.Visible : Visibility.Collapsed;
}
