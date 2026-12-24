using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class SharedWallsTest
{
    private static readonly Vector2[] s_square = [new(0, 0), new(10, 0), new(10, 10), new(0, 10)];

    [Fact]
    public void LowPart_LeavesItsWall_ToTheTower()
    {
        // stands on half of the north side of the low part
        Vector2[] tower = [new(0, 0), new(5, 0), new(5, 5), new(0, 5)];
        var walls = new SharedWalls([new(s_square, 0, 12), new(tower, 4, 80)]);
        walls.GetPieces(0, new(0, 0), new(10, 0), 0, 12).Should().BeEquivalentTo([new WallPiece(0, 5, 0, 4), new WallPiece(5, 10, 0, 12)]);
        walls.GetPieces(1, new(0, 0), new(5, 0), 4, 80).Should().Equal(new WallPiece(0, 5, 4, 80));
    }

    [Fact]
    public void Neighbours_KeepTheirWalls()
    {
        // touches the square, but its wall there looks the other way
        Vector2[] next = [new(10, 0), new(20, 0), new(20, 10), new(10, 10)];
        var walls = new SharedWalls([new(s_square, 0, 12), new(next, 0, 80)]);
        walls.GetPieces(0, new(10, 0), new(10, 10), 0, 12).Should().Equal(new WallPiece(0, 10, 0, 12));
    }

    [Fact]
    public void City_DrawsNoWallTwice()
    {
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "City/chicago.json"));
        var city = new CityBuilder(map, new Circuit(Track.All[0].Bends, CarSpec.All[0]), new Random(7));
        foreach (var height in new[] { 2.1f, 10.1f, 30.1f, 70.1f })
        {
            var lines = city.Walls.Values.SelectMany(walls => walls.GetOutline(height)).Where(line => Vector2.Distance(line.From, line.To) > 1)
                .OrderBy(line => MathF.Min(line.From.X, line.To.X)).ToList();
            // looks only at the lines that start before the end of the first one, because the city has too many pairs
            var twice = Enumerable.Range(0, lines.Count).SelectMany(i => Enumerable.Range(i + 1, lines.Count - i - 1)
                .TakeWhile(j => MathF.Min(lines[j].From.X, lines[j].To.X) <= MathF.Max(lines[i].From.X, lines[i].To.X) + 0.1f)
                .Where(j => IsSame(lines[i], lines[j])).Select(j => lines[j].From)).ToList();
            twice.Should().BeEmpty($"two walls at one place flicker, here at a height of {height} m");
        }
    }

    // tells if two walls that look the same way cover each other on more than a meter
    private static bool IsSame((Vector2 From, Vector2 To) one, (Vector2 From, Vector2 To) two)
    {
        var length = Vector2.Distance(one.From, one.To);
        var way = (one.To - one.From) / length;
        var side = new Vector2(-way.Y, way.X);
        if (MathF.Abs(Vector2.Dot(two.From - one.From, side)) > 0.05f || MathF.Abs(Vector2.Dot(two.To - one.From, side)) > 0.05f)
        {
            return false;
        }

        var (from, to) = (Vector2.Dot(two.From - one.From, way), Vector2.Dot(two.To - one.From, way));
        return to > from && MathF.Min(length, to) - MathF.Max(0, from) > 1;
    }
}
