using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Knows where the roads are. Everything beside them stands one kerb higher.
/// </summary>
public sealed class Pavement
{
    /// <summary>
    /// Is the height of the pavement over the road, in meters.
    /// </summary>
    public const float Height = 0.15f;

    private const float CellSize = 12;

    private readonly Dictionary<Point, List<(Vector2 From, Vector2 To, float Start, float End)>> _cells = [];

    /// <summary>
    /// Adds a piece of road with round ends, which has its own half width at each of them.
    /// </summary>
    public void AddRoad(Vector2 from, Vector2 to, float start, float end)
    {
        var room = new Vector2(MathF.Max(start, end) + 1);
        var (low, high) = (GetKey(Vector2.Min(from, to) - room), GetKey(Vector2.Max(from, to) + room));
        for (var x = low.X; x <= high.X; x++)
        {
            for (var y = low.Y; y <= high.Y; y++)
            {
                var key = new Point(x, y);
                if (!_cells.TryGetValue(key, out var cell))
                {
                    _cells[key] = cell = [];
                }

                cell.Add((from, to, start, end));
            }
        }
    }

    public bool IsRoad(Vector2 place)
    {
        if (!_cells.TryGetValue(GetKey(place), out var cell))
        {
            return false;
        }

        foreach (var (from, to, start, end) in cell)
        {
            var way = to - from;
            var share = MathHelper.Clamp(Vector2.Dot(place - from, way) / MathF.Max(way.LengthSquared(), 0.0001f), 0, 1);
            var half = MathHelper.Lerp(start, end, share);
            if (Vector2.DistanceSquared(place, from + (way * share)) <= half * half)
            {
                return true;
            }
        }

        return false;
    }

    public float GetHeight(Vector2 place)
    {
        return IsRoad(place) ? 0 : Height;
    }

    /// <summary>
    /// Finds the parts of a line where the pavement starts, just to the right of it.
    /// </summary>
    public IEnumerable<(Vector2 From, Vector2 To)> FindKerbs(Vector2 from, Vector2 to)
    {
        var length = Vector2.Distance(from, to);
        if (length < 0.01f)
        {
            yield break;
        }

        var way = (to - from) / length;
        var aside = new Vector2(-way.Y, way.X) * 0.08f;
        var steps = Math.Max(1, (int)MathF.Ceiling(length));
        var start = IsFree(0) ? 0f : -1;
        for (var i = 1; i <= steps; i++)
        {
            var (before, here) = ((i - 1) * length / steps, i * length / steps);
            if (IsFree(here) == start >= 0)
            {
                continue;
            }

            // finds the crossing of the two roads within a centimeter, or the kerb would stand out into one of them
            var isFree = start >= 0;
            for (var pass = 0; pass < 7; pass++)
            {
                var middle = (before + here) / 2;
                (before, here) = IsFree(middle) == isFree ? (middle, here) : (before, middle);
            }

            if (isFree)
            {
                yield return (from + (way * start), from + (way * here));
            }

            start = isFree ? -1 : before;
        }

        if (start >= 0)
        {
            yield return (from + (way * start), to);
        }

        bool IsFree(float along)
        {
            return !IsRoad(from + (way * along) + aside);
        }
    }

    private static Point GetKey(Vector2 place)
    {
        return new Point((int)MathF.Floor(place.X / CellSize), (int)MathF.Floor(place.Y / CellSize));
    }
}
