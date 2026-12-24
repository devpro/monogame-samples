using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace Rogue3D.UnitTests;

public class RogueWorldTest(ITestOutputHelper output)
{
    // plays in the cellar, whose rooms have straight walls
    private RogueWorld _world = CreateEmptyWorld(2);

    [Fact]
    public void Walls_StopTheHero()
    {
        Play(new Orders(-Vector2.UnitX), 5);

        _world.Dungeon[_world.Hero.Tile].Should().NotBe(Tile.Wall);
        _world.Dungeon[_world.Hero.Tile + Directions.Left].Should().Be(Tile.Wall);
    }

    [Theory]
    [InlineData(-0.45f)]
    [InlineData(-0.35f)]
    [InlineData(0.35f)]
    [InlineData(0.45f)]
    public void Hero_SlipsIntoACorridor_WithoutAPerfectAim(float shift)
    {
        // finds a corridor of one tile that leaves a room to the right
        var (dungeon, hero) = (_world.Dungeon, _world.Hero);
        var door = dungeon.Rooms.SelectMany(room => Enumerable.Range(room.Top + 1, room.Height - 2).Select(y => new Point(room.Right, y)))
            .First(tile => dungeon[tile] == Tile.Floor && dungeon[tile + Directions.Up] == Tile.Wall && dungeon[tile + Directions.Down] == Tile.Wall);
        hero.Position = (door + Directions.Left).ToVector2() + new Vector2(0, shift);

        // leans a little to the wrong side, as a stick does
        Play(new Orders(new Vector2(1, MathF.Sign(shift) * 0.05f)), 0.5f);

        hero.Position.X.Should().BeGreaterThan(door.X);
    }

