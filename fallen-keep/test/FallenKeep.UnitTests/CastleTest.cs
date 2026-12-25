using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public class CastleTest
{
    private readonly Castle _castle = new(Path.Combine(AppContext.BaseDirectory, "Assets"));

    [Fact]
    public void KnightWalksFromTheMarchToTheCourt()
    {
        // follows the path by itself, with the same rocks and trees as in the game
        _ = new Scenery(_castle, Path.Combine(AppContext.BaseDirectory, "Assets"), new Random(11));
        var knight = new Knight(Land.Start, MathHelper.Pi, (_, _) => 0);
        for (var i = 0; i < 60 * 90 && knight.Place.Y > Castle.GateZ - 12; i++)
        {
            var ahead = new Vector2(Land.GetPath(knight.Place.Y - 1.5f), knight.Place.Y - 1.5f);
            knight.Step(1 / 60f, new KnightOrder(Vector2.Normalize(ahead - knight.Place), true, false, false), _castle.Obstacles);
        }

        knight.Place.Y.Should().BeLessThanOrEqualTo(Castle.GateZ - 12);
    }

    [Fact]
    public void EveryRestIsFree()
    {
        _castle.Rests.Should().AllSatisfy(rest => _castle.Obstacles.Contains(rest.Place, Knight.Radius).Should().BeFalse(rest.Name));
    }

    [Fact]
    public void CameraStaysOutOfTheWalls()
    {
        var camera = new FollowCamera(MathHelper.Pi);
        // turns the back to the pillar of the gate, where a free camera would stand inside the stone
        var knight = new Vector3(3.6f, Land.KeepHeight, Castle.GateZ - 3.2f);

        camera.Step(1 / 60f, knight, _castle.Obstacles);

        _castle.Obstacles.Contains(new Vector2(camera.Eye.X, camera.Eye.Z), 0).Should().BeFalse();
        Vector3.Distance(camera.Eye, camera.Focus).Should().BeLessThan(2);
    }
}
