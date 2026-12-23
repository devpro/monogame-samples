using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace Rogue3D.UnitTests;

public class DungeonTest
{
    [Fact]
    public void Generate_JoinsEveryRoom()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var dungeon = Dungeon.Generate(new Random(seed));

            var distances = dungeon.MeasureDistances(dungeon.Start);

            dungeon.Rooms.Should().OnlyContain(room => distances[room.Center.X, room.Center.Y] >= 0, $"seed {seed} must be playable");
            dungeon[dungeon.End].Should().Be(Tile.Stairs);
        }
    }

    [Fact]
    public void Generate_KeepsAWallAroundTheLevel()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var dungeon = Dungeon.Generate(new Random(seed));

            for (var x = 0; x < Dungeon.Width; x++)
            {
                dungeon[new Point(x, 0)].Should().Be(Tile.Wall);
                dungeon[new Point(x, Dungeon.Height - 1)].Should().Be(Tile.Wall);
            }

            for (var y = 0; y < Dungeon.Height; y++)
            {
                dungeon[new Point(0, y)].Should().Be(Tile.Wall);
                dungeon[new Point(Dungeon.Width - 1, y)].Should().Be(Tile.Wall);
            }
        }
    }

    [Fact]
    public void Generate_WithTheSameSeed_GivesTheSameRooms()
    {
        Dungeon.Generate(new Random(7)).Rooms.Should().Equal(Dungeon.Generate(new Random(7)).Rooms);
    }
}
