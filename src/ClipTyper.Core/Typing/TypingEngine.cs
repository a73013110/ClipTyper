using ClipTyper.Core.Input;

namespace ClipTyper.Core.Typing;

/// <summary>The paced typing loop. Synchronous by design: it runs on a dedicated thread.</summary>
public static class TypingEngine
{
    /// <summary>Progress is reported every this many characters (and at the end) to keep the UI thread idle.</summary>
    internal const int ProgressInterval = 8;

    /// <summary>Types the keystrokes until done, stopped, focus moves away or input is refused.</summary>
    /// <returns>How many keystrokes were typed. When fewer than all, <see cref="StopSignal.Reason"/> says why.</returns>
    public static int Run(
        IReadOnlyList<Keystroke> keystrokes,
        PacingOptions pacing,
        IKeySender sender,
        IPacer pacer,
        Func<bool> isTargetFocused,
        StopSignal stop,
        IProgress<int>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(keystrokes);
        ArgumentNullException.ThrowIfNull(pacing);
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(pacer);
        ArgumentNullException.ThrowIfNull(isTargetFocused);
        ArgumentNullException.ThrowIfNull(stop);

        var total = keystrokes.Count;
        var newlineDelay = Math.Max(pacing.CharDelayMs, pacing.NewlineDelayMs);
        var inChunk = 0;

        for (var i = 0; i < total; i++)
        {
            if (stop.IsStopRequested)
            {
                return i;
            }

            if (!isTargetFocused())
            {
                stop.Request(TypingOutcome.FocusChanged);
                return i;
            }

            var keystroke = keystrokes[i];
            if (!sender.Send(keystroke))
            {
                stop.Request(TypingOutcome.InputBlocked);
                return i;
            }

            var typed = i + 1;
            if (typed == total)
            {
                progress?.Report(typed);
                return typed;
            }

            if (typed % ProgressInterval == 0)
            {
                progress?.Report(typed);
            }

            var delay = keystroke.IsNewline ? newlineDelay : pacing.CharDelayMs;
            if (pacing.ChunkSize > 0 && ++inChunk == pacing.ChunkSize)
            {
                inChunk = 0;
                delay += pacing.ChunkPauseMs;
            }

            if (!pacer.Wait(delay))
            {
                return typed;
            }
        }

        return total;
    }
}
