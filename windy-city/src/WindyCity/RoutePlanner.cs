using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// A way through the streets, with the name of the street of each part.
/// </summary>
public sealed class Route
{
    // is how far before and after a corner the way is compared, in meters
    private const float CornerReach = 14;

    private readonly float[] _lengths;
    private readonly string?[] _names;

    /// <param name="names">The street that starts at each point.</param>
    public Route(IReadOnlyList<Vector2> points, IReadOnlyList<string?> names)
    {
        (Points, _names) = (points, [.. names]);
        _lengths = new float[points.Count];
        for (var i = 1; i < points.Count; i++)
        {
            _lengths[i] = _lengths[i - 1] + Vector2.Distance(points[i - 1], points[i]);
        }
    }

    public IReadOnlyList<Vector2> Points { get; }

    public float Length => _lengths[^1];

    public Vector2 GetPlace(float along)
    {
        along = MathHelper.Clamp(along, 0, Length);
        var i = FindPart(along);
        var length = _lengths[i + 1] - _lengths[i];
        return length > 0 ? Vector2.Lerp(Points[i], Points[i + 1], (along - _lengths[i]) / length) : Points[i];
    }

    /// <summary>
    /// Finds the place on the route that is nearest to a car.
    /// </summary>
    public (float Along, float Distance) FindNearest(Vector2 position)
    {
        var best = (Along: 0f, Distance: float.MaxValue);
        for (var i = 0; i < Points.Count - 1; i++)
        {
            var share = RoutePlanner.GetShare(Points[i], Points[i + 1], position);
            var distance = Vector2.Distance(Vector2.Lerp(Points[i], Points[i + 1], share), position);
            if (distance < best.Distance)
            {
                best = (MathHelper.Lerp(_lengths[i], _lengths[i + 1], share), distance);
            }
        }

        return best;
    }

    /// <summary>
    /// Finds the next corner after a place, or null when the way only goes on.
    /// </summary>
    /// <returns>The distance, the turn in radians, positive to the right, and the street after it.</returns>
    public (float Distance, float Turn, string? Street)? FindTurn(float along)
    {
        for (var i = 1; i < Points.Count - 1; i++)
        {
            // drops a corner that is right under the car, because it is already taken
            if (_lengths[i] < along + 4)
            {
                continue;
            }

            var (before, after) = (Points[i] - GetPlace(_lengths[i] - CornerReach), GetPlace(_lengths[i] + CornerReach) - Points[i]);
            if (before.LengthSquared() < 1 || after.LengthSquared() < 1)
            {
                continue;
            }

            var turn = MathF.Atan2((before.X * after.Y) - (before.Y * after.X), Vector2.Dot(before, after));
            if (MathF.Abs(turn) > 0.7f)
            {
                // names the street a little later, because a crossing often has short pieces of both
                return (_lengths[i] - along, turn, _names[FindPart(MathF.Min(Length, _lengths[i] + 30))] ?? _names[i]);
            }
        }

        return null;
    }

    private int FindPart(float along)
    {
        var i = 0;
        while (i < Points.Count - 2 && _lengths[i + 1] < along)
        {
            i++;
        }

        return i;
    }
}

/// <summary>
/// Finds the shortest way between two places of the city. It follows the streets with one way, unless the detour is very long.
/// </summary>
public sealed class RoutePlanner
{
    // makes a street against its cars longer than it is
    private const float WrongWayCost = 4;

    // is the price of turning around at the start, in meters
    private const float TurnCost = 70;

    private readonly List<Vector2> _places = [];
    private readonly List<List<(int To, float Cost, string? Street)>> _links = [];
    private readonly List<(int From, int To, Street Street)> _parts = [];

    /// <param name="isOpen">Tells if a car may pass a place.</param>
    public RoutePlanner(IEnumerable<Street> streets, Func<Vector2, bool> isOpen)
    {
        var numbers = new Dictionary<Vector2, int>();
        var parts = new List<(int From, int To, Street Street)>();
        foreach (var street in streets)
        {
            for (var i = 0; i < street.Points.Length - 1; i++)
            {
                if (street.Points[i] != street.Points[i + 1] && IsPassable(street.Points[i], street.Points[i + 1], street.Width))
                {
                    parts.Add((GetNumber(street.Points[i]), GetNumber(street.Points[i + 1]), street));
                }
            }
        }

        // keeps the largest network only, because no way leads to a street that joins no other
        var group = Enumerable.Range(0, _places.Count).ToArray();
        foreach (var (from, to, _) in parts)
        {
            group[Find(from)] = Find(to);
        }

        var main = parts.CountBy(part => Find(part.From)).MaxBy(count => count.Value).Key;
        _links.AddRange(_places.Select(_ => new List<(int To, float Cost, string? Street)>()));
        foreach (var part in parts.Where(part => Find(part.From) == main))
        {
            var length = Vector2.Distance(_places[part.From], _places[part.To]);
            _parts.Add(part);
            _links[part.From].Add((part.To, length, part.Street.Name));
            _links[part.To].Add((part.From, length * (part.Street.IsOneWay ? WrongWayCost : 1), part.Street.Name));
        }

        int Find(int number)
        {
            while (group[number] != number)
            {
                number = group[number] = group[group[number]];
            }

            return number;
        }

        int GetNumber(Vector2 place)
        {
            if (!numbers.TryGetValue(place, out var number))
            {
                numbers[place] = number = _places.Count;
                _places.Add(place);
            }

            return number;
        }

        bool IsPassable(Vector2 from, Vector2 to, float width)
        {
            var side = Vector2.Normalize(new Vector2(from.Y - to.Y, to.X - from.X)) * width / 4;
            var count = (int)(Vector2.Distance(from, to) / 4) + 1;
            return Enumerable.Range(0, count + 1).Select(i => Vector2.Lerp(from, to, (float)i / count)).All(place => isOpen(place) || isOpen(place + side) || isOpen(place - side));
        }
    }

