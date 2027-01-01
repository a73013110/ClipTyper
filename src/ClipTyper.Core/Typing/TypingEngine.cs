using ClipTyper.Core.Input;

namespace ClipTyper.Core.Typing;

/// <param name="Typed">Keystrokes sent so far.</param>
/// <param name="TimeLeft">The waits still ahead: how long the rest takes, give or take the time the system needs to accept input.</param>
public readonly record struct TypingEngineProgress(int Typed, TimeSpan TimeLeft);

/// <summary>The paced typing loop. Synchronous by design: it runs on a dedicated thread.</summary>
public static class TypingEngine
{
    /// <summary>
    /// Progress is reported at the start, at the end, and after every 100 ms of waiting: often enough to look live at any
    /// pace, without keeping the UI thread busy.
    /// </summary>
    internal static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>Also reported every this many keystrokes, for a pace with (almost) no waits.</summary>
    internal const int ProgressKeystrokes = 64;

    /// <summary>Types the keystrokes until done, stopped, focus moves away or input is refused.</summary>
    /// <returns>How many keystrokes were typed. When fewer than all, <see cref="StopSignal.Reason"/> says why.</returns>
    public static int Run(
        IReadOnlyList<Keystroke> keystrokes,
        PacingOptions pacing,
        IKeySender sender,
        IPacer pacer,
        Func<bool> isTargetFocused,
        StopSignal stop,
        IProgress<TypingEngineProgress>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(keystrokes);
        ArgumentNullException.ThrowIfNull(pacing);
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(pacer);
        ArgumentNullException.ThrowIfNull(isTargetFocused);
        ArgumentNullException.ThrowIfNull(stop);

        var total = keystrokes.Count;
        var timeLeft = pacing.DurationOf(keystrokes);
        var reportedTyped = 0;
        var reportedTimeLeft = timeLeft;
        progress?.Report(new TypingEngineProgress(0, timeLeft));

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
                progress?.Report(new TypingEngineProgress(typed, TimeSpan.Zero));
                return typed;
            }

            if (reportedTimeLeft - timeLeft >= ProgressInterval || typed - reportedTyped >= ProgressKeystrokes)
            {
                progress?.Report(new TypingEngineProgress(typed, timeLeft));
                reportedTyped = typed;
                reportedTimeLeft = timeLeft;
            }

            var delay = pacing.DelayAfter(keystroke, typed);
            if (!pacer.Wait(delay))
            {
                return typed;
            }

            timeLeft -= TimeSpan.FromMilliseconds(delay);
        }

        return total;
    }
}
