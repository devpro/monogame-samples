using AwesomeAssertions;
using Xunit;

namespace PlanetHopper.UnitTests;

public class LevelTest
{
    public static TheoryData<LevelKind> Kinds { get; } = [.. Enum.GetValues<LevelKind>()];

    [Fact]
    public void EachPlanet_HasThreeLevels_AndABossInTheLastOne()
    {
        Level.All.Select(level => level.Kind).Should().BeEquivalentTo(Enum.GetValues<LevelKind>());
        foreach (var planet in Planet.All)
        {
            var levels = Level.Of(planet.Kind);

            levels.Should().HaveCount(3);
            levels.Select(level => new Course(level.Kind).BossHome is not null).Should().Equal(false, false, true);
        }
    }

    [Fact]
    public void Bosses_AreAllDifferent()
    {
        var bosses = Level.All.Select(level => new Adventure(new Random(1), null, level.Kind).Boss).OfType<Boss>().ToList();

        bosses.Should().HaveCount(Planet.All.Count);
        bosses.Select(boss => boss.GetType()).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Next_GoesThroughAllLevels_ThenStops()
    {
        var level = Level.All[0];
        var count = 1;
        while (level.GetNext() is { } next)
        {
            level = next;
            count++;
        }

        count.Should().Be(Level.All.Count);
    }

    [Theory]
    [InlineData(0, LevelKind.Garden)]
    [InlineData(1, LevelKind.FirstWind)]
    [InlineData(2, LevelKind.FarStones)]
    [InlineData(3, LevelKind.LongClimb)]
    [InlineData(4, LevelKind.JellyBay)]
    public void Numbers_NeverChange_BecauseOldFilesHoldThem(int number, LevelKind kind)
    {
        ((int)kind).Should().Be(number);
    }
}
