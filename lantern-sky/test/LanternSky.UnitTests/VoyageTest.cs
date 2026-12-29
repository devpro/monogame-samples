using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace LanternSky.UnitTests;

public class VoyageTest
{
    private const float Step = 1 / 60f;

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, 2)]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 1)]
    [InlineData(4, 2)]
    [InlineData(5, 1)]
    [InlineData(5, 2)]
    [InlineData(6, 1)]
    [InlineData(6, 2)]
    [InlineData(7, 1)]
    [InlineData(7, 2)]
    public void Step_LightsEveryLantern_WhenTheShipFliesByItself(int region, int seed)
    {
        var voyage = new Voyage(Region.All[region], new Random(seed));
        var time = 0f;
        while (!voyage.IsDone && time < 900)
        {
            voyage.Step(AutoPilot.Decide(voyage), Step);
            time += Step;
        }

        voyage.IsDone.Should().BeTrue();
        voyage.TakeEvents().Should().Contain(VoyageEvent.RegionDone);
        voyage.LastLine.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Step_KeepsTheLanternDark_WhileItHasGuards()
    {
        var voyage = new Voyage(Region.All[0], new Random(1));
        var lantern = voyage.Lanterns[1];
        voyage.CountGuards(lantern).Should().Be(3);

        voyage.Flight.Push(lantern.Flame + new Vector3(0, 0, 40));
        voyage.Step(default, Step);

        lantern.IsLit.Should().BeFalse();
    }

    [Fact]
    public void Step_LightsTheLanternSlowly_WhenTheShipPassesNearIt()
    {
        var voyage = new Voyage(Region.All[0], new Random(1));
        var lantern = voyage.Lanterns[0];
        voyage.Flight.Push(lantern.Flame + new Vector3(0, 0, 40));

        voyage.Step(default, Step);
        voyage.Step(default, Step);

        lantern.IsLit.Should().BeTrue();
        lantern.Warmth.Should().BeLessThan(0.05f);
        voyage.TakeEvents().Should().Contain(VoyageEvent.Lit);
        voyage.Next.Should().NotBe(lantern);
    }

    [Fact]
    public void Step_CollectsAMote_AndFillsTheBoost()
    {
        var voyage = new Voyage(Region.All[0], new Random(1));
        for (var i = 0; i < 120; i++)
        {
            voyage.Step(new Controls(0, 0.2f, true, false, false), Step);
        }

        var boost = voyage.Flight.Boost;
        var found = voyage.MotesFound;
        voyage.Flight.Push(voyage.Motes[^1]);
        voyage.Step(default, Step);

        voyage.MotesFound.Should().Be(found + 1);
        voyage.Flight.Boost.Should().BeGreaterThan(boost + 0.1f);
    }

    [Fact]
    public void Step_BringsTheShipBack_WhenTheShieldIsGone()
    {
        var voyage = new Voyage(Region.All[4], new Random(1));
        var lantern = voyage.Lanterns[1];
        var hasFainted = false;
        for (var i = 0; i < 60 * 240 && !hasFainted; i++)
        {
            // flies into each dark shot, or stays among the guards until one comes
            voyage.Flight.Push(voyage.FoeShots.Count > 0 ? voyage.FoeShots[0].Position : lantern.Flame + new Vector3(0, 40, 60));
            voyage.Step(new Controls(0, 0, false, true, false), Step);
            hasFainted = voyage.TakeEvents().Contains(VoyageEvent.Fainted);
        }

        hasFainted.Should().BeTrue();
        for (var i = 0; i < 150; i++)
        {
            voyage.Step(default, Step);
        }

        voyage.Shield.Should().Be(Voyage.MaxShield);
        voyage.Dark.Should().Be(0);
        Vector3.Distance(voyage.Flight.Position, lantern.Flame).Should().BeGreaterThan(400);
    }

    [Fact]
    public void Step_ThrowsAShotAside_WhenTheShipRolls()
    {
        var voyage = new Voyage(Region.All[4], new Random(1));
        while (voyage.FoeShots.Count == 0)
        {
            voyage.Flight.Push(voyage.Lanterns[1].Flame + new Vector3(0, 40, 60));
            voyage.Step(default, Step);
        }

        voyage.Flight.Push(voyage.FoeShots[0].Position);
        voyage.Step(new Controls(0, 0, false, false, false, true), Step);

        voyage.FoeShots.Should().BeEmpty();
        voyage.Shield.Should().Be(Voyage.MaxShield);
        voyage.TakeEvents().Should().Contain([VoyageEvent.Rolled, VoyageEvent.Dodged]);
    }

    [Fact]
    public void Step_SendsTheLightToTheSight_WhenThePilotAims()
    {
        var voyage = new Voyage(Region.All[0], new Random(1));
        var eye = voyage.Flight.Position - (voyage.Flight.Forward * 21) + new Vector3(0, 6, 0);
        // looks far to the side, where the ship never aims by itself
        var way = Vector3.Normalize(voyage.Flight.Forward + (voyage.Flight.World.Right * 0.7f) + new Vector3(0, 0.2f, 0));

        voyage.Step(new Controls(0, 0, false, true, true, Sight: new Sight(eye, way)), Step);

        voyage.Target.Should().BeNull();
        voyage.Shots.Should().HaveCount(2);
        voyage.Shots.Should().OnlyContain(shot => Vector3.Dot(Vector3.Normalize(shot.Velocity), way) > 0.995f);
    }

    [Fact]
    public void Step_LetsTheSightHitAFoe_ThatIsNotAheadOfTheShip()
    {
        var voyage = new Voyage(Region.All[0], new Random(1));
        var lantern = voyage.Lanterns[1];
        var hits = 0;
        for (var i = 0; i < 60 * 20 && hits == 0; i++)
        {
            voyage.Flight.Push(lantern.Flame + new Vector3(0, 90, 0));
            var eye = voyage.Flight.Position + new Vector3(0, 6, 0);
            var foe = voyage.Foes.MinBy(foe => Vector3.Dot(Vector3.Normalize(foe.Position - eye), voyage.Flight.Forward))!;
            var spot = foe.Position + (foe.Velocity * Vector3.Distance(foe.Position, eye) / 430);
            voyage.Step(new Controls(0, 0, false, true, true, Sight: new Sight(eye, Vector3.Normalize(spot - eye))), Step);
            hits += voyage.TakeEvents().Count(happened => happened == VoyageEvent.FoeHit);
        }

        hits.Should().BePositive();
    }

    [Fact]
    public void Step_LetsTheThiefFlee_ButNeverOutOfReach()
    {
        var voyage = new Voyage(Region.All[0], new Random(1));
        var thief = voyage.Foes.Single(foe => foe.Kind == FoeKind.Thief);
        var lantern = voyage.Lanterns[thief.Lantern];
        voyage.Flight.Push(thief.Position + new Vector3(0, 0, 150));
        for (var i = 0; i < 60 * 20; i++)
        {
            // follows it without a shot
            voyage.Step(AutoPilot.Decide(voyage) with { IsFiring = false }, Step);
            Vector3.Distance(thief.Position, lantern.Foot).Should().BeLessThan(900);
        }

        thief.IsAwake.Should().BeTrue();
        Vector3.Distance(thief.Position, voyage.Flight.Position).Should().BeLessThan(700);
        voyage.CountGuards(lantern).Should().Be(2);
    }

    [Theory]
    [InlineData(5, BossKind.Serpent)]
    [InlineData(6, BossKind.Giant)]
    [InlineData(7, BossKind.Nest)]
    public void Boss_StaysOverTheGround_AndKeepsItsParts(int region, BossKind kind)
    {
        var voyage = new Voyage(Region.All[region], new Random(1));
        var boss = voyage.Boss!;
        boss.Kind.Should().Be(kind);
        boss.GetHealth().Should().Be(1);
        for (var i = 0; i < 60 * 60; i++)
        {
            boss.Step(voyage.Land, Step);
            boss.Knots.Should().OnlyContain(knot => knot.Position.Y > voyage.Land.GetFloor(new Vector2(knot.Position.X, knot.Position.Z)));
        }
    }

    [Fact]
    public void Motes_StandOverTheGround_InEachRegion()
    {
        foreach (var region in Region.All)
        {
            var voyage = new Voyage(region, new Random(4));
            voyage.Motes.Should().OnlyContain(mote => mote.Y > voyage.Land.GetFloor(new Vector2(mote.X, mote.Z)) + 8);
        }
    }
}
