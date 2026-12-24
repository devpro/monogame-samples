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

    private static Tale Load(Chapter chapter, float distance, int seed = 1)
    {
        var tale = new Tale(new Random(seed), new TaleData
        {
            Chapter = chapter,
            Flags = ["Met", Tale.KnowsTolla],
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
