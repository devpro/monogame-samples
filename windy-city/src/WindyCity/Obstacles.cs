using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Holds what stops a car in the open city: the walls of the houses, the banks of the river, the posts and the trees.
/// </summary>
public sealed class Obstacles
{
    private const float CellSize = 8;

    // is the widest circle that may ask, because a cell holds only what is near it
    private const float LargestRadius = 2;

    private readonly Dictionary<Point, List<(Vector2 From, Vector2 To, float Radius)>> _cells = [];

    /// <summary>
    /// Adds a wall between each pair of points, and closes the ring.
    /// </summary>
    public void AddRing(IReadOnlyList<Vector2> points)
    {
        for (var i = 0; i < points.Count; i++)
        {
            AddWall(points[i], points[(i + 1) % points.Count]);
        }
    }

    public void AddPost(Vector2 place, float radius)
    {
        Add(place, place, radius);
    }

    public void AddWall(Vector2 from, Vector2 to)
    {
        Add(from, to, 0);
    }

    /// <summary>
    /// Finds the way out of the nearest obstacle for a circle, or nothing when it does not touch one.
    /// </summary>
    public Vector2? FindWayBack(Vector2 position, float radius)
    {
        if (!_cells.TryGetValue(GetKey(position), out var cell))
        {
            return null;
        }

        var (deepest, way) = (0f, (Vector2?)null);
        foreach (var (from, to, size) in cell)
        {
            var away = position - GetNearest(from, to, position);
            var distance = away.Length();
            var depth = radius + size - distance;
            if (depth > deepest)
            {
                // takes any side for a circle that is right on the obstacle
                (deepest, way) = (depth, distance > 0.0001f ? away / distance * depth : new Vector2(depth, 0));
            }
        }

        return way;
    }

    /// <summary>
    /// Finds how much of a short way is free of walls, from 0 to 1. The posts do not count, because one sees around them.
    /// </summary>
    public float FindFreeShare(Vector2 from, Vector2 to)
    {
        var way = to - from;
        var steps = (int)MathF.Ceiling(way.Length() / LargestRadius) + 1;
        var walls = Enumerable.Range(0, steps + 1).Select(i => GetKey(from + (way * i / steps))).Distinct()
            .SelectMany(key => _cells.TryGetValue(key, out var cell) ? cell : []).Where(wall => wall.Radius == 0);
        var share = 1f;
        foreach (var (start, end, _) in walls)
        {
            var line = end - start;
            var turn = (way.X * line.Y) - (way.Y * line.X);
            if (turn == 0)
            {
                continue;
            }

            var gap = start - from;
            var (onWay, onLine) = (((gap.X * line.Y) - (gap.Y * line.X)) / turn, ((gap.X * way.Y) - (gap.Y * way.X)) / turn);
            if (onWay >= 0 && onLine is >= 0 and <= 1)
            {
                share = MathF.Min(share, onWay);
            }
        }

        return share;
    }

    private void Add(Vector2 from, Vector2 to, float radius)
    {
        // reaches every cell from which a circle can touch the obstacle
        var reach = (CellSize * 0.7072f) + LargestRadius + radius;
        var (low, high) = (GetKey(Vector2.Min(from, to) - new Vector2(LargestRadius + radius)), GetKey(Vector2.Max(from, to) + new Vector2(LargestRadius + radius)));
        for (var x = low.X; x <= high.X; x++)
        {
            for (var y = low.Y; y <= high.Y; y++)
            {
                var middle = new Vector2(x + 0.5f, y + 0.5f) * CellSize;
                if (Vector2.Distance(GetNearest(from, to, middle), middle) > reach)
                {
                    continue;
                }

                var key = new Point(x, y);
                if (!_cells.TryGetValue(key, out var cell))
                {
                    _cells[key] = cell = [];
                }

                cell.Add((from, to, radius));
            }
        }
    }

    private static Vector2 GetNearest(Vector2 from, Vector2 to, Vector2 position)
    {
        var way = to - from;
        var length = way.LengthSquared();
        return length == 0 ? from : from + (way * MathHelper.Clamp(Vector2.Dot(position - from, way) / length, 0, 1));
    }

    private static Point GetKey(Vector2 place)
    {
        return new Point((int)MathF.Floor(place.X / CellSize), (int)MathF.Floor(place.Y / CellSize));
    }
}
