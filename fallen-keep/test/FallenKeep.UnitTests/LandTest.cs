using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public class LandTest
{
    [Fact]
    public void PathLeadsFromTheStartToTheGate()
    {
        var place = Land.Start;
        for (var z = Land.Start.Y; z > Castle.GateZ - 40; z -= 0.25f)
        {
            var next = new Vector2(Land.GetPath(z), z);
            Land.CanStep(place, next).Should().BeTrue($"the path must be open at {next}");
            place = next;
        }
    }

    [Theory]
    [InlineData(20, 4)]
    [InlineData(-30, 4)]
    [InlineData(3, -15)]
    public void GorgeStopsTheKnight(float x, float z)
    {
        var place = new Vector2(x, z);
        var way = MathF.Abs(x) < 4 ? Vector2.UnitX : -Vector2.UnitY;
        for (var i = 0; i < 200 && Land.CanStep(place, place + (way * 0.1f)); i++)
        {
            place += way * 0.1f;
        }

        Land.GetFloor(place.X, place.Y).Should().BeGreaterThan(20);
        Vector2.Distance(place, new Vector2(x, z)).Should().BeLessThan(18);
    }

    [Fact]
    public void BridgeIsFlatOverTheGorge()
    {
        Land.GetFloor(0, -18).Should().Be(Land.KeepHeight);
        Land.GetHeight(0, -18).Should().BeLessThan(0);
    }
}
