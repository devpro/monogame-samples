using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace DungeonShooter.UnitTests;

public class BattleTest(ITestOutputHelper output)
{
    private const float Elapsed = 1 / 60f;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Levels_CanBeWon(int depth)
    {
        var (wins, stuck) = (0, 0);
        for (var seed = 1; seed <= 10; seed++)
        {
            var player = new Player();
            foreach (var kind in new[] { PickupKind.Repeater, PickupKind.Staff }.Take(depth - 1))
            {
                player.Take(kind);
            }

            var battle = new Battle(new Random(seed), depth, player);
            var bot = new Bot(battle);
            var time = 0f;
            for (; time < 240 && player.IsAlive && !battle.IsWon; time += Elapsed)
            {
                battle.Update(bot.Play(Elapsed), Elapsed);
                battle.Level.IsWall(Level.GetTile(player.Position)).Should().BeFalse();
            }

            wins += battle.IsWon ? 1 : 0;
            stuck += player.IsAlive && !battle.IsWon ? 1 : 0;
            output.WriteLine($"depth {depth} seed {seed}: {(battle.IsWon ? "won" : player.IsAlive ? "STUCK" : "dead")} in {time:0}s, "
                + $"health {player.Health:0}, {battle.Monsters.Count(monster => !monster.IsAlive)}/{battle.Monsters.Count} killed");
        }

        stuck.Should().Be(0, "every level can be finished");
        wins.Should().BeGreaterThan(0, "a simple bot must be able to win");
    }

    [Fact]
    public void Shot_HurtsTheMonsterInFront_ButNotBehindAWall()
    {
        var battle = CreateBattle(out var monster);
        Aim(battle, monster.Position);

        battle.Update(new Orders(default, default, true), Elapsed);

        monster.Health.Should().Be(monster.Stats.Health - Weapon.Get(WeaponKind.Blaster).Damage);
        battle.Monsters.Where(other => other != monster).Should().OnlyContain(other => other.Health == other.Stats.Health);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    public void Weapon_FiresAtTheSamePace_AtAnyFrameRate(int frameRate)
    {
        var battle = CreateBattle(out _);
        battle.Player.Take(PickupKind.Repeater);
        var shots = 0;
        for (var i = 0; i < frameRate * 3; i++)
        {
            battle.Update(new Orders(default, default, true), 1f / frameRate);
            shots += battle.TakeEvents().Count(item => item.Kind == BattleEventKind.Shot);
        }

        shots.Should().BeInRange(33, 35);
    }

    [Fact]
    public void Door_OpensOnlyWithTheKey()
    {
        var battle = new Battle(new Random(1), 1, new Player());
        var door = battle.Level.Door;
        battle.Player.Enter(door.Position + (door.Side.ToVector2() * 1.2f), 0);
        battle.Update(default, Elapsed);
        battle.DoorOpening.Should().Be(0);

        battle.Player.HasKey = true;
        for (var i = 0; i < 90; i++)
        {
            battle.Update(default, Elapsed);
        }

        battle.IsWon.Should().BeTrue();
    }

    [Fact]
    public void Barrel_ExplodesAndHurtsTheMonsterBesideIt()
    {
        for (var seed = 1; seed < 100; seed++)
        {
            var battle = new Battle(new Random(seed), 2, new Player());
            var pair = battle.Barrels.SelectMany(barrel => battle.Monsters.Select(monster => (barrel, monster)))
                .FirstOrDefault(pair => Vector2.Distance(pair.barrel.Position, pair.monster.Position) < 2.5f);
            if (pair.barrel is null)
            {
                continue;
            }

            pair.barrel.Fuse = 0;
            battle.Update(default, Elapsed);

            battle.Barrels.Should().NotContain(pair.barrel);
            pair.monster.Health.Should().BeLessThan(pair.monster.Stats.Health);
            return;
        }

        Assert.Fail("No level has a monster beside a barrel");
    }

    [Fact]
    public void Player_KeepsWeapons_WhenALevelStartsAgain()
    {
        var player = new Player();
        player.Take(PickupKind.Repeater);
        var copy = player.Copy();
        player.Suffer(200);

        copy.Has(WeaponKind.Repeater).Should().BeTrue();
        copy.Health.Should().Be(Player.MaxHealth);
    }

    private static Battle CreateBattle(out Monster monster)
    {
        var battle = new Battle(new Random(1), 1, new Player());
        monster = battle.Monsters[0];
        var position = monster.Position;
        var level = battle.Level;
        var free = Level.Sides.Select(side => position + (side.ToVector2() * 3))
            .First(place => level.IsFree(Level.GetTile(place)) && level.HasLineOfSight(place, position));
        battle.Player.Enter(free, 0);
        return battle;
    }

    private static void Aim(Battle battle, Vector2 target)
    {
        battle.Player.Enter(battle.Player.Position, Battle.GetHeading(target - battle.Player.Position));
    }
}
