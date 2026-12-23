using AwesomeAssertions;
using Xunit;

namespace WarOfRealms.UnitTests;

public class BoardTest(ITestOutputHelper output)
{
    private readonly Board _board = new();

    [Fact]
    public void Regions_AreAllJoined_AndWaysGoBothWays()
    {
        foreach (var region in _board.Regions)
        {
            output.WriteLine($"{region.Name} ({Board.GetHexes().Count(hex => _board.GetRegion(hex) == region.Index)}): "
                + string.Join(", ", _board.GetNeighbors(region.Index).Select(other => _board.Regions[other].Name)));
            _board.GetRegion(region.Center).Should().Be(region.Index);
            _board.GetNeighbors(region.Index).Should().OnlyContain(other => _board.GetNeighbors(other).Contains(region.Index));
        }

        for (var y = 0; y < Board.Height; y++)
        {
            output.WriteLine((y % 2 == 0 ? "" : " ") + string.Join(" ", Enumerable.Range(0, Board.Width).Select(x => new Microsoft.Xna.Framework.Point(x, y))
                .Select(hex => _board.GetRegion(hex) < 0 ? '.' : _board.GetGround(hex) == Ground.Mountain ? '^' : (char)('a' + _board.GetRegion(hex)))));
        }

        // reaches every region with the arrows, because a game pad has no other way to point
        Microsoft.Xna.Framework.Vector2[] ways = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1), new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)];
        var reached = new HashSet<int> { 0 };
        var open = new Queue<int>(reached);
        while (open.TryDequeue(out var current))
        {
            foreach (var next in ways.Select(way => _board.FindRegion(current, way)).Where(reached.Add))
            {
                open.Enqueue(next);
            }
        }

        reached.Should().HaveCount(_board.Regions.Count);
        _board.MeasureDistances(0).Should().NotContain(-1);
        _board.Regions.Should().OnlyContain(region => _board.GetNeighbors(region.Index).Count >= 2);
    }
}
