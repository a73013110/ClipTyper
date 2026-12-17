using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;

namespace ClipTyper.Presentation.Services;

/// <summary>User-facing text for typing progress and results.</summary>
public static class TypingMessages
{
    public static string Describe(TypingResult result)
    {
        var count = Strings.Outcome_TypedCount.Format(result.Typed, result.Total);
        return result.Outcome switch
        {
            TypingOutcome.Completed => Strings.Outcome_Completed.Format(result.Total),
            TypingOutcome.Cancelled => Strings.Outcome_Cancelled.Format(result.Total == 0 ? string.Empty : count),
            TypingOutcome.InterruptedByInput => Strings.Outcome_InterruptedByInput.Format(count),
            TypingOutcome.FocusChanged => Strings.Outcome_FocusChanged.Format(count),
            TypingOutcome.InputBlocked => Strings.Outcome_InputBlocked.Format(count),
            TypingOutcome.KeysStillHeld => Strings.Outcome_KeysStillHeld,
            TypingOutcome.Busy => Strings.Outcome_Busy,
            TypingOutcome.EmptyText => Strings.Outcome_EmptyText,
            TypingOutcome.TooLong => Strings.Outcome_TooLong.Format(result.Detail),
            TypingOutcome.NoTargetWindow => Strings.Outcome_NoTargetWindow,
            TypingOutcome.TargetIsSelf => Strings.Outcome_TargetIsSelf,
            TypingOutcome.UnsupportedCharacters => Strings.Outcome_UnsupportedCharacters.Format(result.Detail),
            _ => result.Outcome.ToString(),
        };
    }

    public static string Describe(TypingProgress progress) => progress.Phase switch
    {
        TypingPhase.WaitingForKeyRelease => Strings.Status_WaitingForKeyRelease,
        _ => Strings.Status_Typing.Format(progress.TargetTitle, progress.Typed, progress.Total),
    };
}
