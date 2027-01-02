using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using DesktopKit.Presentation.Resources;

namespace ClipTyper.Presentation.Tests;

public sealed class TypingMessagesTests
{
    [Theory]
    [InlineData(0, "1 秒")]
    [InlineData(0.2, "1 秒")]
    [InlineData(59.1, "1 分 0 秒")]
    [InlineData(83, "1 分 23 秒")]
    [InlineData(3_600, "1 小時 0 分")]
    [InlineData(90_060, "25 小時 1 分")]
    public void Time_is_rounded_up_and_shown_in_two_units(double seconds, string expected) =>
        Assert.Equal(expected, TypingMessages.DescribeTime(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void A_stop_says_how_far_typing_got_before_what_to_do_about_it()
    {
        var message = TypingMessages.Describe(new TypingResult(TypingOutcome.InputBlocked, 3, 8));

        Assert.Equal(Strings.Outcome_InputBlocked, message.Headline);
        Assert.Equal(Strings.Outcome_TypedCount.Format(3, 8), message.Figures);
        Assert.Equal(Strings.Outcome_InputBlockedHint, message.Hint);
        Assert.Equal($"{message.Headline}。{message.Figures}。{message.Hint}。", message.ToString());
    }

    [Fact]
    public void A_text_that_never_began_shows_no_count() =>
        Assert.Null(TypingMessages.Describe(new TypingResult(TypingOutcome.Cancelled, 0, 8)).Figures);

    [Fact]
    public void Every_outcome_has_its_own_text() =>
        Assert.All(
            Enum.GetValues<TypingOutcome>(),
            outcome => Assert.NotEqual(outcome.ToString(), TypingMessages.Describe(new TypingResult(outcome)).Headline));
}
