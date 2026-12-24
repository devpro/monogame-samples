using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class BoatsTest
{
    [Fact]
    public void Boats_StayOnTheRiver()
    {
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
        Vector2[][] water = [.. map.Water.Where(ring => MathF.Abs(Polygon.GetArea(ring)) > 4000)];
        var boats = new Boats(water);
        boats.All.Should().HaveCountGreaterThan(3);
        var last = boats.All.ToArray();
        for (var i = 0; i < 30 * 900; i++)
        {
            boats.Update(1 / 30f);
            var here = boats.All.ToArray();
            foreach (var ((position, heading), (before, _)) in here.Zip(last))
            {
                foreach (var end in i % 30 == 0 ? new[] { -9f, 0, 9 } : [])
                {
                    water.Any(ring => Polygon.Contains(ring, position + (Car.GetForward(heading) * end))).Should().BeTrue($"{position} must be in the water");
                }

                Vector2.Distance(position, before).Should().BeLessThan(0.3f, "a boat never jumps");
            }

            last = here;
        }
    }
}
