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
    private Creature? _prey;
    private int[,] _approach = new int[0, 0];
    private (Dungeon? Dungeon, Point Tile) _target;

    public Orders Play()
    {
        var hero = world.Hero;
        var isWeak = hero.Health < hero.MaxHealth / 2;
        var near = world.Monsters.Where(monster => world.IsVisible(monster.Tile) && GetDistance(monster) < (monster.IsBoss ? 9 : monster.Kind == CreatureKind.Archer ? 6 : 4))
            .OrderBy(GetDistance).ToList();
        // goes on toward a monster that hides behind a corner, because it would turn back at each step
        if (near.Count == 0 && _prey is { IsBoss: false } && world.Monsters.Contains(_prey) && GetDistance(_prey) < 9)
        {
            return new Orders(Approach(_prey), IsPotionPressed: isWeak);
        }

        // walks into the room of a boss first, because a straight way can meet a wall
        if (near.Count == 0 || (near[0] is { IsBoss: true, IsAwake: false } && !world.Dungeon.Rooms[^1].Contains(hero.Tile)))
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

        // walks away from a blade that turns
        if (isCareful && near.Find(monster => IsWhirling(monster) && GetDistance(monster) < 3.5f) is { } whirler)
        {
            return new Orders(FindRetreat(whirler), IsDashPressed: GetDistance(whirler) < 2.2f, IsPotionPressed: isWeak);
        }

        // sees a blow only when it is well started, as a player does
        var threat = near.Find(monster => monster.State == CreatureState.Preparing && monster.Progress > 0.5f
            && monster.Kind != CreatureKind.Archer && GetDistance(monster) < GetReach(monster));
        if (threat is not null && isCareful)
        {
            if (hasShield && world.Guard > 0.5f)
            {
                return new Orders(default, IsPotionPressed: isWeak, IsBlockHeld: true);
            }

            return new Orders(FindRetreat(threat), IsDashPressed: true, IsPotionPressed: isWeak);
        }

        // keeps the same target until it is dead or something is at hand, because a bot between two of them would never choose
        var target = GetDistance(near[0]) < 1.6f || _prey is null || !near.Contains(_prey) ? near[0] : _prey;
        _prey = target;
        var around = near.Count(monster => GetDistance(monster) < 1.5f + monster.Size - world.Hero.Size);
        return around == 0
            ? new Orders(Approach(target), IsPotionPressed: isWeak)
            : new Orders(default, around == 1 || world.SpinCharge < 1, around > 1 && world.SpinCharge >= 1, IsPotionPressed: isWeak);
    }

    /// <summary>
    /// Finds the way out of a leap or of a bolt: to the side.
    /// </summary>
    private Vector2? FindEscape(List<Creature> near)
    {
        var hero = world.Hero.Position;
        if (near.Find(monster => monster is { State: CreatureState.Preparing, Move.Kind: BossMoveKind.Leap or BossMoveKind.Charge, Progress: > 0.85f }) is { } leaper)
        {
            var side = new Vector2(-leaper.Facing.Y, leaper.Facing.X);
            return IsFree(side) ? side : -side;
        }

        var bolt = world.Bolts.FirstOrDefault(bolt => !bolt.IsReturned && Vector2.Distance(bolt.Position, hero) < 1.3f && Vector2.Dot(bolt.Velocity, hero - bolt.Position) > 0);
        return bolt is null ? null : Vector2.Normalize(new Vector2(-bolt.Velocity.Y, bolt.Velocity.X));
    }

    /// <summary>
    /// Goes around what stands between the two, because a straight way can meet a tree.
    /// </summary>
    private Vector2 Approach(Creature target)
    {
        var hero = world.Hero;
        if (_target != (world.Dungeon, target.Tile))
        {
            _target = (world.Dungeon, target.Tile);
            _approach = world.Dungeon.MeasureDistances(target.Tile);
        }

        var tile = hero.Tile;
        if (_approach[tile.X, tile.Y] <= 1)
        {
            return Vector2.Normalize(target.Position - hero.Position);
        }

        var next = Directions.All.Select(direction => tile + direction).Where(place => world.Dungeon[place] != Tile.Wall)
            .MinBy(place => (_approach[place.X, place.Y], Vector2.Distance(place.ToVector2(), target.Position)));
        return Vector2.Normalize(next.ToVector2() - hero.Position);
    }

    /// <summary>
    /// Finds the direction that leads away, and not into a wall.
    /// </summary>
    private Vector2 FindRetreat(Creature danger)
    {
        return Enumerable.Range(0, 16).Select(i => Vector2.Transform(Vector2.UnitX, Matrix.CreateRotationZ(i * MathHelper.Pi / 8)))
            .Where(IsFree).MaxBy(direction => Vector2.Distance(world.Hero.Position + (direction * 1.9f), danger.Position));
    }

    private static bool IsWhirling(Creature monster)
    {
        return monster.State == CreatureState.Spinning || monster is { State: CreatureState.Preparing, Move.Kind: BossMoveKind.Whirl, Progress: > 0.5f };
    }

    private bool IsFree(Vector2 direction)
    {
        return Enumerable.Range(1, 3).All(i => world.Dungeon[(world.Hero.Position + (direction * i * 0.6f) + new Vector2(0.5f)).ToPoint()] != Tile.Wall);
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
