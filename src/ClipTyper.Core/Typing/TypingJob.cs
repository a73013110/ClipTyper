using System.Text;

namespace ClipTyper.Core.Typing;

/// <summary>
/// A normalised text and how much of it has been typed. An interrupted session hands back the rest as a job, which
/// <see cref="TypingCoordinator.ResumeAsync"/> continues.
/// </summary>
/// <remarks>
/// It holds characters rather than keystrokes, so a job can be resumed with another input mode, pacing or keyboard
/// layout. It always is the text as it was normalised at the start, because a position only makes sense within it.
/// One character is one <see cref="Rune"/>, which the planner turns into exactly one keystroke.
/// </remarks>
public sealed record TypingJob
{
    private readonly string _wholeText;
    private readonly int _offset;

    private TypingJob(string wholeText, int offset, int typed, int total)
    {
        _wholeText = wholeText;
        _offset = offset;
        Text = wholeText[offset..];
        Typed = typed;
        Total = total;
    }

    /// <summary>What is left to type.</summary>
    public string Text { get; }

    /// <summary>Characters typed so far.</summary>
    public int Typed { get; }

    /// <summary>Characters of the whole text.</summary>
    public int Total { get; }

    /// <summary>Characters left to type.</summary>
    public int Left => Total - Typed;

    /// <summary>The end of what has been typed, at most <paramref name="maxLength"/> UTF-16 code units, to recognise the place by.</summary>
    public string GetTypedTail(int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);
        var start = Math.Max(0, _offset - maxLength);
        if (start > 0 && start < _offset && char.IsLowSurrogate(_wholeText[start]))
        {
            start++; // Not half a character.
        }

        return _wholeText[start.._offset];
    }

    /// <param name="text">Text from <see cref="Core.Text.TextNormalizer"/>.</param>
    internal static TypingJob Create(string text)
    {
        var total = 0;
        foreach (var _ in text.EnumerateRunes())
        {
            total++;
        }

        return new TypingJob(text, 0, 0, total);
    }

    /// <summary>The job after typing the next <paramref name="count"/> characters.</summary>
    internal TypingJob Advance(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Left);
        if (count == 0)
        {
            return this;
        }

        var offset = 0;
        for (var i = 0; i < count; i++)
        {
            // An unpaired surrogate is one code unit long and typed as U+FFFD, like EnumerateRunes reads it.
            _ = Rune.DecodeFromUtf16(Text.AsSpan(offset), out _, out var length);
            offset += length;
        }

        return new TypingJob(_wholeText, _offset + offset, Typed + count, Total);
    }
}
