using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace Rogue3D.UnitTests;

public class StepPaceTest
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void HeldKey_MovesTheHeroWithoutAStop()
    {
        var hero = new Creature(CreatureKind.Hero, Point.Zero, 10, 1);
        var actor = new Actor(hero, GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "hero", "Knight.glb")), null, 1);
        var pace = new StepPace();

        for (var frame = 0; frame < 120; frame++)
        {
            if (pace.IsReady(frame == 0, true, Elapsed))
            {
                hero.Position += Directions.Right;
                pace.Start(false);
            }

            var before = actor.Position.X;
            actor.Update(Elapsed);
            (actor.Position.X - before).Should().BeApproximately(Elapsed / StepPace.StepTime, 0.005f, $"the speed is constant at frame {frame}");
        }
    }

    [Fact]
    public void ShortPress_GivesOneStep()
    {
        var pace = new StepPace();
        var steps = 0;

        for (var frame = 0; frame < 60; frame++)
        {
            if (pace.IsReady(frame == 0, frame < 7, Elapsed))
            {
                steps++;
                pace.Start(false);
            }
        }

        steps.Should().Be(1);
    }
}
