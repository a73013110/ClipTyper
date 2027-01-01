namespace ClipTyper.Core.Typing;

public enum TypingOutcome
{
    Completed,

    /// <summary>Stopped on request (Esc, the hotkey again, the Stop button or the caller's token).</summary>
    Cancelled,

    /// <summary>Stopped because the user pressed a key or clicked a mouse button while typing. A click may take the focus away too.</summary>
    InterruptedByInput,

    /// <summary>
    /// Stopped because the target lost the focus. Whether it still took the last character is unknown: input waits in the
    /// target's queue, and is dropped there when the focus goes before the target gets to it.
    /// </summary>
    FocusChanged,

    /// <summary>Windows refused the injected input, typically because the target runs elevated.</summary>
    InputBlocked,

    /// <summary>Keys were still held down when the release timeout expired.</summary>
    KeysStillHeld,

    // Rejections: nothing was typed.
    Busy,
    EmptyText,
    TooLong,
    NoTargetWindow,
    TargetIsSelf,
    UnsupportedCharacters,
}

/// <param name="Outcome">How the session ended.</param>
/// <param name="Typed">Number of characters typed, including those of earlier sessions when the job was resumed.</param>
/// <param name="Total">Number of characters of the whole text.</param>
/// <param name="Detail">Extra information for the user (offending characters, text length, ...).</param>
/// <param name="Unfinished">The rest of a text that was typed only in part; <see langword="null"/> when there is nothing to resume.</param>
public readonly record struct TypingResult(
    TypingOutcome Outcome, int Typed = 0, int Total = 0, string? Detail = null, TypingJob? Unfinished = null)
{
    public bool IsCompleted => Outcome == TypingOutcome.Completed;
}

public enum TypingPhase
{
    /// <summary>Waiting for the keys still held (usually the hotkey) to be released.</summary>
    WaitingForKeyRelease,
    Typing,
}

/// <param name="TimeLeft">Roughly how long the rest takes; <see langword="null"/> before typing starts.</param>
public readonly record struct TypingProgress(TypingPhase Phase, int Typed, int Total, TimeSpan? TimeLeft = null, string? TargetTitle = null);
