using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

public class CourseTest
{
    [Theory]
    [MemberData(nameof(LevelTest.Kinds), MemberType = typeof(LevelTest))]
    public void Blocks_NeverOverlap_BecauseTheirWallsWouldFlicker(LevelKind level)
    {
        // a low block goes from -1 to 0 and a tall one from -1 to 1, before the scale
        var blocks = new Course(level).Pieces.Where(piece => piece.Model.StartsWith("space/terrain", StringComparison.Ordinal) && piece.Scale == 2)
            .Select(piece => (piece.Position.X, piece.Position.Z, Bottom: piece.Position.Y - 2, Top: piece.Position.Y + (piece.Model.EndsWith("tall") ? 2 : 0)));

        foreach (var column in blocks.GroupBy(block => (block.X, block.Z)))
        {
            var stack = column.OrderBy(block => block.Bottom).ToList();
            // has holes only in the walls of a gorge, through which the hero swims
            var isGorge = Level.Get(level).Planet == PlanetKind.Deep;
            stack.Zip(stack.Skip(1)).Should().OnlyContain(
                pair => pair.First.Top == pair.Second.Bottom || (isGorge && pair.First.Top < pair.Second.Bottom), $"the column {column.Key} has no overlap and no hole");
        }
    }

    [Theory]
    [MemberData(nameof(LevelTest.Kinds), MemberType = typeof(LevelTest))]
    public void Crates_AreNeverTooHigh_ForShortPresses(LevelKind kind)
    {
        var adventure = new Adventure(new Random(1), null, kind);
        var rise = GetRise(adventure.Planet.Gravity);
        var solids = adventure.Course.Solids;
        // leaves out what lies under the water, where the hero swims up to it
        var crates = adventure.Crates.Where(crate => !(crate.Y < adventure.Course.Surface));

        foreach (var crate in crates)
        {
            var floor = solids.First(solid => solid.Max.Y == crate.Y && solid.Min.X <= crate.X && solid.Max.X >= crate.X && solid.Min.Z <= crate.Z && solid.Max.Z >= crate.Z);
            var near = new BoundingBox(floor.Min - new Vector3(1, 100, 1), floor.Max + new Vector3(1, 100, 1));
            solids.Should().Contain(
                solid => solid != floor && solid.Max.X - solid.Min.X > 3 && solid.Intersects(near) && solid.Max.Y <= crate.Y && solid.Max.Y > crate.Y - rise,
                $"a jump of {rise:0.0} m must reach the crate at {crate}");
        }
    }

    /// <summary>
    /// Finds how high two short presses of a fifth of a second go, because a player does not always hold the key.
    /// </summary>
    private static float GetRise(float gravity)
    {
        var hero = new Hero(Vector3.Zero, gravity);
        BoundingBox[] ground = [new BoundingBox(new Vector3(-5, -2, -5), new Vector3(5, 0, 5))];
        var top = 0f;
        for (var i = 0; i < 120; i++)
        {
            hero.Update(new Orders(default, i is 0 or 20, i is < 12 or (>= 20 and < 32)), ground, 1 / 60f);
            top = MathF.Max(top, hero.Position.Y);
        }

        return top - 0.3f;
    }
}
