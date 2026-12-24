using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public class WeatherTest
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void Spring_ThrowsHigherThanTwoJumps()
    {
        var mission = Create(4, 1);
        var spring = mission.Zone.Springs[0];
        mission.Hero.Place(spring.Place, 0);

        var highest = GetHighest(mission, default, 90);

        highest.Should().BeGreaterThan(spring.Place.Y + 7);
    }

    [Fact]
    public void Sea_BringsTheHeroBack()
    {
        var mission = Create(4, 0);
        var start = mission.Hero.Position;
        mission.Hero.Place(new Vector3(40, 0, 10), 0);

        Run(mission, default, 120, () => mission.Events.Any(happening => happening.Kind == EventKind.Splash)).Should().BeTrue();

        Vector3.Distance(mission.Hero.Position, start).Should().BeLessThan(3);
    }

    [Fact]
    public void Dam_LetsTheWaterGoDownSlowly()
    {
        var mission = Create(5, 0);
        mission.Zone.WaterLevel.Should().Be(3);
        mission.Foes.Should().NotContain(foe => foe.Group == "floor");

        foreach (var cell in mission.Zone.Cells)
        {
            mission.Hero.Place(cell, 0);
            mission.Update(default, Elapsed);
        }

        mission.Profile.Step.Should().Be(1);
        mission.Foes.Should().Contain(foe => foe.Group == "floor");
        Run(mission, default, 60);
        mission.Zone.WaterLevel.Should().BeInRange(0.5f, 2.5f);
        Run(mission, default, 300);
        mission.Zone.WaterLevel.Should().Be(-2.5f);
    }

    [Fact]
    public void Ice_LetsTheHeroSlide()
    {
        GetSlide(new Vector3(0, 0, -62)).Should().BeGreaterThan(GetSlide(new Vector3(0, 0, -90)) * 3);

        static float GetSlide(Vector3 place)
        {
            var mission = Create(6, 1);
            mission.Foes.Clear();
            mission.Hero.Place(place, 0);
            Run(mission, new Orders(new Vector2(0, -1)), 30);
            var from = mission.Hero.Position;
            Run(mission, default, 60);
            return Vector3.Distance(from, mission.Hero.Position);
        }
    }

    [Fact]
    public void Wind_LiftsOnlyAGlide()
    {
        var mission = Create(7, 1);
        mission.Hero.Place(new Vector3(0, 6, -53), 0);
        mission.Update(new Orders(Vector2.Zero, true, true), Elapsed);
        Run(mission, new Orders(Vector2.Zero, false, true), 20);
        mission.Update(new Orders(Vector2.Zero, true, true), Elapsed);
        GetHighest(mission, new Orders(Vector2.Zero, false, true), 120).Should().BeGreaterThan(14);

        var other = Create(7, 1);
        other.Hero.Place(new Vector3(0, 6, -53), 0);
        GetHighest(other, default, 60).Should().BeLessThan(7);
    }

    [Fact]
    public void Lamp_MakesABridge()
    {
        var mission = Create(8, 0);
        var middle = new Vector3(0, 3, -31);
        float.IsInfinity(mission.Zone.GetFloor(middle)).Should().BeTrue();
        mission.Hero.Place(mission.Lamps[0].Position + new Vector3(0, 0, 1.4f), 0);

        Run(mission, new Orders(Vector2.Zero, IsStrikePressed: true), 40);

        mission.Lamps[0].IsLit.Should().BeTrue();
        mission.Zone.GetFloor(middle).Should().BeApproximately(0.1f, 0.01f);
    }

    [Fact]
    public void Lamps_StayLit_WhenTheTaleGoesOnLater()
    {
        var mission = Create(8, 3);

        mission.Lamps.Count(lamp => lamp.IsLit).Should().Be(4);
        mission.Zone.GetFloor(new Vector3(0, 3, -107)).Should().BeApproximately(0.1f, 0.01f);
    }

    [Fact]
    public void Snowball_StunsTheBear_WhenItIsStruckBack()
    {
        var mission = Create(6, 5);
        var bear = (SnowBear)mission.Boss!;
        var isStunned = false;
        for (var i = 0; i < 60 * 40 && !isStunned; i++)
        {
            var isNear = mission.Shots.Exists(shot => shot is { Kind: ShotKind.Snowball, IsFoe: true } && Vector3.Distance(shot.Place, mission.Hero.Center) < 3.5f);
            mission.Update(new Orders(Vector2.Zero, IsStrikePressed: isNear, Look: bear.Center - mission.Hero.Center), Elapsed);
            isStunned = bear.State == SnowBear.Mode.Stunned;
        }

        isStunned.Should().BeTrue();
        bear.IsOpen.Should().BeTrue();
    }

    [Fact]
    public void Crab_StopsTheShotsFromTheFront()
    {
        var mission = Create(4, 3);
        var crab = (ClawKing)mission.Boss!;
        mission.Hero.Place(crab.Position + (crab.GetForward() * 8), 0);
        mission.Update(default, Elapsed);
        crab.Weakness.Should().BeLessThan(0.5f);

        mission.Hero.Place(crab.Position - (crab.GetForward() * 8), 0);
        mission.Update(default, Elapsed);
        crab.Weakness.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void Owl_Falls_WhenTheFourLampsBurn()
    {
        var mission = Create(8, 4);
        var owl = (NightOwl)mission.Boss!;
        foreach (var lamp in owl.Parts)
        {
            lamp.Hurt(1);
        }

        mission.Update(default, Elapsed);

        owl.State.Should().Be(NightOwl.Mode.Dazzled);
        owl.CanBeAimed.Should().BeFalse("it only gets visible softly");
        Run(mission, default, 60);
        owl.CanBeAimed.Should().BeTrue();
    }

    private static Mission Create(int chapter, int step)
    {
        return new Mission(chapter, new Profile { Chapter = chapter, Step = step }, new Random(1));
    }

    private static bool Run(Mission mission, Orders orders, int steps, Func<bool>? isOver = null)
    {
        for (var i = 0; i < steps; i++)
        {
            mission.ClearEvents();
            mission.Update(orders, Elapsed);
            if (isOver?.Invoke() == true)
            {
                return true;
            }
        }

        return false;
    }

    private static float GetHighest(Mission mission, Orders orders, int steps)
    {
        var highest = mission.Hero.Position.Y;
        for (var i = 0; i < steps; i++)
        {
            mission.Update(orders, Elapsed);
            highest = MathF.Max(highest, mission.Hero.Position.Y);
        }

        return highest;
    }
}
