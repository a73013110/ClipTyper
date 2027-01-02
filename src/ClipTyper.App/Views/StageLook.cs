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

    /// <summary>Such as 24%. Rounded down, so that it says 100 only once everything is typed.</summary>
    public static string Percent(TypingActivity activity) => $"{Math.Floor(activity.Progress * 100)}%";

    public static Visibility ShowsHint(TypingActivity activity) => Show.WhenText(activity.Message.Hint);

    /// <summary>On the overlay: how far typing is, or got before it stopped. What is done needs none.</summary>
    public static Visibility ShowsProgress(TypingActivity activity) => HasBar(activity) ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>On the overlay: the figures, when there is no bar to stand under.</summary>
    public static Visibility ShowsFiguresAlone(TypingActivity activity) =>
        HasBar(activity) ? Visibility.Collapsed : Show.WhenText(activity.Message.Figures);

    private static bool HasBar(TypingActivity activity) =>
        activity is { Stage: TypingStage.Typing } or { Stage: TypingStage.Stopped, Progress: > 0 };
}
