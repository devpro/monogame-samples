using AwesomeAssertions;
using Xunit;

namespace TinyCivilization.UnitTests;

public class MapTest
{
    [Fact]
    public void Generate_JoinsTheTwoStarts()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var random = new Random(seed);
            var map = Map.Generate(random);
            var world = new CivilizationWorld(map, random);
            var settler = world.Player.Units[0];

            map.IsPassable(map.Starts[0]).Should().BeTrue();
            Map.GetDistance(map.Starts[0], map.Starts[1]).Should().BeGreaterThan(8);
            RivalPlayer.FindStep(world, settler, position => position == map.Starts[1]).Should().NotBeNull($"seed {seed} must be playable");
        }
    }
}
