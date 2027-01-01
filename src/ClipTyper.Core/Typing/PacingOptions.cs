using ClipTyper.Core.Input;

namespace ClipTyper.Core.Typing;

/// <summary>
/// Timing of the injected input. Remote Desktop and busy editors drop or reorder keys that arrive too fast,
/// so typing is paced per character, with a longer pause after Enter and after every chunk.
/// </summary>
public sealed record PacingOptions
{
    public const int MaxDelayMs = 2_000;
    public const int MaxChunkSize = 10_000;

    /// <summary>Wait between two characters.</summary>
    public int CharDelayMs { get; set; } = 15;

    /// <summary>Wait after Enter, so an auto-indenting editor finishes the new line first. Never shorter than <see cref="CharDelayMs"/>.</summary>
    public int NewlineDelayMs { get; set; } = 60;

    /// <summary>Characters per chunk; 0 disables chunking.</summary>
    public int ChunkSize { get; set; } = 64;

    /// <summary>Extra wait after each chunk, letting the remote side catch up.</summary>
    public int ChunkPauseMs { get; set; } = 200;

    /// <summary>Wait after all keys are released and before the first character.</summary>
    public int StartDelayMs { get; set; } = 200;

    /// <summary>How long to wait for the user to release the keys still held (e.g. the hotkey) before giving up.</summary>
    public int KeyReleaseTimeoutMs { get; set; } = 5_000;

    /// <summary>The wait after a keystroke that is not the last one.</summary>
    /// <param name="keystroke">The keystroke just sent.</param>
    /// <param name="typed">How many keystrokes the session has sent, this one included.</param>
    internal int DelayAfter(in Keystroke keystroke, int typed) =>
        (keystroke.IsNewline ? Math.Max(CharDelayMs, NewlineDelayMs) : CharDelayMs)
        + (ChunkSize > 0 && typed % ChunkSize == 0 ? ChunkPauseMs : 0);

    /// <summary>How long a session that types all of <paramref name="keystrokes"/> waits in total.</summary>
    internal TimeSpan DurationOf(IReadOnlyList<Keystroke> keystrokes)
    {
        ArgumentNullException.ThrowIfNull(keystrokes);
        var milliseconds = 0L;
        for (var typed = 1; typed < keystrokes.Count; typed++)
        {
            milliseconds += DelayAfter(keystrokes[typed - 1], typed);
        }

        return TimeSpan.FromMilliseconds(milliseconds);
    }

    public PacingOptions Sanitized()
    {
        var charDelay = Math.Clamp(CharDelayMs, 0, MaxDelayMs);
        return this with
        {
            CharDelayMs = charDelay,
            NewlineDelayMs = Math.Clamp(NewlineDelayMs, charDelay, MaxDelayMs),
            ChunkSize = Math.Clamp(ChunkSize, 0, MaxChunkSize),
            ChunkPauseMs = Math.Clamp(ChunkPauseMs, 0, MaxDelayMs),
            StartDelayMs = Math.Clamp(StartDelayMs, 0, MaxDelayMs),
            KeyReleaseTimeoutMs = Math.Clamp(KeyReleaseTimeoutMs, 500, 60_000),
        };
    }
}
