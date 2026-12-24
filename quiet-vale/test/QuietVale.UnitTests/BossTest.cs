using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class BossTest
{
    [Fact]
    public void Bosses_FightInTheirOwnWay()
    {
        var choirmaster = Watch(Chapter.TheChoirmaster);
        var warden = Watch(Chapter.TheWarden);

        choirmaster.Should().Contain([FoeMove.Fan, FoeMove.Strike]);
        warden.Should().Contain([FoeMove.Charge, FoeMove.Swing, FoeMove.Smash]);
        warden.Should().NotIntersectWith(choirmaster);
        Watch(Chapter.TheCaptain).Should().Contain([FoeMove.Harpoon, FoeMove.Whirl]).And.NotContain([FoeMove.Charge, FoeMove.Fan, FoeMove.Split]);
        Watch(Chapter.TheFirst).Should().BeEquivalentTo([FoeMove.Waltz, FoeMove.Leap, FoeMove.Rays]);
    }

    [Theory]
    [InlineData(FighterKind.Choirmaster, false)]
    [InlineData(FighterKind.Choirmaster, true)]
    [InlineData(FighterKind.Shade, false)]
    [InlineData(FighterKind.Shade, true)]
    public void Step_BringsABlow_ThatADashAvoids(FighterKind kind, bool isDashing)
    {
        var tale = Load(kind == FighterKind.Shade ? Chapter.TheDeep : Chapter.TheChoirmaster, 8);
        var foe = tale.Foes.First(other => other.Kind == kind);
        foreach (var other in tale.Foes.Where(other => other != foe))
        {
            other.Health = 0;
            other.IsAngry = false;
        }

        tale.Hero.Position = foe.Position + new Vector2(0, 6);
        tale.Neve.Position = tale.Hero.Position + new Vector2(12, 0);
        foe.IsAngry = true;
        foe.Attack = FoeMove.Step;
        foe.Enter(FighterState.Prepare, 0.3f);
        tale.TakeEvents();
        for (var i = 0; i < 70; i++)
        {
            // waits until the blow is about to land, as a person does
            var isLate = foe is { State: FighterState.Prepare, Attack: FoeMove.Strike } && foe.StateTime > 0.55f;
            Step(tale, new Orders(isDashing && isLate ? new Vector2(1, 0) : Vector2.Zero, IsDashing: isDashing && isLate));
        }

        tale.TakeEvents().Any(item => item.Kind == TaleEventKind.Hit && item.Actor == tale.Hero).Should().Be(!isDashing);
    }

    [Fact]
    public void Waltz_HasThreeBlows_AndThenARest()
    {
        var tale = Load(Chapter.TheFirst, 3);
        var boss = tale.Boss!;
        boss.Beat = 0;
        boss.Attack = FoeMove.Waltz;
        boss.Enter(FighterState.Prepare, 0.5f);

        var blows = 1 + GetMoves(tale, 130, new Orders()).TakeWhile(move => move == FoeMove.Waltz).Count();

        blows.Should().Be(3);
        boss.State.Should().Be(FighterState.Recover);
        boss.StateDuration.Should().BeGreaterThan(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Rays_SpareTheOneWhoWalksAlong(bool isLate)
    {
        Shine(false, 5).Should().BeGreaterThan(0);
        foreach (var distance in new[] { 2.5f, 5, 7 })
        {
            Shine(true, distance).Should().Be(0, $"one walks faster than the light at {distance}");
        }

        int Shine(bool isWalking, float distance)
        {
            var tale = Load(Chapter.TheFirst, distance, 1, isLate);
            var boss = tale.Boss!;
            // fights in the middle of the place, as the rules do before the rays come
            boss.Position = tale.Land.Arena;
            tale.Hero.Position = boss.Position + new Vector2(0, distance);
            tale.GetRays(boss).Should().HaveCount(isLate ? 3 : 2);
            var way = tale.Hero.Position - boss.Position;
            boss.Ray = MathF.Atan2(way.Y, way.X) + (MathHelper.Pi / tale.GetRays(boss).Count());
            boss.Attack = FoeMove.Rays;
            boss.Enter(FighterState.Prepare, 0.4f);
            tale.TakeEvents();
            while (boss.State is FighterState.Prepare or FighterState.Dash)
            {
                var away = Vector2.Normalize(tale.Hero.Position - boss.Position);
                // corrects the way as a person does, because the side of a circle leads away from it
                var side = (new Vector2(-away.Y, away.X) * boss.RaySide) + (away * (distance - Vector2.Distance(tale.Hero.Position, boss.Position)));
                // walks with the light, and only as far as it goes
                var angle = MathF.Atan2(away.Y, away.X) - boss.Ray + (MathHelper.Pi / tale.GetRays(boss).Count());
                Step(tale, new Orders(isWalking && MathHelper.WrapAngle(angle) * boss.RaySide < 0 ? side : Vector2.Zero));
            }

            return tale.TakeEvents().Count(item => item.Kind == TaleEventKind.Hit && item.Actor == tale.Hero);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Leap_ComesDownWhereTheHeroStood(bool isWalking)
    {
        var tale = Load(Chapter.TheFirst, 10);
        var boss = tale.Boss!;
        boss.Attack = FoeMove.Leap;
        boss.Enter(FighterState.Prepare, 0.8f);
        tale.TakeEvents();
        while (boss.State is FighterState.Prepare or FighterState.Dash)
        {
            Step(tale, new Orders(isWalking && boss.State == FighterState.Dash ? new Vector2(1, 0) : Vector2.Zero));
        }

        boss.State.Should().Be(FighterState.Recover);
        tale.TakeEvents().Any(item => item.Kind == TaleEventKind.Hit && item.Actor == tale.Hero).Should().Be(!isWalking);
    }

    [Fact]
    public void Harpoon_PullsTheHeroNear_UnlessTheShieldIsUp()
    {
        Throw(new Orders()).Should().BeLessThan(3.5f);
        Throw(new Orders(IsBlocking: true)).Should().BeGreaterThan(8);

        static float Throw(Orders orders)
        {
            var tale = Load(Chapter.TheCaptain, 11);
            var boss = tale.Boss!;
            boss.Attack = FoeMove.Harpoon;
            boss.Enter(FighterState.Prepare, 0.6f);
            for (var i = 0; i < 95; i++)
            {
                Step(tale, orders);
            }

            return Vector2.Distance(boss.Position, tale.Hero.Position);
        }
    }

    [Fact]
    public void Harpoon_LeavesTheTimeToGetAwayAfterThePull()
    {
        var tale = Load(Chapter.TheCaptain, 11);
        var boss = tale.Boss!;
        boss.Attack = FoeMove.Harpoon;
        boss.Enter(FighterState.Prepare, 0.6f);
        for (var i = 0; i < 200 && tale.Hero.State != FighterState.Stunned; i++)
        {
            tale.Step(new Orders(), Player.Elapsed);
        }

        var health = tale.Hero.Health;
        while (boss.State == FighterState.Prepare)
        {
            tale.Step(new Orders(new Vector2(0, 1)), Player.Elapsed);
        }

        tale.Hero.Health.Should().Be(health);
    }

    [Fact]
    public void Wave_HasAGapNearTheHero()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var tale = Load(Chapter.TheCaptain, 10, seed);
            var boss = tale.Boss!;
            boss.Attack = FoeMove.Wave;
            boss.Enter(FighterState.Prepare, 0.1f);
            for (var i = 0; i < 30 && tale.Bolts.All(bolt => bolt.Kind != BoltKind.Wave); i++)
            {
                Step(tale, new Orders());
            }

            var line = tale.Bolts.Where(bolt => bolt.Kind == BoltKind.Wave).Select(bolt => bolt.Position.X).Order().ToList();
            line.Zip(line.Skip(1), (one, next) => (Middle: (one + next) / 2, Width: next - one))
                .Should().ContainSingle(gap => gap.Width > 4 && MathF.Abs(gap.Middle - tale.Hero.Position.X) < 6, $"the hero can walk to it, seed {seed}");
        }
    }

    [Fact]
    public void Whirl_TiresTheCaptain()
    {
        var tale = Load(Chapter.TheCaptain, 8);
        var boss = tale.Boss!;
        boss.Attack = FoeMove.Whirl;
        boss.Enter(FighterState.Prepare, 0.5f);
        for (var i = 0; i < 400 && !(boss.State == FighterState.Recover && boss.StateDuration > 2); i++)
        {
            Step(tale, new Orders());
        }

        boss.State.Should().Be(FighterState.Recover);
        boss.StateDuration.Should().BeGreaterThan(2, "it is the best time to strike");
    }

    [Fact]
    public void Listener_RepeatsTheMovesOfTheHero_InTheSameOrder()
    {
        var tale = Load(Chapter.TheListener, 2.4f);
        WaitUntilFree(tale);
        for (var i = 0; i < 300 && tale.Heard.Count < 3; i++)
        {
            Step(tale, new Orders(IsAttacking: true));
        }

        tale.Heard.Should().Equal(FoeMove.Strike, FoeMove.Strike, FoeMove.Sweep);
        GetMoves(tale, 240, new Orders()).Should().StartWith([FoeMove.Strike, FoeMove.Strike, FoeMove.Sweep]);
        tale.Heard.Should().BeEmpty();
    }

    [Fact]
    public void Listener_RepeatsASpell()
    {
        var tale = Load(Chapter.TheListener, 6);
        WaitUntilFree(tale);

        Step(tale, new Orders(Command: Command.Frost));

        tale.Heard.Should().Equal(FoeMove.Ring);
    }

    [Fact]
    public void Listener_HumsWhenTheHeroWaits()
    {
        var tale = Load(Chapter.TheListener, 6);

        GetMoves(tale, 600, new Orders()).Should().NotBeEmpty();
    }

    [Fact]
    public void Charge_MissesTheOneWhoStepsAside()
    {
        Charge(false).Should().BeGreaterThan(0);
        Charge(true).Should().Be(0);

        static int Charge(bool isDodging)
        {
            var tale = Load(Chapter.TheWarden, 9);
            var boss = tale.Boss!;
            boss.Attack = FoeMove.Charge;
            boss.Enter(FighterState.Prepare, 1);
            tale.TakeEvents();
            for (var i = 0; i < 120; i++)
            {
                // goes to the side once the way of the charge is chosen
                var side = isDodging && i is > 38 and < 90 ? new Vector2(1, 0) : Vector2.Zero;
                tale.Step(new Orders(side), Player.Elapsed);
                if (boss.State == FighterState.Recover)
                {
                    break;
                }
            }

            boss.State.Should().Be(FighterState.Recover, "the charge leaves time to strike back");
            return tale.TakeEvents().Where(item => item.Kind == TaleEventKind.Hit && item.Actor == tale.Hero).Sum(item => item.Amount);
        }
    }

    private static HashSet<FoeMove> Watch(Chapter chapter)
    {
        var moves = new HashSet<FoeMove>();
        foreach (var distance in new[] { 2.5f, 8 })
        {
            var tale = Load(chapter, distance);
            moves.UnionWith(GetMoves(tale, 2400, new Orders(), distance));
        }

        return moves;
    }

    private static List<FoeMove> GetMoves(Tale tale, int steps, Orders orders, float? distance = null)
    {
        var moves = new List<FoeMove>();
        var boss = tale.Boss!;
        for (var i = 0; i < steps; i++)
        {
            var (state, time) = (boss.State, boss.StateTime);
            if (distance is { } far && state == FighterState.Free)
            {
                tale.Hero.Position = boss.Position + new Vector2(0, far);
            }

            Step(tale, orders);
            if (boss.State == FighterState.Prepare && (state != FighterState.Prepare || boss.StateTime < time))
            {
                moves.Add(boss.Attack);
            }
        }

        return moves;
    }

    private static void WaitUntilFree(Tale tale)
    {
        for (var i = 0; i < 300 && tale.Boss!.State != FighterState.Free; i++)
        {
            Step(tale, new Orders());
        }
    }

    private static void Step(Tale tale, Orders orders)
    {
        tale.Hero.Health = tale.Hero.MaxHealth;
        tale.Step(orders, Player.Elapsed);
    }

    private static Tale Load(Chapter chapter, float distance, int seed = 1, bool isLate = false)
    {
        var tale = new Tale(new Random(seed), new TaleData
        {
            Chapter = chapter,
            Flags = isLate ? ["Met", "Truth", Tale.KnowsTolla] : ["Met", Tale.KnowsTolla],
            Level = 10,
            Stones = Enum.GetValues<StoneKind>().ToDictionary(stone => stone, _ => 0)
        });
        var boss = tale.Boss!;
        boss.IsAngry = true;
        boss.Enter(FighterState.Recover, 0.2f);
        tale.Hero.Position = boss.Position + new Vector2(0, distance);
        tale.Hero.Facing = new Vector2(0, -1);
        tale.Neve.Position = tale.Hero.Position + new Vector2(3, 3);
        return tale;
    }
}
