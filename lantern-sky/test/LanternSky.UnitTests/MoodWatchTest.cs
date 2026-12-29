using AwesomeAssertions;
using Xunit;

namespace LanternSky.UnitTests;

public class MoodWatchTest
{
    private readonly MoodWatch _watch = new();

    [Fact]
    public void Step_IgnoresAShortMeeting()
    {
        Watch(true, false, 0.5f).Should().Be(Mood.Calm);
        Watch(false, false, 0.5f).Should().Be(Mood.Calm);
        Watch(true, false, 0.5f).Should().Be(Mood.Calm, "each meeting counts alone");
    }

    [Fact]
    public void Step_KeepsTheFight_UntilItIsCalmForAWhile()
    {
        Watch(true, false, 1).Should().Be(Mood.Fight);
        Watch(false, false, 4).Should().Be(Mood.Fight);
        Watch(true, false, 1).Should().Be(Mood.Fight);
        Watch(false, false, 4).Should().Be(Mood.Fight);
        Watch(false, false, 3).Should().Be(Mood.Calm);
    }

    [Fact]
    public void Step_LetsABossTakeOverAFight()
    {
        Watch(true, false, 1).Should().Be(Mood.Fight);
        Watch(true, true, 1).Should().Be(Mood.Boss);
        Watch(false, false, 7).Should().Be(Mood.Calm);
    }

    private Mood Watch(bool isInFight, bool isBossNear, float time)
    {
        for (var i = 0; i < time * 60; i++)
        {
            _watch.Step(isInFight, isBossNear, 1 / 60f);
        }

        return _watch.Mood;
    }
}
