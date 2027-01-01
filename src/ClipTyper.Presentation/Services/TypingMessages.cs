using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using DesktopKit.Presentation.Resources;

namespace ClipTyper.Presentation.Services;

/// <summary>User-facing text for typing progress and results.</summary>
public static class TypingMessages
{
    private const int TailLength = 12;

    public static TypingMessage Describe(TypingResult result) => result.Outcome switch
    {
        TypingOutcome.Completed => new(Strings.Outcome_Completed.Format(result.Total)),
        TypingOutcome.Cancelled => Stopped(result, Strings.Outcome_Cancelled),
        TypingOutcome.InterruptedByInput => Stopped(result, Strings.Outcome_InterruptedByInput, CheckLastCharacter(result)),
        TypingOutcome.FocusChanged => Stopped(result, Strings.Outcome_FocusChanged, CheckLastCharacter(result)),
        TypingOutcome.InputBlocked => Stopped(result, Strings.Outcome_InputBlocked, Strings.Outcome_InputBlockedHint),
        TypingOutcome.KeysStillHeld => Stopped(result, Strings.Outcome_KeysStillHeld, Strings.Outcome_KeysStillHeldHint),
        TypingOutcome.Busy => new(Strings.Outcome_Busy),
        TypingOutcome.EmptyText => new(Strings.Outcome_EmptyText),
        TypingOutcome.TooLong => new(Strings.Outcome_TooLong, Strings.Outcome_TooLongHint.Format(result.Detail)),
        TypingOutcome.NoTargetWindow => Stopped(result, Strings.Outcome_NoTargetWindow),
        TypingOutcome.TargetIsSelf => Stopped(result, Strings.Outcome_TargetIsSelf, Strings.Outcome_TargetIsSelfHint),
        TypingOutcome.UnsupportedCharacters =>
            Stopped(result, Strings.Outcome_UnsupportedCharacters, Strings.Outcome_UnsupportedCharactersHint.Format(result.Detail)),
        _ => new(result.Outcome.ToString()),
    };

    public static TypingMessage Describe(TypingProgress progress) => progress.Phase switch
    {
        TypingPhase.WaitingForKeyRelease => new(Strings.Status_WaitingForKeyRelease),
        _ => new(
            Strings.Status_Typing.Format(progress.TargetTitle),
            Strings.Status_TypingDetail.Format(progress.Typed, progress.Total, DescribeTime(progress.TimeLeft ?? TimeSpan.Zero))),
    };

    /// <summary>A duration in its two largest units, rounded up to a whole second.</summary>
    internal static string DescribeTime(TimeSpan time)
    {
        var rounded = TimeSpan.FromSeconds(Math.Max(1, Math.Ceiling(time.TotalSeconds)));
        return rounded.TotalHours >= 1 ? Strings.Duration_Hours.Format((int)rounded.TotalHours, rounded.Minutes)
            : rounded.TotalMinutes >= 1 ? Strings.Duration_Minutes.Format(rounded.Minutes, rounded.Seconds)
            : Strings.Duration_Seconds.Format(rounded.Seconds);
    }

    /// <summary>
    /// Where typing stopped, when the target lost the focus or a click may have taken it away: see <see cref="TypingOutcome.FocusChanged"/>.
    /// </summary>
    private static string? CheckLastCharacter(TypingResult result) =>
        result.Unfinished is { Typed: > 0 } job ? Strings.Outcome_CheckLastCharacterHint.Format(MakeVisible(job.GetTypedTail(TailLength))) : null;

    /// <summary>Shows line breaks and tabs, and a space at the end, which is the character to look for.</summary>
    private static string MakeVisible(string tail)
    {
        var visible = tail.Replace('\n', '↵').Replace('\t', '→');
        return visible.EndsWith(' ') ? $"{visible[..^1]}␣" : visible;
    }

    /// <summary>A stop, with how far typing got when it had begun.</summary>
    private static TypingMessage Stopped(TypingResult result, string headline, string? hint = null)
    {
        var count = result.Typed > 0 ? Strings.Outcome_TypedCount.Format(result.Typed, result.Total) : null;
        return new(headline, count is null || hint is null ? count ?? hint : $"{count} {hint}");
    }
}
