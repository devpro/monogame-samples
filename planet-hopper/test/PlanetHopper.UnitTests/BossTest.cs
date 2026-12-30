using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

public class BossTest
{
    private const float Elapsed = 1 / 60f;

    private static readonly BoundingBox[] s_ground = [new(new Vector3(-50, -1, -50), new Vector3(50, 0, 50))];

    private readonly List<AdventureEventKind> _events = [];

    [Fact]
    public void Boss_Sleeps_UntilTheHeroLands()
    {
        var adventure = new Adventure(new Random(1));
        Run(adventure, 300, _ => default);
        GetState(adventure).Should().Be(GrandmossState.Asleep);

        adventure.Hero.Place(new Vector3(0, 0, -76));
        Run(adventure, 2, _ => default);
        adventure.Boss!.IsAwake.Should().BeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Wave_HurtsAHero_ThatStaysOnTheGround(bool canJump)
    {
        // is alone with the boss, because another creature would hurt the hero too
        var wildlife = new Wildlife([], (_, _) => { });
        var boss = new Grandmoss(Vector3.Zero, wildlife, (item, _) => _events.Add(item));
        var hero = new Hero(new Vector3(0, 0, 9));
        var hurts = 0;
        for (var i = 0; i < 5 * 60; i++)
        {
            var gap = boss.Waves.Select(wave => Vector3.Distance(hero.Position, wave.Center) - wave.Radius).FirstOrDefault(-1);
            var isNear = canJump && hero.IsGrounded && gap is > 0 and < 1.7f;
            hero.Update(new Orders(default, isNear, isNear || hero.Velocity.Y > 0), s_ground, Elapsed);
            hurts += boss.Update(hero, s_ground, Elapsed) is null ? 0 : 1;
        }

        _events.Should().Contain(AdventureEventKind.Stomp);
        (hurts > 0).Should().Be(!canJump);
    }

    [Fact]
    public void TwoJumps_FromTheGround_DoNotReachTheFlowers()
    {
        var hero = new Hero(new Vector3(0, 0, 8));
        var top = 0f;
        for (var i = 0; i < 90; i++)
        {
            var isSecond = !hero.IsGrounded && hero.Velocity.Y < 0.5f && i < 40;
            hero.Update(new Orders(default, i == 0 || isSecond, i < 60), s_ground, Elapsed);
            top = MathF.Max(top, hero.Position.Y);
        }

        top.Should().BeInRange(3.8f, Grandmoss.Height - 0.3f);
    }

    [Fact]
    public void Flowers_AreLostOneByOne_ThenTheBossIsCalm()
    {
        var adventure = Wake();
        for (var i = 0; i < Boss.MaxHealth; i++)
        {
            // waits, because the boss cannot be hit twice in a row
            Run(adventure, 130, _ => default);
            adventure.Hero.Place(adventure.Boss!.Position + new Vector3(0, Grandmoss.Height + 0.5f, 0));
            Run(adventure, 20, _ => default);
            adventure.Boss!.Health.Should().Be(Boss.MaxHealth - 1 - i);
        }

        GetState(adventure).Should().Be(GrandmossState.Calm);
        adventure.Wildlife.Creatures.Should().NotContain(creature => creature.IsMinion);
        _events.Count(item => item == AdventureEventKind.BossCalmed).Should().Be(1);
    }

    [Fact]
    public void Boss_NeverHidesTheHero_FromTheCamera()
    {
        var adventure = new Adventure(new Random(1));
        // stands behind the boss, as the camera sees it
        adventure.Hero.Place(adventure.Boss!.Position - new Vector3(0, 0, Grandmoss.Radius + 1.5f));
        var camera = new FollowCamera(adventure.Hero.Position);
        var last = camera.Position;
        for (var i = 0; i < 90; i++)
        {
            camera.Update(adventure.Hero, Vector2.Zero, adventure.Solids, Elapsed, adventure.Boss!.Bounds!.Value);
            Vector3.Distance(camera.Position, last).Should().BeLessThan(0.7f, "a view that jumps is tiring");
            last = camera.Position;
        }

        var ray = new Ray(camera.Focus, Vector3.Normalize(camera.Position - camera.Focus));
        ray.Intersects(adventure.Boss!.Bounds!.Value).Should().BeNull();
        Vector3.Distance(camera.Focus, camera.Position).Should().BeGreaterThan(6, "the hero must stay small");
    }

    [Fact]
    public void Ship_WaitsForACalmBoss()
    {
        var adventure = new Adventure(new Random(1));
        adventure.Hero.Place(adventure.Course.Goal + new Vector3(0, 0, 2.2f));
        Run(adventure, 5, _ => default);

        adventure.IsAtShip.Should().BeTrue();
        adventure.IsWon.Should().BeFalse();
    }

    [Fact]
    public void Drone_MakesTheBossLookAway()
    {
        var backpack = new Backpack { Purse = 25 };
        backpack.Buy(OfferKind.Drone);
        var adventure = Wake(backpack);
        adventure.Hero.Place(new Vector3(9, 0, -80));
        // sends the drone to the other side, then goes back
        Run(adventure, 1, _ => new Orders(default, false, false, false, false, true));
        var drone = adventure.Wildlife.Drone!;
        adventure.Hero.Place(new Vector3(-9, 0, -80));
        Run(adventure, 60, _ => default);

        var boss = adventure.Boss!;
        MathF.Sign(boss.Position.X).Should().Be(MathF.Sign(drone.Position.X));
        backpack.Drone.Uses.Should().Be(1);
    }

    private static GrandmossState GetState(Adventure adventure)
    {
        return ((Grandmoss)adventure.Boss!).State;
    }

    private Adventure Wake(Backpack? backpack = null)
    {
        var adventure = new Adventure(new Random(1), backpack);
        adventure.Hero.Place(new Vector3(0, 0, -76));
        Run(adventure, 1, _ => default);
        return adventure;
    }

    private void Run(Adventure adventure, int count, Func<int, Orders> getOrders)
    {
        for (var i = 0; i < count; i++)
        {
            adventure.Update(getOrders(i), Elapsed);
            _events.AddRange(adventure.TakeEvents().Select(item => item.Kind));
        }
    }
}
