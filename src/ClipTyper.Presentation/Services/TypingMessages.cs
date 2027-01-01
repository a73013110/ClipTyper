using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;

namespace ClipTyper.Presentation.Services;

/// <summary>User-facing text for typing progress and results.</summary>
public static class TypingMessages
{
    public static TypingMessage Describe(TypingResult result) => result.Outcome switch
    {
        TypingOutcome.Completed => new(Strings.Outcome_Completed.Format(result.Total)),
        TypingOutcome.Cancelled => Stopped(result, Strings.Outcome_Cancelled),
        TypingOutcome.InterruptedByInput => Stopped(result, Strings.Outcome_InterruptedByInput),
        TypingOutcome.FocusChanged => Stopped(result, Strings.Outcome_FocusChanged),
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

    /// <summary>A stop, with how far typing got when it had begun.</summary>
    private static TypingMessage Stopped(TypingResult result, string headline, string? hint = null)
    {
        var count = result.Typed > 0 ? Strings.Outcome_TypedCount.Format(result.Typed, result.Total) : null;
        return new(headline, count is null || hint is null ? count ?? hint : $"{count} {hint}");
    }
}
