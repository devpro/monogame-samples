using Microsoft.Xna.Framework;

namespace Rogue3D.UnitTests;

/// <summary>
/// Plays like a careful player: hits what is near, leaves a blow that comes, and goes to the stairs.
/// A careless one never leaves a blow.
/// </summary>
public sealed class Fighter(RogueWorld world, bool isCareful = true)
{
    private Dungeon? _dungeon;
    private int[,] _distances = new int[0, 0];

    public Orders Play()
    {
        var hero = world.Hero;
        var isWeak = hero.Health < hero.MaxHealth / 2;
        var near = world.Monsters.Where(monster => world.IsVisible(monster.Tile) && GetDistance(monster) < 4)
            .OrderBy(GetDistance).ToList();
        if (near.Count == 0)
        {
            return new Orders(FindWay(), IsPotionPressed: isWeak);
        }

        // sees a blow only when it is well started, as a player does
        var threat = near.Find(monster => monster.State == CreatureState.Preparing && monster.Progress > 0.5f && GetDistance(monster) < monster.Style.Reach);
        if (threat is not null && isCareful)
        {
            var away = Vector2.Normalize(hero.Position - threat.Position + new Vector2(0.01f, 0));
            return new Orders(away, IsDashPressed: true, IsPotionPressed: isWeak);
        }

        var target = near[0];
        var around = near.Count(monster => GetDistance(monster) < 1.5f);
        return around == 0
            ? new Orders(Vector2.Normalize(target.Position - hero.Position), IsPotionPressed: isWeak)
            : new Orders(default, around == 1 || world.SpinCharge < 1, around > 1 && world.SpinCharge >= 1, IsPotionPressed: isWeak);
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
        next = _distances[tile.X, tile.Y] == 0 ? tile : next;
        var offset = next.ToVector2() - world.Hero.Position;
        return offset.Length() > 0.01f ? Vector2.Normalize(offset) : default;
    }
}
