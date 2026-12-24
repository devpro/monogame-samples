using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class LapClockTest
{
    [Fact]
    public void Update_StartsAtTheLine_AndCountsAWholeLap()
    {
        var clock = new LapClock(100, -10);

        clock.Update(-1, 5).Should().BeFalse();
        clock.Update(1, 5).Should().BeFalse();
        clock.Update(50, 30).Should().BeFalse();
        clock.Update(101, 30).Should().BeTrue();

        clock.Last.Should().Be(60);
        clock.Best.Should().Be(60);
    }

    [Fact]
    public void Update_GivesNothing_ForGoingBackOverTheLine()
    {
        var clock = new LapClock(100, -10);
        clock.Update(1, 1);
        clock.Update(-5, 1);

        clock.Update(2, 1).Should().BeFalse();

        clock.Last.Should().BeNull();
    }

    [Theory]
    [InlineData(83.456f, "1:23.46")]
    [InlineData(null, "-:--.--")]
    public void Format_ShowsMinutesAndHundredths(float? time, string expected)
    {
        LapClock.Format(time).Should().Be(expected);
    }
}
