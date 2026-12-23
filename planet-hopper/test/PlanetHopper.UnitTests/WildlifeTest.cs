using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

public class WildlifeTest
{
    private const float Elapsed = 1 / 60f;

    private static readonly BoundingBox[] s_ground = [new(new Vector3(-10, -1, -10), new Vector3(10, 0, 10))];

    private readonly List<AdventureEventKind> _events = [];

    [Fact]
    public void Bubble_LiftsACreature_AndASpinPopsIt()
    {
        var (wildlife, hero) = Create(CreatureKind.Grumble, new Vector3(1, 0, -6));
        Run(wildlife, hero, 40, new Orders(default, false, false, false, true));
        var creature = wildlife.Creatures.Should().ContainSingle().Subject;
        creature.State.Should().Be(CreatureState.Bubbled);
        creature.Position.Y.Should().BeGreaterThan(0.3f);

        hero.Place(creature.Position with { Y = 0 } + new Vector3(0, 0, 1.8f));
        Run(wildlife, hero, 20, new Orders(default, false, false, true));

        wildlife.Creatures.Should().BeEmpty();
        _events.Should().Contain(AdventureEventKind.CreatureDefeated);
    }

    [Fact]
    public void Bubble_LetsTheCreatureGo_WhenNobodyPopsIt()
    {
        var (wildlife, hero) = Create(CreatureKind.Puffcap, new Vector3(0, 0, -8));
        Run(wildlife, hero, 40, new Orders(default, false, false, false, true));
        wildlife.Creatures[0].State.Should().Be(CreatureState.Bubbled);

        Run(wildlife, hero, 330, default);

        wildlife.Creatures[0].State.Should().NotBe(CreatureState.Bubbled);
        wildlife.Creatures[0].Position.Y.Should().Be(0);
    }

    [Fact]
    public void Spin_HitsOnce_AndTwoSpinsBeatAGrumble()
    {
        var (wildlife, hero) = Create(CreatureKind.Grumble, new Vector3(0, 0, -1.8f));
        Run(wildlife, hero, 30, new Orders(default, false, false, true));
        wildlife.Creatures[0].Health.Should().Be(1);

        hero.Place(wildlife.Creatures[0].Position with { Y = 0 } + new Vector3(0, 0, 1.8f));
        Run(wildlife, hero, 60, new Orders(default, false, false, true));
        wildlife.Creatures.Should().BeEmpty();
    }

    [Fact]
    public void Jump_OnACreature_BouncesTheHero()
    {
        var (wildlife, hero) = Create(CreatureKind.Puffcap, new Vector3(0, 0, 0));
        hero.Place(new Vector3(0, 3, 0));
        var top = 0f;
        var hurt = 0;
        for (var i = 0; i < 60; i++)
        {
            hero.Update(default, s_ground, Elapsed);
            hurt += wildlife.Update(hero, false, s_ground, Elapsed) is null ? 0 : 1;
            top = MathF.Max(top, hero.Velocity.Y);
        }

        top.Should().BeGreaterThan(5);
        hurt.Should().Be(0);
        wildlife.Creatures.Should().BeEmpty();
    }

    [Fact]
    public void Grumble_ComesToTheHero_AndStaysOnTheIsland()
    {
        var (wildlife, hero) = Create(CreatureKind.Grumble, new Vector3(5, 0, 0));
        Run(wildlife, hero, 120, default).Should().BeTrue("it reaches a hero that does not move");

        Vector3.Distance(wildlife.Creatures[0].Position, hero.Position).Should().BeGreaterThan(0.75f, "it must not hide the hero");

        // calls it over the edge
        hero.Place(new Vector3(12, 0, 0));
        for (var i = 0; i < 600; i++)
        {
            wildlife.Update(hero, false, s_ground, Elapsed);
            wildlife.Creatures[0].Position.X.Should().BeLessThan(10);
            wildlife.Creatures[0].Position.Y.Should().Be(0);
        }
    }

    [Fact]
    public void Spore_HurtsTheHero_UnlessItSpins()
    {
        var (wildlife, hero) = Create(CreatureKind.Puffcap, new Vector3(0, 0, -8));
        Run(wildlife, hero, 300, default).Should().BeTrue();

        (wildlife, hero) = Create(CreatureKind.Puffcap, new Vector3(0, 0, -8));
        Run(wildlife, hero, 300, new Orders(default, false, false, true)).Should().BeFalse();
    }

    [Theory]
    [InlineData(PlanetKind.Rust)]
    [InlineData(PlanetKind.Gale)]
    [InlineData(PlanetKind.Moon)]
    [InlineData(PlanetKind.Snow)]
    [InlineData(PlanetKind.Sea)]
    public void Creatures_AndCrates_StandOnTheIslands(PlanetKind planet)
    {
        var adventure = new Adventure(new Random(1), null, planet);
        adventure.Crates.Should().OnlyContain(crate => Wildlife.FindGround(adventure.Course.Solids, crate) == crate.Y);
        adventure.Crates.Should().NotContain(crate => adventure.Course.Solids.Any(solid =>
            solid.Contains(crate + new Vector3(0, 0.5f, 0)) != ContainmentType.Disjoint));
        Wildlife.FindGround(adventure.Course.Solids, adventure.Course.Stall + new Vector3(0, 0, 1.4f)).Should().Be(adventure.Course.Stall.Y);

        adventure.Wildlife.Creatures.Should().OnlyContain(creature => adventure.FindGround(creature.Home) == creature.Home.Y);
        adventure.Wildlife.Creatures.Should().OnlyContain(creature => !adventure.Solids.Any(solid =>
            solid.Contains(creature.Center) != ContainmentType.Disjoint));
    }

    [Fact]
    public void Hero_ComesBackWithFullHealth_AfterTheLastHit()
    {
        var adventure = new Adventure(new Random(1));
        var hits = 0;
        var fainted = false;
        for (var i = 0; i < 60 * 60 && !fainted; i++)
        {
            // keeps the hero next to the first grumble
            adventure.Hero.Place(adventure.Wildlife.Creatures[0].Position + new Vector3(0.5f, 0, 0));
            adventure.Update(default, Elapsed);
            var events = adventure.TakeEvents();
            hits += events.Count(item => item.Kind == AdventureEventKind.Hurt);
            fainted = events.Any(item => item.Kind == AdventureEventKind.Fainted);
        }

        fainted.Should().BeTrue();
        hits.Should().Be(Backpack.StartHealth, "the shield leaves time between two hits");
        adventure.Health.Should().Be(Backpack.StartHealth);
    }

    private (Wildlife Wildlife, Hero Hero) Create(CreatureKind kind, Vector3 home)
    {
        return (new Wildlife([new Creature(kind, home)], (item, _) => _events.Add(item)), new Hero(Vector3.Zero));
    }

    private static bool Run(Wildlife wildlife, Hero hero, int count, Orders orders)
    {
        var isHurt = false;
        for (var i = 0; i < count; i++)
        {
            hero.Update(orders, s_ground, Elapsed);
            isHurt |= wildlife.Update(hero, orders.IsBubblePressed, s_ground, Elapsed) is not null;
        }

        return isHurt;
    }
}
