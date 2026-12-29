using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace LanternSky.UnitTests;

public class ErrandTest
{
    private const float Step = 1 / 60f;

    private static readonly Vector3 s_flame = new(0, 100, 0);
    private readonly List<VoyageEvent> _events = [];
    private readonly Land _land = new(Region.All[0]);

    [Fact]
    public void Regions_AskForDifferentThings()
    {
        var plans = Region.All.Select(region => string.Join(' ', region.Lanterns.Select(plan => $"{plan.Errand}/{plan.Boss}/{plan.Thieves > 0}"))).ToList();

        plans.Should().OnlyHaveUniqueItems();
        Region.All.SelectMany(region => region.Lanterns).Select(plan => plan.Errand).Distinct().Should().BeEquivalentTo(Enum.GetValues<ErrandKind>());
    }

    [Fact]
    public void Race_StartsAgain_WhenTheNextRingFades()
    {
        var race = new Errand(ErrandKind.Race, 0, s_flame, [new(100, 100, 0), new(300, 100, 0), new(500, 100, 0)]);
        Stay(race, new Vector3(100, 100, 0), Step);
        race.Count.Should().Be(1);

        Stay(race, new Vector3(200, 100, 0), 12);
        race.Count.Should().Be(0);
        _events.Should().Contain(VoyageEvent.ErrandLost);

        foreach (var ring in race.Spots)
        {
            Stay(race, ring, Step);
        }

        race.IsDone.Should().BeTrue();
    }

    [Fact]
    public void Carry_LosesTheFlame_InTheRain()
    {
        var carry = new Errand(ErrandKind.Carry, 0, s_flame, [new(600, 100, 0)]);
        Stay(carry, new Vector3(600, 100, 0), Step);
        carry.IsCarrying.Should().BeTrue();
        carry.GetGoal(Vector3.Zero).Should().Be(s_flame);

        carry.Shake();
        Stay(carry, new Vector3(300, 100, 0), 18);
        carry.IsCarrying.Should().BeFalse();

        Stay(carry, new Vector3(600, 100, 0), Step);
        Stay(carry, s_flame, Step);
        carry.IsDone.Should().BeTrue();
    }

    [Fact]
    public void Escort_WaitsForTheShip()
    {
        var escort = new Errand(ErrandKind.Escort, 0, s_flame, [new(600, 100, 0), new(300, 100, 100)]);
        Stay(escort, s_flame, 3);
        escort.Guide.Should().Be(new Vector3(600, 100, 0));

        Stay(escort, new Vector3(560, 100, 0), 0.5f);
        var place = escort.Guide;
        Stay(escort, new Vector3(-600, 100, 0), 3);
        Vector3.Distance(new Vector3(place.X, 0, place.Z), new Vector3(escort.Guide.X, 0, escort.Guide.Z)).Should().BeLessThan(1);

        for (var i = 0; i < 60 * 40 && !escort.IsDone; i++)
        {
            Stay(escort, escort.Guide - new Vector3(0, 0, 90), Step);
        }

        escort.IsDone.Should().BeTrue();
    }

    [Fact]
    public void Wake_NeedsLightOnEachBud()
    {
        var wake = new Errand(ErrandKind.Wake, 0, s_flame, [new(100, 0, 0), new(200, 0, 0)]);
        Stay(wake, s_flame, Step);
        for (var i = 0; i < 6; i++)
        {
            wake.IsDone.Should().BeFalse();
            wake.Hit(_ => true, _events).Should().BeTrue();
        }

        wake.IsDone.Should().BeTrue();
        wake.Hit(_ => true, _events).Should().BeFalse();
    }

    [Fact]
    public void Hold_CoolsDown_WhenTheShipLeaves()
    {
        var hold = new Errand(ErrandKind.Hold, 0, s_flame, []);
        Stay(hold, s_flame, 10);
        var share = hold.Share;
        Stay(hold, new Vector3(700, 100, 0), 5);
        hold.Share.Should().BeInRange(0.1f, share - 0.05f);

        Stay(hold, s_flame, 20);
        hold.IsDone.Should().BeTrue();
    }

    private void Stay(Errand errand, Vector3 ship, float time)
    {
        for (var left = time; left > 0; left -= Step)
        {
            errand.Step(ship, _land, Step, _events);
        }
    }
}