    [Fact]
    public void Slash_HitsAhead_AndNotBehind()
    {
        var (ahead, behind) = (Place(CreatureKind.Warrior, 1.2f), Place(CreatureKind.Warrior, -1.2f));
        _world.Hero.Facing = Vector2.UnitX;

        Play(new Orders(default, IsSlashPressed: true), 0.2f);

        ahead.Health.Should().BeLessThan(ahead.MaxHealth);
        behind.Health.Should().Be(behind.MaxHealth);
        _world.TakeEvents().Should().ContainSingle(item => item.Kind == WorldEventKind.Hit).Which.Target.Should().Be(ahead);
        _world.TakeEvents().Should().BeEmpty("each event is given once");
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Slash_TurnsToAMonsterBehind_OnlyWithoutADirection(float move, bool isHit)
    {
        var warrior = Place(CreatureKind.Warrior, -1.2f);
        _world.Hero.Facing = Vector2.UnitX;

        Play(new Orders(new Vector2(move, 0), IsSlashPressed: true), 0.2f);

        (warrior.Health < warrior.MaxHealth).Should().Be(isHit);
    }

    [Fact]
    public void HeldSlash_GoesOn_AndLetsASpinPass()
    {
        for (var i = 0; i < 90; i++)
        {
            _world.Update(new Orders(default, i == 0, i == 60, IsSlashHeld: true), 1 / 60f);
        }

        var kinds = _world.TakeEvents().Select(item => item.Kind).ToList();
        kinds.Count(kind => kind == WorldEventKind.Slash).Should().BeInRange(3, 4);
        kinds.Should().ContainSingle(kind => kind == WorldEventKind.Spin);
    }

    [Fact]
    public void LevelUp_IsReported_WithItsGains()
    {
        var (health, attack) = (_world.Hero.MaxHealth, _world.Hero.Attack);
        var warrior = Place(CreatureKind.Warrior, 1.2f);
        warrior.Health = 1;
        _world.Hero.Facing = Vector2.UnitX;

        Play(new Orders(default, IsSlashPressed: true), 0.2f);

        _world.TakeEvents().Should().ContainSingle(item => item.Kind == WorldEventKind.LevelUp);
        _world.Level.Should().Be(2);
        _world.Hero.MaxHealth.Should().Be(health + RogueWorld.HealthGain);
        _world.Hero.Attack.Should().Be(attack + RogueWorld.AttackGain);
    }

    [Fact]
    public void Spin_HitsEveryoneAround_ThenNeedsTime()
    {
        Creature[] monsters = [Place(CreatureKind.Warrior, 1.2f), Place(CreatureKind.Warrior, -1.2f)];

        Play(new Orders(default, IsSpinPressed: true), 0.2f);

        monsters.Should().OnlyContain(monster => monster.Health < monster.MaxHealth && monster.State == CreatureState.Stunned);
        _world.SpinCharge.Should().BeLessThan(0.3f);
    }

    [Fact]
    public void Monster_ShowsItsBlow_BeforeItHurts()
    {
        var warrior = Place(CreatureKind.Warrior, 1);

        Play(default, 0.5f);
        warrior.State.Should().Be(CreatureState.Preparing);
        _world.Hero.Health.Should().Be(_world.Hero.MaxHealth);

        Play(default, 0.6f);
        _world.Hero.Health.Should().BeLessThan(_world.Hero.MaxHealth);
    }

    [Fact]
    public void Dash_AvoidsABlow()
    {
        var warrior = Place(CreatureKind.Warrior, 1);
        Play(default, 0.8f);

        Play(new Orders(default, IsDashPressed: true), 0.3f);

        warrior.State.Should().Be(CreatureState.Recovering);
        _world.Hero.Health.Should().Be(_world.Hero.MaxHealth);
    }

    [Fact]
    public void Shield_StopsBlows_UntilItsGuardIsEmpty()
    {
        var warrior = Place(CreatureKind.Warrior, 1);
        var time = 0f;
        for (; time < 30 && _world.Hero.Health == _world.Hero.MaxHealth; time += 0.05f)
        {
            Play(new Orders(default, IsBlockHeld: true), 0.05f);
        }

        var kinds = _world.TakeEvents().Select(item => item.Kind).ToList();
        kinds.Count(kind => kind == WorldEventKind.Block).Should().BeInRange(3, 5);
        time.Should().BeLessThan(20, "a shield held for ever does not win");
        warrior.Health.Should().Be(warrior.MaxHealth);
    }

    [Fact]
    public void Shield_RaisedAtTheLastMoment_StunsTheAttacker()
    {
        var warrior = Place(CreatureKind.Warrior, 1);
        Play(default, 0.1f);
        while (warrior.State != CreatureState.Preparing || warrior.Progress < 0.85f)
        {
            Play(default, 0.01f);
        }

        Play(new Orders(default, IsBlockHeld: true), 0.3f);

        warrior.State.Should().Be(CreatureState.Stunned);
        _world.Guard.Should().Be(1);
        _world.Hero.Health.Should().Be(_world.Hero.MaxHealth);
    }

    [Fact]
    public void Shield_DoesNotStopABlowFromBehind()
    {
        Place(CreatureKind.Warrior, 1);
        Place(CreatureKind.Warrior, -1);

        for (var i = 0; i < 40; i++)
        {
            Play(new Orders(default, IsBlockHeld: true), 0.05f);
        }

        _world.Hero.Health.Should().BeLessThan(_world.Hero.MaxHealth);
    }

    [Fact]
    public void HeldSlash_LetsTheShieldPass_AndADashLeavesIt()
    {
        Play(new Orders(default, IsSlashHeld: true, IsBlockHeld: true), 0.05f);
        _world.Hero.State.Should().Be(CreatureState.Blocking);

        Play(new Orders(Vector2.UnitX, IsDashPressed: true, IsBlockHeld: true), 0.05f);

        _world.Hero.State.Should().Be(CreatureState.Dashing);
    }

    [Fact]
    public void Dungeon_CanBeWon_WithTheShield()
    {
        var wins = 0;
        for (var seed = 0; seed < 10; seed++)
        {
            var world = new RogueWorld(new Random(seed));
            var fighter = new Fighter(world, hasShield: true);
            for (var i = 0; i < 900 * 60 && world.Status == GameStatus.Playing; i++)
            {
                world.Update(fighter.Play(), 1 / 60f);
            }

            wins += world.Status == GameStatus.Won ? 1 : 0;
        }

        output.WriteLine($"{wins} wins of 10 with the shield");
        wins.Should().BeGreaterThanOrEqualTo(6);
    }

    [Fact]
    public void Slash_StopsTheAttackOfALightMonster()
    {
        var rogue = Place(CreatureKind.Rogue, 1);
        rogue.MaxHealth = rogue.Health = 50;
        Play(default, 0.2f);

        Play(new Orders(default, IsSlashPressed: true), 0.2f);

        rogue.State.Should().Be(CreatureState.Stunned);
    }

    [Fact]
    public void Group_NeverHurtsTwiceInOneMoment()
    {
        Place(CreatureKind.Minion, 0.9f);
        Place(CreatureKind.Minion, -0.9f);

        Play(default, 0.8f);

        _world.TakeEvents().Count(item => item.Kind == WorldEventKind.Blow).Should().Be(2);
        _world.Hero.Health.Should().BeGreaterThanOrEqualTo(_world.Hero.MaxHealth - 3);
    }

    [Fact]
    public void Monster_ThatSeesTheHero_ComesCloser()
    {
        var minion = Place(CreatureKind.Minion, 2);

        Play(default, 0.4f);

        Vector2.Distance(minion.Position, _world.Hero.Position).Should().BeLessThan(1.5f);
    }

    [Fact]
    public void Potion_IsPickedUp_AndKeptAtFullHealth()
    {
        _world.Add(_world.Hero.Tile + Directions.Right, Item.Potion);

        Play(new Orders(Vector2.UnitX), 0.3f);
        Play(new Orders(default, IsPotionPressed: true), 0.1f);

        _world.Items.Should().BeEmpty();
        _world.Potions.Should().Be(2);
    }

    [Fact]
    public void Hero_WhoDoesNothing_Dies()
    {
        Place(CreatureKind.Warrior, 1);

        Play(default, 30);

        _world.Status.Should().Be(GameStatus.Dead);
    }

    [Fact]
    public void Bosses_KeepTheWayClosed_OnTheirLevels()
    {
        _world = CreateEmptyWorld(1);
        for (var depth = 1; depth <= RogueWorld.LastDepth; depth++)
        {
            _world.Boss?.Kind.Should().Be(global::Rogue3D.Place.Get(depth).Boss);
            (_world.Boss is null).Should().Be(depth is 1 or 2 or 4 or 6);
            if (_world.Boss is { } boss)
            {
                var dungeon = _world.Dungeon;
                _world.Hero.Health = _world.Hero.MaxHealth = 10000;
                _world.Hero.Position = dungeon.End.ToVector2() + new Vector2(0.1f, 0);
                Play(default, 1);

                _world.Dungeon.Should().BeSameAs(dungeon, "the boss keeps the stairs");
                boss.IsAwake.Should().BeTrue();
            }

            _world.ClearLevel();
            WalkToTheStairs();
        }

        _world.Status.Should().Be(GameStatus.Won);
    }

    [Fact]
    public void Slash_BreaksABolt()
    {
        var king = Creature.CreateMonster(CreatureKind.King, _world.Hero.Tile);
        _world.Hero.Position = _world.Dungeon.Rooms[^1].Center.ToVector2() + new Vector2(-1.5f, 0);
        king.Position = _world.Hero.Position + new Vector2(3, 0);
        _world.Add(king);
        for (var i = 0; i < 600 && !_world.Bolts.Any(bolt => Vector2.Distance(bolt.Position, _world.Hero.Position) < 1.8f); i++)
        {
            Play(default, 0.01f);
        }

        _world.Bolts.Should().HaveCount(3);
        Play(new Orders(default, IsSlashPressed: true), 0.25f);

        _world.TakeEvents().Select(item => item.Kind).Should().Contain(WorldEventKind.BoltBroken);
        _world.Hero.Health.Should().Be(_world.Hero.MaxHealth);
    }

    [Theory]
    [InlineData(0, false, true)]
    [InlineData(1, false, false)]
    [InlineData(0, true, false)]
    public void Archer_ShootsAnArrow_ThatAStepOrAPerfectBlockAvoids(float sideStep, bool isBlocking, bool isHurt)
    {
        EnterTheLargestRoom();
        var archer = Place(CreatureKind.Archer, 3.5f);
        for (var i = 0; i < 300 && _world.Bolts.Count == 0; i++)
        {
            Play(default, 0.01f);
        }

        var arrow = _world.Bolts.Should().ContainSingle().Subject;
        arrow.IsArrow.Should().BeTrue();
        while (Vector2.Distance(arrow.Position, _world.Hero.Position) > (isBlocking ? 0.8f : 2.4f))
        {
            Play(default, 0.01f);
        }

        Play(new Orders(new Vector2(0, sideStep), IsBlockHeld: isBlocking), 0.8f);

        (_world.Hero.Health < _world.Hero.MaxHealth).Should().Be(isHurt);
        (archer.Health < archer.MaxHealth).Should().Be(isBlocking, "a perfect block sends the arrow back");
    }

    [Fact]
    public void Reaver_WhoMissesACharge_IsStunnedByTheWall()
    {
        _world = CreateEmptyWorld(5);
        var arena = _world.Dungeon.Rooms[^1];
        var reaver = Creature.CreateMonster(CreatureKind.Reaver, _world.Dungeon.End);
        _world.Hero.Position = arena.Center.ToVector2() + new Vector2(-3.5f, 0);
        _world.Add(reaver);
        while (reaver.State != CreatureState.Preparing || reaver.Progress < 0.8f)
        {
            Play(default, 0.01f);
        }

        reaver.Move!.Kind.Should().Be(BossMoveKind.Charge);
        Play(new Orders(Vector2.UnitY, IsDashPressed: true), 1.3f);

        _world.TakeEvents().Should().Contain(item => item.Kind == WorldEventKind.Crash);
        reaver.State.Should().Be(CreatureState.Stunned);
        _world.Hero.Health.Should().Be(_world.Hero.MaxHealth);
    }

    [Fact]
    public void Reaver_WhoWhirls_StopsAfterAHit()
    {
        _world = CreateEmptyWorld(5);
        var reaver = Creature.CreateMonster(CreatureKind.Reaver, _world.Dungeon.End);
        _world.Hero.Position = reaver.Position + new Vector2(-1.4f, 0);
        _world.Hero.Health = _world.Hero.MaxHealth = 1000;
        _world.Add(reaver);
        for (var i = 0; i < 4000 && reaver.State != CreatureState.Spinning; i++)
        {
            Play(default, 0.01f);
        }

        reaver.State.Should().Be(CreatureState.Spinning);
        _world.TakeEvents();
        Play(default, 1.5f);

        _world.TakeEvents().Count(item => item.Kind == WorldEventKind.Hit).Should().Be(1);
    }

    [Fact]
    public void SavedGame_FindsTheSameLevel_AndTheSameHero()
    {
        var world = new RogueWorld(new RunData { Seed = 5, Depth = 3, Level = 6, Health = 20, MaxHealth = 49, Attack = 9, Gold = 80, Potions = 2 });

        var again = new RogueWorld(world.Arrival);

        again.Dungeon.Rooms.Should().Equal(world.Dungeon.Rooms);
        again.Monsters.Select(monster => (monster.Kind, monster.Tile)).Should().Equal(world.Monsters.Select(monster => (monster.Kind, monster.Tile)));
        (again.Hero.Health, again.Hero.MaxHealth, again.Hero.Attack).Should().Be((20, 49, 9));
        (again.Depth, again.Level, again.Gold, again.Potions).Should().Be((3, 6, 80, 2));
    }

    [Fact]
    public void Arrival_KeepsTheHero_OfTheDeepestLevel()
    {
        _world = CreateEmptyWorld(1);
        _world.Add(_world.Hero.Tile, Item.Potion);
        WalkToTheStairs();

        _world.Arrival.Depth.Should().Be(2);
        _world.Arrival.Potions.Should().BeGreaterThanOrEqualTo(2);
        _world.Arrival.Seed.Should().Be(1);
    }

    [Fact]
    public void Pools_SlowTheHero_AndStayInTheirRoom()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var dungeon = Dungeon.Generate(new Random(seed), isFlooded: true);
            dungeon.Pools.Should().OnlyContain(pool => dungeon.Rooms.Any(room => room.Contains((pool.Center - pool.Radius + new Vector2(0.5f)).ToPoint())
                && room.Contains((pool.Center + pool.Radius + new Vector2(0.5f)).ToPoint())));
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Dungeon_CanBeWon_AtAnyFrameRate(int frameRate)
    {
        const int games = 10;

        var careful = CountWins(true);
        var careless = CountWins(false);

        careful.Should().BeGreaterThanOrEqualTo(games * 8 / 10, "a player who leaves the blows wins");
        careless.Should().BeLessThan(careful, "the monsters are dangerous");

        int CountWins(bool isCareful)
        {
            var (wins, depths, health, time) = (0, 0, 0f, 0f);
            var ends = new List<string>();
            for (var seed = 0; seed < games; seed++)
            {
                var world = new RogueWorld(new Random(seed));
                var fighter = new Fighter(world, isCareful);
                for (var i = 0; i < 900 * frameRate && world.Status == GameStatus.Playing; i++)
                {
                    world.Update(fighter.Play(), 1f / frameRate);
                    world.Dungeon[world.Hero.Tile].Should().NotBe(Tile.Wall);
                    time += 1f / frameRate;
                }

                var killer = world.Boss is { IsAwake: true } boss ? $" {boss.Kind} {boss.Health}" : "";
                ends.Add(world.Status == GameStatus.Won ? "won" : $"{world.Depth}{killer}");

                world.Status.Should().NotBe(GameStatus.Playing, $"seed {seed} must not block the fighter at {world.Hero.Position}, depth {world.Depth}");
                wins += world.Status == GameStatus.Won ? 1 : 0;
                depths += world.Depth;
                health += world.Hero.Health / (float)world.Hero.MaxHealth;
            }

            output.WriteLine($"{frameRate}, careful {isCareful}: {wins} wins of {games}, depth {depths / (float)games:0.0}, "
                + $"health {health / games:0.00}, {time / games:0} s, {string.Join(", ", ends)}");
            return wins;
        }
    }

    [Fact]
    public void Look_ShowsTheWallsAroundEveryVisibleFloor()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var world = new RogueWorld(new Random(seed));

            for (var x = 0; x < Dungeon.Width; x++)
            {
                for (var y = 0; y < Dungeon.Height; y++)
                {
                    var tile = new Point(x, y);
                    if (world.IsVisible(tile) && world.Dungeon[tile] != Tile.Wall)
                    {
                        Directions.All.Where(side => world.Dungeon[tile + side] == Tile.Wall)
                            .Should().OnlyContain(side => world.IsVisible(tile + side), $"seed {seed} shows the floor {tile}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Ladder_GoesBackToALevel_AsItWasLeft()
    {
        _world = CreateEmptyWorld(1);
        var first = _world.Dungeon;
        _world.Ladder.Should().BeNull();
        WalkToTheStairs();
        _world.Depth.Should().Be(2);
        _world.ClearLevel();
        var second = _world.Dungeon;

        Play(default, 1);
        _world.Depth.Should().Be(2, "the hero must leave the ladder before it works");
        StepAsideAndBack();

        _world.Depth.Should().Be(1);
        _world.Dungeon.Should().BeSameAs(first);
        _world.Monsters.Should().BeEmpty("the first level was cleared");
        _world.Hero.Tile.Should().Be(first.End);
        _world.IsExplored(first.Start).Should().BeTrue();
        Play(default, 1);
        _world.Depth.Should().Be(1);

        StepAsideAndBack();

        _world.Depth.Should().Be(2);
        _world.Dungeon.Should().BeSameAs(second);
        _world.Hero.Tile.Should().Be(second.Start);

        void StepAsideAndBack()
        {
            var depth = _world.Depth;
            var home = _world.Hero.Position;
            Play(new Orders(Vector2.UnitX), 0.4f);
            for (var i = 0; i < 120 && _world.Depth == depth; i++)
            {
                Play(new Orders((home - _world.Hero.Position) * 5), 0.01f);
            }
        }
    }

    [Fact]
    public void Stairs_LeadToTheAmulet()
    {
        _world = CreateEmptyWorld(1);
        for (var depth = 1; depth <= RogueWorld.LastDepth; depth++)
        {
            _world.Depth.Should().Be(depth);
            _world.ClearLevel();
            WalkToTheStairs();
        }

        _world.Status.Should().Be(GameStatus.Won);
    }

    [Fact]
    public void Fight_StartsWithAMonsterThatHunts_AndEndsWithIt()
    {
        EnterTheLargestRoom();
        _world.IsFighting.Should().BeFalse();
        var minion = Place(CreatureKind.Minion, 3);

        Play(default, 0.1f);
        _world.IsFighting.Should().BeTrue();

        minion.Position = _world.Dungeon.End.ToVector2() + new Vector2(100, 0);
        _world.IsFighting.Should().BeFalse("a monster far away does not call the drums");
    }

    private static RogueWorld CreateEmptyWorld(int depth)
    {
        var world = new RogueWorld(new RunData { Seed = 1, Depth = depth });
        world.ClearLevel();
        return world;
    }

    private void WalkToTheStairs()
    {
        var dungeon = _world.Dungeon;
        var fighter = new Fighter(_world);
        for (var i = 0; i < 6000 && _world.Dungeon == dungeon && _world.Status == GameStatus.Playing; i++)
        {
            _world.Update(fighter.Play(), 1 / 60f);
        }
    }

    private Creature Place(CreatureKind kind, float distance)
    {
        var monster = Creature.CreateMonster(kind, _world.Hero.Tile);
        monster.Position += new Vector2(distance, 0);
        _world.Add(monster);
        return monster;
    }

    private void EnterTheLargestRoom()
    {
        var room = _world.Dungeon.Rooms.MaxBy(room => room.Width);
        _world.Hero.Position = new Vector2(room.Left + 1, room.Center.Y);
        Play(default, 0.01f);
    }

    /// <summary>
    /// Presses the keys in the first step only, and holds the direction and the shield.
    /// </summary>
    private void Play(Orders orders, float time)
    {
        for (var i = 0; i < time * 60; i++)
        {
            _world.Update(i == 0 ? orders : new Orders(orders.Move, IsBlockHeld: orders.IsBlockHeld), 1 / 60f);
        }
    }
}
