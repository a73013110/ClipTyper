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

/// <param name="Headline">What happens or happened, in one short line.</param>
/// <param name="Detail">Figures, or what the user can do next.</param>
public sealed record TypingMessage(string Headline, string? Detail = null)
{
    public bool HasDetail => Detail is not null;

    /// <summary>Both parts on one line. A full stop in Chinese has its space built in.</summary>
    public override string ToString() => Detail is null ? Headline : Headline.EndsWith('。') ? Headline + Detail : $"{Headline} {Detail}";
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
