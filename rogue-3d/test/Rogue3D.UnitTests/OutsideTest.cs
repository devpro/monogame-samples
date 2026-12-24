using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace Rogue3D.UnitTests;

public class OutsideTest
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void GenerateOutside_JoinsEveryClearing(bool hasArena, bool hasBuilding)
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var dungeon = Dungeon.GenerateOutside(new Random(seed), hasArena, hasBuilding);

            var distances = dungeon.MeasureDistances(dungeon.Start);

            dungeon.Rooms.Should().OnlyContain(room => distances[room.Center.X, room.Center.Y] >= 0, $"seed {seed} must be playable");
            dungeon[dungeon.End].Should().Be(Tile.Stairs);
            distances[dungeon.End.X, dungeon.End.Y].Should().BeGreaterThan(20, $"seed {seed} must be a real walk");
            dungeon.Obstacles.Should().NotBeEmpty();
            for (var x = 0; x < Dungeon.Width; x++)
            {
                (dungeon[new Point(x, 0)], dungeon[new Point(x, Dungeon.Height - 1)]).Should().Be((Tile.Wall, Tile.Wall));
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    public void Wilds_NeverHideTheHero_AndCloseEveryBorder(int depth)
    {
        for (var seed = 0; seed < 5; seed++)
        {
            var world = new RogueWorld(new RunData { Seed = seed, Depth = depth });
            var wilds = new Wilds(world.Dungeon, world.Place, new Torches(world.Dungeon, world.Place).Tiles, true);
            var ends = new[] { world.Dungeon.Start, world.Dungeon.End };
            var plants = Wilds.Tiles.Where(tile => !ends.Contains(tile) && world.Dungeon[tile] == Tile.Wall)
                .SelectMany(tile => wilds.GetPieces(tile).Select(piece => (Tile: tile, Piece: piece))).ToList();

            plants.Where(plant => plant.Piece.Height > wilds.GetHeightLimit(plant.Tile)).Should().BeEmpty($"seed {seed} keeps the view free");
            plants.Select(plant => plant.Piece.Model).Distinct()
                .Where(model => !File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", $"{model}.gltf"))).Should().BeEmpty();
            world.Dungeon.Obstacles.Except(plants.Select(plant => plant.Tile)).Should().BeEmpty("the hero must see what stops him");

            wilds.GetHeight(world.Dungeon.End.ToVector2()).Should().Be(0, "the ground is flat where the hero walks");
        }
    }

    [Fact]
    public void RunFile_GivesBackTheGame_AndNothingWhenItIsDamaged()
    {
        var folder = Directory.CreateTempSubdirectory("rogue-3d");
        try
        {
            var path = Path.Combine(folder.FullName, "deep", "run.json");
            var file = new RunFile(path);
            var run = new RunData { Seed = 7, Depth = 4, Level = 5, Health = 12, MaxHealth = 44, IsFinal = true };
            file.Load().Should().BeNull();

            file.Save(run).Should().BeTrue();
            file.Load().Should().Be(run);

            File.WriteAllText(path, """{ "Depth": 99 }""");
            file.Load().Should().BeNull();
            File.WriteAllText(path, "{");
            file.Load().Should().BeNull();
            file.Delete();
            File.Exists(path).Should().BeFalse();
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
