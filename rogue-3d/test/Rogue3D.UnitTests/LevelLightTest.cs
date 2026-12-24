using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace Rogue3D.UnitTests;

public class LevelLightTest
{
    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    public void Light_NeverDropsSuddenly_WhileTheHeroExplores(int seed)
    {
        const float elapsed = 1 / 60f;
        var world = new RogueWorld(new RunData { Seed = seed, Depth = 2 });
        var fighter = new Fighter(world);
        var dungeon = world.Dungeon;
        var light = new LevelLight(dungeon);
        var last = new float[Dungeon.Width, Dungeon.Height];
        var drop = 0f;
        for (var i = 0; i < 3600 && world.Dungeon == dungeon && world.Status == GameStatus.Playing; i++)
        {
            world.Update(fighter.Play(), elapsed);
            if (world.Dungeon != dungeon)
            {
                break;
            }

            light.Update(world, elapsed);
            for (var x = 0; x < Dungeon.Width; x++)
            {
                for (var y = 0; y < Dungeon.Height; y++)
                {
                    var shown = light.GetShown(new Point(x, y));
                    drop = MathF.Max(drop, last[x, y] - shown);
                    last[x, y] = shown;
                }
            }
        }

        light[world.Hero.Tile].Should().BeGreaterThanOrEqualTo(0);
        drop.Should().BeInRange(0.0001f, 0.03f, "a light that falls quickly is seen as a flicker");
    }
}
