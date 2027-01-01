using ClipTyper.Core.Input;
using ClipTyper.Core.Typing;

namespace ClipTyper.Core.Tests;

public class TypingEngineTests
{
    private static readonly PacingOptions Pacing = new() { CharDelayMs = 10, NewlineDelayMs = 50, ChunkSize = 3, ChunkPauseMs = 100 };

    private static IReadOnlyList<Keystroke> Plan(string text) =>
        KeystrokePlanner.Create(text, InputMode.Unicode, new FakeUsLayout()).Keystrokes;

    [Fact]
    public void Types_everything_with_char_newline_and_chunk_delays_and_no_trailing_wait()
    {
        var sender = new RecordingSender();
        var pacer = new RecordingPacer();
        using var stop = new StopSignal();

        var typed = TypingEngine.Run(Plan("ab\ncde"), Pacing, sender, pacer, () => true, stop);

        Assert.Equal(6, typed);
        Assert.Equal(6, sender.Sent.Count);
        // a, b, \n (newline + chunk pause), c, d, e (last: no wait)
        Assert.Equal([10, 10, 150, 10, 10], pacer.Waits);
        Assert.Null(stop.Reason);
    }

    [Fact]
    public void Newline_delay_is_never_shorter_than_char_delay()
    {
        var pacer = new RecordingPacer();
        using var stop = new StopSignal();
        var pacing = new PacingOptions { CharDelayMs = 30, NewlineDelayMs = 5, ChunkSize = 0 };

        TypingEngine.Run(Plan("a\nb"), pacing, new RecordingSender(), pacer, () => true, stop);

        Assert.Equal([30, 30], pacer.Waits);
    }

    [Fact]
    public void Stops_when_focus_moves_away()
    {
        var sender = new RecordingSender();
        using var stop = new StopSignal();
        var checks = 0;

        var typed = TypingEngine.Run(Plan("abcdef"), Pacing, sender, new RecordingPacer(), () => ++checks <= 2, stop);

        Assert.Equal(2, typed);
        Assert.Equal(TypingOutcome.FocusChanged, stop.Reason);
    }

    [Fact]
    public void Stops_when_input_is_refused()
    {
        var sender = new RecordingSender { BlockFrom = 4 };
        using var stop = new StopSignal();

        var typed = TypingEngine.Run(Plan("abcdef"), Pacing, sender, new RecordingPacer(), () => true, stop);

        Assert.Equal(4, typed);
        Assert.Equal(TypingOutcome.InputBlocked, stop.Reason);
    }

    [Fact]
    public void Stops_immediately_after_a_stop_request()
    {
        using var stop = new StopSignal();
        var sender = new RecordingSender { AfterSend = count => { if (count == 3) stop.Request(TypingOutcome.Cancelled); } };
        var pacer = new RecordingPacer(stop.Token);

        var typed = TypingEngine.Run(Plan("abcdef"), Pacing, sender, pacer, () => true, stop);

        Assert.Equal(3, typed);
        Assert.Equal(TypingOutcome.Cancelled, stop.Reason);
    }

    [Fact]
    public void First_stop_reason_wins()
    {
        using var stop = new StopSignal();
        stop.Request(TypingOutcome.InterruptedByInput);
        stop.Request(TypingOutcome.Cancelled);

        Assert.Equal(TypingOutcome.InterruptedByInput, stop.Reason);
        Assert.True(stop.Token.IsCancellationRequested);
    }

    [Fact]
    public void Reports_progress_at_the_start_the_end_and_after_every_100_ms_of_waiting()
    {
        var pacing = new PacingOptions { CharDelayMs = 40, ChunkSize = 0 };

        var reports = ReportsOf(new string('x', 9), pacing);

        Assert.Equal(
            [(0, 320), (4, 200), (7, 80), (9, 0)],
            reports.Select(report => (report.Typed, (int)report.TimeLeft.TotalMilliseconds)));
    }

    [Fact]
    public void Reports_progress_every_64_characters_when_there_are_no_waits()
    {
        var pacing = new PacingOptions { CharDelayMs = 0, NewlineDelayMs = 0, ChunkSize = 0 };

        var reports = ReportsOf(new string('x', 150), pacing);

        Assert.Equal([0, 64, 128, 150], reports.Select(report => report.Typed));
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("ab\ncde\n\nfghij")]
    public void The_time_left_at_the_start_is_what_the_engine_then_waits(string text)
    {
        var pacer = new RecordingPacer();
        using var stop = new StopSignal();

        TypingEngine.Run(Plan(text), Pacing, new RecordingSender(), pacer, () => true, stop);

        Assert.Equal(pacer.Waits.Sum(), Pacing.DurationOf(Plan(text)).TotalMilliseconds);
    }

    private static List<TypingEngineProgress> ReportsOf(string text, PacingOptions pacing)
    {
        var reports = new List<TypingEngineProgress>();
        using var stop = new StopSignal();
        TypingEngine.Run(Plan(text), pacing, new RecordingSender(), new RecordingPacer(), () => true, stop, new SyncProgress(reports));
        return reports;
    }

    private sealed class SyncProgress(List<TypingEngineProgress> reports) : IProgress<TypingEngineProgress>
    {
        public void Report(TypingEngineProgress value) => reports.Add(value);
    }
}
