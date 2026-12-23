using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace Rogue3D.UnitTests;

public class RogueWorldTest
{
    private readonly RogueWorld _world = new(new Random(1));

    public RogueWorldTest()
    {
        _world.ClearLevel();
    }

    [Fact]
    public void Move_IntoAWall_CostsNoTurn()
    {
        while (_world.Move(Directions.Left))
        {
        }

        var monster = Creature.CreateMonster(CreatureKind.Minion, _world.Hero.Position + Directions.Right);
        _world.Place(monster);
        var health = _world.Hero.Health;

        _world.Move(Directions.Left).Should().BeFalse();

        _world.Hero.Health.Should().Be(health);
    }

    [Fact]
    public void Move_IntoAMonster_AttacksIt()
    {
        var start = _world.Hero.Position;
        var warrior = Creature.CreateMonster(CreatureKind.Warrior, start + Directions.Right);
        _world.Place(warrior);

        _world.Move(Directions.Right).Should().BeTrue();

        warrior.Health.Should().BeLessThan(warrior.MaxHealth);
        _world.Hero.Position.Should().Be(start);
        _world.Hero.Health.Should().BeLessThan(_world.Hero.MaxHealth, "the warrior strikes back");
    }

    [Fact]
    public void TakeStrikes_GivesEachStrikeOnce()
    {
        var warrior = Creature.CreateMonster(CreatureKind.Warrior, _world.Hero.Position + Directions.Right);
        _world.Place(warrior);

        _world.Move(Directions.Right);

        _world.TakeStrikes().Should().Equal(new Strike(_world.Hero, warrior), new Strike(warrior, _world.Hero));
        _world.TakeStrikes().Should().BeEmpty();
    }

    [Fact]
    public void Monster_ThatSeesTheHero_ComesCloser()
    {
        var minion = Creature.CreateMonster(CreatureKind.Minion, _world.Hero.Position + Directions.Right + Directions.Down);
        _world.Place(minion);

        _world.Wait();

        _world.Dungeon.MeasureDistances(_world.Hero.Position)[minion.Position.X, minion.Position.Y].Should().Be(1);
    }

    [Fact]
    public void Move_OntoAPotion_PicksItUp()
    {
        _world.Place(_world.Hero.Position + Directions.Right, Item.Potion);

        _world.Move(Directions.Right);

        _world.Potions.Should().Be(2);
        _world.Items.Should().BeEmpty();
    }

    [Fact]
    public void DrinkPotion_AtFullHealth_KeepsThePotion()
    {
        _world.DrinkPotion().Should().BeFalse();

        _world.Potions.Should().Be(1);
    }

    [Fact]
    public void Wait_NextToAWarrior_EndsInDeath()
    {
        _world.Place(Creature.CreateMonster(CreatureKind.Warrior, _world.Hero.Position + Directions.Right));

        for (var i = 0; i < 20; i++)
        {
            _world.Wait();
        }

        _world.Status.Should().Be(GameStatus.Dead);
        _world.Move(Directions.Left).Should().BeFalse();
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
    public void Stairs_LeadToTheAmulet()
    {
        for (var depth = 1; depth <= RogueWorld.LastDepth; depth++)
        {
            _world.Depth.Should().Be(depth);
            _world.ClearLevel();
            WalkToTheStairs();
        }

        _world.Status.Should().Be(GameStatus.Won);
    }

    private void WalkToTheStairs()
    {
        var dungeon = _world.Dungeon;
        var distances = dungeon.MeasureDistances(dungeon.End);
        while (_world.Dungeon == dungeon && _world.Status == GameStatus.Playing)
        {
            var position = _world.Hero.Position;
            var direction = Directions.All.First(d => dungeon[position + d] != Tile.Wall
                && distances[position.X + d.X, position.Y + d.Y] < distances[position.X, position.Y]);
            _world.Move(direction);
        }
    }
}
