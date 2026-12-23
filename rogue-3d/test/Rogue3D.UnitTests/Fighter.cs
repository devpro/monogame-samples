using Microsoft.Xna.Framework;

namespace Rogue3D.UnitTests;

/// <summary>
/// Plays like a careful player: hits what is near, leaves a blow that comes, and goes to the stairs.
/// A careless one never leaves a blow, and one with a shield blocks before it leaves.
/// </summary>
public sealed class Fighter(RogueWorld world, bool isCareful = true, bool hasShield = false)
{
    private Dungeon? _dungeon;
    private int[,] _distances = new int[0, 0];

    public Orders Play()
    {
        var hero = world.Hero;
        var isWeak = hero.Health < hero.MaxHealth / 2;
        var near = world.Monsters.Where(monster => world.IsVisible(monster.Tile) && GetDistance(monster) < (monster.IsBoss ? 9 : 4))
            .OrderBy(GetDistance).ToList();
        // walks into the room of a boss first, because a straight way can meet a wall
        if (near.Count == 0 || (near[0].IsBoss && !world.Dungeon.Rooms[^1].Contains(hero.Tile)))
        {
            return new Orders(FindWay(), IsPotionPressed: isWeak);
        }

        if (isCareful && FindEscape(near) is { } escape)
        {
            if (hasShield && world.Guard > 0.5f)
            {
                return new Orders(default, IsPotionPressed: isWeak, IsBlockHeld: true);
            }

            return new Orders(escape, IsDashPressed: true, IsPotionPressed: isWeak);
        }

        // sees a blow only when it is well started, as a player does
        var threat = near.Find(monster => monster.State == CreatureState.Preparing && monster.Progress > 0.5f && GetDistance(monster) < GetReach(monster));
        if (threat is not null && isCareful)
        {
            if (hasShield && world.Guard > 0.5f)
            {
                return new Orders(default, IsPotionPressed: isWeak, IsBlockHeld: true);
            }

            var away = Vector2.Normalize(hero.Position - threat.Position + new Vector2(0.01f, 0));
            return new Orders(away, IsDashPressed: true, IsPotionPressed: isWeak);
        }

        var target = near[0];
        var around = near.Count(monster => GetDistance(monster) < 1.5f + monster.Size - world.Hero.Size);
        return around == 0
            ? new Orders(Vector2.Normalize(target.Position - hero.Position), IsPotionPressed: isWeak)
            : new Orders(default, around == 1 || world.SpinCharge < 1, around > 1 && world.SpinCharge >= 1, IsPotionPressed: isWeak);
    }

    /// <summary>
    /// Finds the way out of a leap or of a bolt: to the side.
    /// </summary>
    private Vector2? FindEscape(List<Creature> near)
    {
        var hero = world.Hero.Position;
        if (near.Find(monster => monster is { State: CreatureState.Preparing, Move.Kind: BossMoveKind.Leap, Progress: > 0.85f }) is { } leaper)
        {
            return new Vector2(-leaper.Facing.Y, leaper.Facing.X);
        }

        var bolt = world.Bolts.FirstOrDefault(bolt => Vector2.Distance(bolt.Position, hero) < 1.3f && Vector2.Dot(bolt.Velocity, hero - bolt.Position) > 0);
        return bolt is null ? null : Vector2.Normalize(new Vector2(-bolt.Velocity.Y, bolt.Velocity.X));
    }

    private static float GetReach(Creature monster)
    {
        return monster.IsBoss ? monster.Move!.Reach + 0.2f : monster.Style.Reach;
    }

    private float GetDistance(Creature monster)
    {
        return Vector2.Distance(monster.Position, world.Hero.Position);
    }

    private Vector2 FindWay()
    {
        if (_dungeon != world.Dungeon)
        {
            _dungeon = world.Dungeon;
            _distances = _dungeon.MeasureDistances(_dungeon.End);
        }

        var tile = world.Hero.Tile;
        var next = Directions.All.Select(direction => tile + direction).Where(place => _dungeon[place] != Tile.Wall)
            .OrderBy(place => world.Items.ContainsKey(place) ? -1 : _distances[place.X, place.Y]).FirstOrDefault(tile);
        // steps off the stairs first after a climb, because they only open then
        next = _distances[tile.X, tile.Y] == 0 && !world.IsArriving ? tile : next;
        var offset = next.ToVector2() - world.Hero.Position;
        return offset.Length() > 0.01f ? Vector2.Normalize(offset) : default;
    }
}
