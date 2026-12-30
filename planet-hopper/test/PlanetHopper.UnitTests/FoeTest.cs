using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Checks how each foe of the worlds attacks, and what stops it.
/// </summary>
public class FoeTest
{
    private const float Elapsed = 1 / 60f;

    private static readonly BoundingBox[] s_ground = [new(new Vector3(-20, -1, -20), new Vector3(20, 0, 20))];

    private readonly List<AdventureEventKind> _events = [];

    [Fact]
    public void Tumbler_CurlsUp_ThenRollsStraight()
    {
        var (wildlife, hero) = Create(CreatureKind.Tumbler, new Vector3(0, 0, -5));
        var tumbler = wildlife.Creatures[0];
        RunUntil(wildlife, hero, () => tumbler.Rush > 0).Should().BeGreaterThan(0.8f, "it tells where it goes");
        var way = tumbler.Aim;

        // steps aside, which is the answer to a roll
        hero.Place(new Vector3(6, 0, 0));
        RunUntil(wildlife, hero, () => tumbler.Rush <= 0);

        tumbler.Position.Z.Should().BeGreaterThan(0);
        way.X.Should().BeApproximately(0, 0.01f);
        _events.Should().Contain(AdventureEventKind.Roll);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(MathHelper.Pi, true)]
    public void Shade_Comes_OnlyBehindTheBack(float heading, bool isComing)
    {
        var (wildlife, hero) = Create(CreatureKind.Shade, new Vector3(0, 0, -7));
        // turns the hero with a few small steps
        var isHurt = false;
        for (var i = 0; i < 300; i++)
        {
            var way = new Vector2(MathF.Sin(heading), -MathF.Cos(heading)) * 0.2f;
            hero.Update(new Orders(i < 40 ? way : default, false, false), s_ground, Elapsed);
            isHurt |= wildlife.Update(hero, false, s_ground, Elapsed) is not null;
        }

        isHurt.Should().Be(isComing);
    }

    [Fact]
    public void Curler_Slides_AndSweepsTheOthersAway()
    {
        List<Creature> creatures = [new(CreatureKind.Curler, new Vector3(0, 0, -1.8f)), new(CreatureKind.Puffcap, new Vector3(0, 0, -8))];
        var wildlife = new Wildlife(creatures, (item, _) => _events.Add(item));
        var hero = new Hero(Vector3.Zero);

        Run(wildlife, hero, 180, new Orders(default, false, false, true));

        wildlife.Creatures.Should().BeEmpty();
    }

    [Fact]
    public void Clam_StopsASpin_WhileItIsClosed()
    {
        var (wildlife, hero) = Create(CreatureKind.Clam, new Vector3(0, 0, -1.6f));
        var clam = wildlife.Creatures[0];
        Run(wildlife, hero, 20, new Orders(default, false, false, true));
        wildlife.Creatures.Should().ContainSingle();
        _events.Should().Contain(AdventureEventKind.Blocked);

        RunUntil(wildlife, hero, () => clam.Breath > 0.9f && clam.HitPause <= 0);
        Run(wildlife, hero, 20, new Orders(default, false, false, true));

        wildlife.Creatures.Should().BeEmpty();
    }

    [Fact]
    public void Flutter_DivesAtTheHero_AfterItHasTakenItsBreath()
    {
        var (wildlife, hero) = Create(CreatureKind.Flutter, new Vector3(0, 0, -6));

        RunUntil(wildlife, hero, () => _events.Contains(AdventureEventKind.Dive)).Should().BeInRange(1.5f, 5);
    }

    [Fact]
    public void Puffling_IsBeaten_OnlyWithoutItsSpikes()
    {
        var (wildlife, hero) = Create(CreatureKind.Puffling, new Vector3(0, 0, -4));
        var puffling = wildlife.Creatures[0];
        RunUntil(wildlife, hero, () => puffling.Rush > 0);
        puffling.IsArmored.Should().BeTrue();

        RunUntil(wildlife, hero, () => puffling.Rush <= 0);
        puffling.IsArmored.Should().BeFalse();
        hero.Place(puffling.Position with { Y = 0 } + new Vector3(0, 0, 1.4f));
        Run(wildlife, hero, 40, new Orders(default, false, false, true));

        wildlife.Creatures.Should().BeEmpty();
    }

    private (Wildlife Wildlife, Hero Hero) Create(CreatureKind kind, Vector3 home)
    {
        return (new Wildlife([new Creature(kind, home)], (item, _) => _events.Add(item)), new Hero(Vector3.Zero));
    }

    private static void Run(Wildlife wildlife, Hero hero, int count, Orders orders)
    {
        for (var i = 0; i < count; i++)
        {
            hero.Update(orders, s_ground, Elapsed);
            wildlife.Update(hero, orders.IsBubblePressed, s_ground, Elapsed);
        }
    }

    /// <summary>
    /// Waits for something to happen, and gives the time that it took.
    /// </summary>
    private static float RunUntil(Wildlife wildlife, Hero hero, Func<bool> isOver)
    {
        const int limit = 10 * 60;
        var count = 0;
        while (!isOver() && count < limit)
        {
            Run(wildlife, hero, 1, default);
            count++;
        }

        count.Should().BeLessThan(limit);
        return count * Elapsed;
    }
}
