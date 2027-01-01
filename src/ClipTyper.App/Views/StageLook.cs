using ClipTyper.Presentation.Services;
using DesktopKit.Presentation.Resources;
using DesktopKit.UI.Controls;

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

    /// <summary>On the overlay: how far typing is, or got before it stopped. What is done needs none.</summary>
    public static bool ShowsProgress(TypingActivity activity) =>
        activity is { Stage: TypingStage.Typing } or { Stage: TypingStage.Stopped, Progress: > 0 };
}
