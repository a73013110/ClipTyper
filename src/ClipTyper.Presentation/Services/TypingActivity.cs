namespace ClipTyper.Presentation.Services;

public enum TypingStage
{
    /// <summary>Nothing has been typed since the app started.</summary>
    Idle,
    Countdown,
    WaitingForKeyRelease,
    Typing,
    Completed,

    /// <summary>Interrupted, cancelled, or never begun; the message says why.</summary>
    Stopped,
}

/// <summary>What to tell the user, in parts that can each stand on a line of its own, so none ends with a full stop.</summary>
/// <param name="Headline">What happens or happened, in one short line.</param>
/// <param name="Figures">How far typing is, or got.</param>
/// <param name="Hint">What the user can or should do now.</param>
public sealed record TypingMessage(string Headline, string? Figures = null, string? Hint = null)
{
    /// <summary>All of it in one line, as sentences.</summary>
    public override string ToString() =>
        string.Concat(new[] { Headline, Figures, Hint }.OfType<string>().Select(part => part[^1] is '.' or '。' ? part : part + "。"));
}

/// <summary>What the typing operation is doing, or how the last one ended, ready to show.</summary>
/// <remarks>Not a record: the same failure twice in a row is news both times, so every report must differ from the last.</remarks>
public sealed class TypingActivity(TypingStage stage, TypingMessage message, int typed = 0, int total = 0)
{
    public static TypingActivity None { get; } = new(TypingStage.Idle, new TypingMessage(string.Empty));

    public TypingStage Stage { get; } = stage;

    public TypingMessage Message { get; } = message ?? throw new ArgumentNullException(nameof(message));

    /// <summary>How much of the text is typed, from 0 to 1.</summary>
    public double Progress { get; } = total == 0 ? 0 : (double)typed / total;

    public bool IsRunning => Stage is TypingStage.Countdown or TypingStage.WaitingForKeyRelease or TypingStage.Typing;

    public bool IsFinished => Stage is TypingStage.Completed or TypingStage.Stopped;
}
