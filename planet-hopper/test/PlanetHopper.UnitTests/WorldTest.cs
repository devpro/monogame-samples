using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Checks the idea of each world, apart from the way to the ship.
/// </summary>
public class WorldTest
{
    private const float Elapsed = 1 / 60f;

    private readonly List<AdventureEvent> _events = [];

    [Theory]
    [MemberData(nameof(LevelTest.Kinds), MemberType = typeof(LevelTest))]
    public void Hero_IsSafe_BeforeItsFirstMove(LevelKind level)
    {
        var adventure = new Adventure(new Random(1), null, level);

        Run(adventure, 20 * 60, default);

        _events.Should().NotContain(item => item.Kind == AdventureEventKind.Hurt || item.Kind == AdventureEventKind.Fall);
    }

    [Fact]
    public void Swimmer_Rises_WhileTheKeyIsHeld_AndSinksWithoutIt()
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.FirstDive);
        var place = new Vector3(0, -9, -10);
        adventure.Hero.Place(place);
        Run(adventure, 45, new Orders(default, false, true));
        var high = adventure.Hero.Position.Y;
        Run(adventure, 45, default);

        adventure.Hero.IsSwimming.Should().BeTrue();
        high.Should().BeGreaterThan(place.Y + 2);
        adventure.Hero.Position.Y.Should().BeLessThan(high);
        _events.Should().NotContain(item => item.Kind == AdventureEventKind.Fall);
    }

    [Fact]
    public void Gate_Opens_WhenAllItsBellsRing()
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.BellGates);
        var gate = adventure.Course.Gates[1];
        foreach (var bell in gate.Bells)
        {
            gate.IsOpen.Should().BeFalse();
            adventure.Hero.Place(bell.Position + new Vector3(0, -0.7f, 1.5f));
            Run(adventure, 60, new Orders(default, false, true, true));
        }

        Run(adventure, 5 * 60, default);

        gate.IsOpen.Should().BeTrue();
        gate.IsSolid.Should().BeFalse();
        _events.Count(item => item.Kind == AdventureEventKind.Bell).Should().Be(gate.Bells.Count);
        _events.Should().ContainSingle(item => item.Kind == AdventureEventKind.GateOpen);
    }

    [Fact]
    public void Moons_Change_OnlyOnAJumpFromTheGround()
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.TwinMoons);
        Run(adventure, 30, default);
        var isAmber = adventure.Course.IsAmberMoon;

        Run(adventure, 1, new Orders(default, true, true));
        Run(adventure, 10, new Orders(default, false, true));
        adventure.Course.IsAmberMoon.Should().Be(!isAmber);

        // jumps again in the air, which must not take the next stone away
        Run(adventure, 1, new Orders(default, true, true));
        Run(adventure, 5, new Orders(default, false, true));

        adventure.Course.IsAmberMoon.Should().Be(!isAmber);
        adventure.Course.MoonStones.Should().OnlyContain(stone => stone.IsSolid == (stone.IsAmber != isAmber));
    }

    [Fact]
    public void Ferry_CarriesTheHero()
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.FerryRoad);
        var ferry = adventure.Course.Ferries[0];
        adventure.Hero.Place(ferry.Top);
        var place = ferry.Top;

        Run(adventure, 150, default);

        Vector3.Distance(ferry.Top, place).Should().BeGreaterThan(1);
        adventure.Hero.IsGrounded.Should().BeTrue();
        Vector3.Distance(adventure.Hero.Position, ferry.Top).Should().BeLessThan(0.3f);
    }

    [Fact]
    public void Geyser_ThrowsTheHero_OnlyWhenItBlows()
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.GeyserField);
        var geyser = adventure.Course.Geysers[0];
        adventure.Hero.Place(geyser.Position);
        for (var i = 0; i < 10 * 60 && !geyser.IsBlowing; i++)
        {
            adventure.Hero.Position.Y.Should().BeLessThan(geyser.Position.Y + 0.1f);
            Run(adventure, 1, default);
        }

        Run(adventure, 30, default);

        adventure.Hero.Position.Y.Should().BeGreaterThan(geyser.Position.Y + 4);
        _events.Should().ContainSingle(item => item.Kind == AdventureEventKind.Geyser);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Snowball_BreaksOnASpin_AndHurtsWithoutIt(bool isSpinning)
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.SnowballSlope);
        for (var i = 0; i < 20 * 60 && !adventure.Course.Snowballs.Any(ball => ball.Size >= 1); i++)
        {
            Run(adventure, 1, default);
        }

        // stands right under the first ball
        var next = adventure.Course.Snowballs.First(ball => ball.Size >= 1);
        adventure.Hero.Place(next.Position + new Vector3(0, -Snowball.Radius, 1.8f));
        for (var i = 0; i < 60 && !_events.Any(item => item.Kind == AdventureEventKind.SnowballBroken); i++)
        {
            Run(adventure, 1, new Orders(default, false, false, isSpinning));
        }

        _events.Should().Contain(item => item.Kind == AdventureEventKind.SnowballBroken);
        _events.Any(item => item.Kind == AdventureEventKind.Hurt).Should().Be(!isSpinning);
    }

    [Fact]
    public void Tide_TakesTheRafts_UpAndDown()
    {
        var adventure = new Adventure(new Random(1), null, LevelKind.SlowTide);
        var raft = adventure.Course.Rafts[0];
        var heights = new List<float>();
        for (var i = 0; i < 40; i++)
        {
            Run(adventure, 60, default);
            heights.Add(raft.Top.Y);
        }

        (heights.Max() - heights.Min()).Should().BeGreaterThan(2);
    }

    private void Run(Adventure adventure, int count, Orders orders)
    {
        for (var i = 0; i < count; i++)
        {
            adventure.Update(orders, Elapsed);
            _events.AddRange(adventure.TakeEvents());
        }
    }
}
