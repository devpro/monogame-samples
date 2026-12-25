using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public class ObstaclesTest
{
    [Fact]
    public void WallPushesTheKnightBackToHisSide()
    {
        var obstacles = new Obstacles();
        obstacles.AddWall(-10, -1, 10, 1);

        obstacles.PushOut(new Vector2(3, 1.2f), 0.5f).Should().Be(new Vector2(3, 1.5f));
        obstacles.PushOut(new Vector2(3, -0.8f), 0.5f).Should().Be(new Vector2(3, -1.5f));
    }

    [Fact]
    public void RoundThingPushesTheKnightAway()
    {
        var obstacles = new Obstacles();
        obstacles.AddRound(0, 0, 2);

        obstacles.PushOut(new Vector2(1, 0), 0.5f).Should().Be(new Vector2(2.5f, 0));
        obstacles.PushOut(new Vector2(0, 3), 0.5f).Should().Be(new Vector2(0, 3));
    }

    [Fact]
    public void OpenGateNoLongerStops()
    {
        var obstacles = new Obstacles();
        obstacles.AddWall(-1, -1, 1, 1);

        obstacles.RemoveWall(-1, -1, 1, 1);

        obstacles.Contains(Vector2.Zero, 0).Should().BeFalse();
    }
}