    /// <summary>
    /// Gets the nearest place on a street, where a route can end.
    /// </summary>
    public Vector2 FindRoad(Vector2 position)
    {
        return FindPart(position).Place;
    }

    public Route Find(Vector2 start, float heading, Vector2 target)
    {
        var (first, last) = (FindPart(start), FindPart(target));
        var (from, to) = (_parts[first.Number], _parts[last.Number]);
        if (first.Number == last.Number)
        {
            return new Route([first.Place, last.Place], [from.Street.Name, from.Street.Name]);
        }

        var costs = new float[_places.Count];
        Array.Fill(costs, float.MaxValue);
        var origins = new (int From, string? Street)[_places.Count];
        var queue = new PriorityQueue<int, float>();
        Begin(from.From, from.Street.IsOneWay ? WrongWayCost : 1);
        Begin(from.To, 1);
        while (queue.TryDequeue(out var here, out var cost))
        {
            if (cost > costs[here])
            {
                continue;
            }

            foreach (var (next, length, street) in _links[here])
            {
                if (cost + length < costs[next])
                {
                    (costs[next], origins[next]) = (cost + length, (here, street));
                    queue.Enqueue(next, cost + length);
                }
            }
        }

        var throughStart = costs[to.From] + Vector2.Distance(_places[to.From], last.Place);
        var throughEnd = costs[to.To] + (Vector2.Distance(_places[to.To], last.Place) * (to.Street.IsOneWay ? WrongWayCost : 1));
        var (points, names) = (new List<Vector2> { last.Place }, new List<string?> { to.Street.Name });
        var (place, name) = (throughStart <= throughEnd ? to.From : to.To, to.Street.Name);
        while (place >= 0)
        {
            points.Add(_places[place]);
            names.Add(name);
            (place, name) = origins[place];
        }

        points.Add(first.Place);
        names.Add(from.Street.Name);
        points.Reverse();
        names.Reverse();
        return new Route(points, names);

        void Begin(int number, float factor)
        {
            var way = _places[number] - first.Place;
            var isBehind = Vector2.Dot(way, Car.GetForward(heading)) < 0;
            costs[number] = (way.Length() * factor) + (isBehind ? TurnCost : 0);
            origins[number] = (-1, null);
            queue.Enqueue(number, costs[number]);
        }
    }

    /// <summary>
    /// Gets where a place is between two points, from 0 to 1.
    /// </summary>
    public static float GetShare(Vector2 from, Vector2 to, Vector2 place)
    {
        var way = to - from;
        return way == Vector2.Zero ? 0 : MathHelper.Clamp(Vector2.Dot(place - from, way) / way.LengthSquared(), 0, 1);
    }

    private (int Number, Vector2 Place) FindPart(Vector2 position)
    {
        var (best, number, found) = (float.MaxValue, 0, Vector2.Zero);
        for (var i = 0; i < _parts.Count; i++)
        {
            var (from, to) = (_places[_parts[i].From], _places[_parts[i].To]);
            var place = Vector2.Lerp(from, to, GetShare(from, to, position));
            var distance = Vector2.DistanceSquared(place, position);
            if (distance < best)
            {
                (best, number, found) = (distance, i, place);
            }
        }

        return (number, found);
    }
}

/// <summary>
/// Leads the player to the target of the map, and finds a new way after a wrong turn.
/// </summary>
public sealed class Guide(RoutePlanner planner)
{
    private const float ArrivalDistance = 22;
    private const float LostDistance = 32;

    private float _wait;

    public string? Name { get; private set; }

    public Route? Route { get; private set; }

    /// <summary>
    /// Gets where the car is on the route, in meters from its start.
    /// </summary>
    public float Along { get; private set; }

    public float Left => Route is null ? 0 : Route.Length - Along;

    /// <summary>
    /// Gets the place where the route ends.
    /// </summary>
    public Vector2? Target { get; private set; }

    /// <summary>
    /// Gets the place on a street where a target would be.
    /// </summary>
    public Vector2 FindRoad(Vector2 place)
    {
        return planner.FindRoad(place);
    }

    public void Set(Vector2 target, string? name, Vector2 position, float heading)
    {
        (Target, Name) = (planner.FindRoad(target), name);
        Plan(position, heading);
    }

    public void Clear()
    {
        (Target, Route, Name, Along) = (null, null, null, 0);
    }

    /// <returns>True when the car arrives. The target is away then.</returns>
    public bool Update(Vector2 position, float heading, float elapsed)
    {
        if (Target is not { } target || Route is null)
        {
            return false;
        }

        if (Vector2.Distance(position, target) < ArrivalDistance)
        {
            Clear();
            return true;
        }

        _wait -= elapsed;
        (Along, var distance) = Route.FindNearest(position);
        if (distance > LostDistance && _wait <= 0)
        {
            Plan(position, heading);
        }

        return false;
    }

    private void Plan(Vector2 position, float heading)
    {
        // rests a little between two searches, because a car may drive across a square for a while
        _wait = 1.5f;
        Route = planner.Find(position, heading, Target!.Value);
        Along = Route.FindNearest(position).Along;
    }
}
