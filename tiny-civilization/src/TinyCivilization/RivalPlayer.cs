using Microsoft.Xna.Framework;

namespace TinyCivilization;

/// <summary>
/// Plays a nation: settles a few cities, then sends its warriors to the nearest enemy.
/// </summary>
public static class RivalPlayer
{
    private const int WantedCities = 4;
    private const int SiteSearchDistance = 8;

    public static void Play(CivilizationWorld world, Nation nation)
    {
        foreach (var unit in nation.Units.ToList())
        {
            // checks the unit again, because the fight of another unit can end the game
            while (unit.Moves > 0 && unit.Health > 0 && world.Winner is null && Act(world, unit))
            {
            }
        }

        var settlers = nation.Units.Count(unit => unit.Kind == UnitKind.Settler);
        foreach (var city in nation.Cities)
        {
            var isSettling = nation.Cities.Count + settlers < WantedCities && nation.Units.Count > nation.Cities.Count;
            city.Project = isSettling ? UnitKind.Settler : UnitKind.Warrior;
        }
    }

    /// <summary>
    /// Finds the first step of the shortest path to a tile that satisfies the goal.
    /// </summary>
    public static Point? FindStep(CivilizationWorld world, Unit unit, Func<Point, bool> isGoal, int maxDistance = int.MaxValue)
    {
        var previous = new Dictionary<Point, Point> { [unit.Position] = unit.Position };
        var queue = new Queue<(Point Position, int Distance)>([(unit.Position, 0)]);
        while (queue.TryDequeue(out var current))
        {
            if (current.Position != unit.Position && isGoal(current.Position))
            {
                var step = current.Position;
                while (previous[step] != unit.Position)
                {
                    step = previous[step];
                }

                return step;
            }

            if (current.Distance == maxDistance)
            {
                continue;
            }

            foreach (var side in Map.GetSides(current.Position))
            {
                if (world.Map.IsPassable(side) && !previous.ContainsKey(side) && world.FindUnit(side)?.Owner != unit.Owner)
                {
                    previous[side] = current.Position;
                    queue.Enqueue((side, current.Distance + 1));
                }
            }
        }

        return null;
    }

    private static bool Act(CivilizationWorld world, Unit unit)
    {
        return unit.Kind == UnitKind.Settler ? Settle(world, unit) : Attack(world, unit);
    }

    private static bool Settle(CivilizationWorld world, Unit unit)
    {
        if (world.Found(unit))
        {
            // the settler is gone, so it has nothing more to do
            return false;
        }

        return FindStep(world, unit, world.CanFound, SiteSearchDistance) is { } step && world.Move(unit, step);
    }

    private static bool Attack(CivilizationWorld world, Unit unit)
    {
        var nation = unit.Owner;
        var isGuard = world.FindCity(unit.Position)?.Owner == nation;
        var warriors = nation.Units.Count(other => other.Kind == UnitKind.Warrior);
        // keeps the first warriors at home, so that an early attack does not win the game
        var range = warriors > nation.Cities.Count + 2 && !isGuard ? int.MaxValue : 2;
        var step = FindStep(world, unit, IsEnemy, range);
        if (step is null && !isGuard)
        {
            step = FindStep(world, unit, position => world.FindCity(position)?.Owner == nation && world.FindUnit(position) is null);
        }

        return step is { } target && world.Move(unit, target);

        bool IsEnemy(Point position)
        {
            return (world.FindUnit(position) is { } other && other.Owner != nation)
                || (world.FindCity(position) is { } city && city.Owner != nation);
        }
    }
}
