using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// A road as a line of close points.
/// </summary>
public sealed record Road(string Name, IReadOnlyList<Vector2> Points, float HalfWidth, bool IsClosed = false)
{
    public Vector2 GetForward(int index)
    {
        var (before, after) = IsClosed
            ? (Points[(index + Points.Count - 1) % Points.Count], Points[(index + 1) % Points.Count])
            : (Points[Math.Max(0, index - 1)], Points[Math.Min(Points.Count - 1, index + 1)]);
        return Vector2.Normalize(after - before);
    }

    public Vector2 GetRight(int index)
    {
        var forward = GetForward(index);
        return new Vector2(-forward.Y, forward.X);
    }
}

/// <summary>
/// The nearest place on a road.
/// </summary>
public readonly record struct RoadPlace(Road Road, int Index, Vector2 Point, float Distance);

/// <summary>
/// The roads of the city: straight streets in the old town, and a fast ring around it, along the harbour and through the park.
/// </summary>
public static class Streets
{
    /// <summary>
    /// Gets the width of the pavement, up to the wall that a car cannot cross.
    /// </summary>
    public const float Pavement = 4.5f;

    public const float Spacing = 4;

    /// <summary>
    /// Gets where the park begins, to the north.
    /// </summary>
    public const float ParkLine = -215;

    private const float StreetHalfWidth = 7;
    private const float RingHalfWidth = 8.5f;
    private const float CellSize = 40;

    private static readonly Vector2[] s_ring =
    [
        new(-430, 0), new(-412, 200), new(-300, 318), new(-60, 338), new(150, 332), new(330, 300), new(428, 190), new(432, 40), new(392, -110),
        new(455, -240), new(372, -362), new(235, -330), new(110, -412), new(-60, -345), new(-210, -422), new(-362, -352), new(-436, -170)
    ];

    private static readonly Dictionary<Point, List<(Road Road, int Index)>> s_cells = [];

    static Streets()
    {
        Ring = new Road("Ring", Smooth(s_ring), RingHalfWidth, true);
        var roads = new List<Road> { Ring };
        roads.AddRange(new[] { -240f, 0, 240 }.Select(x => CreateStreet($"Street {x}", new Vector2(x, x == 0 ? FindRing(x, -1) : -180), new Vector2(x, FindRing(x, 1)))));
        roads.AddRange(new[] { -120f, 120 }.Select(x => CreateStreet($"Street {x}", new Vector2(x, -180), new Vector2(x, 180))));
        roads.AddRange(new[] { -60f, 60 }.Select(z => CreateStreet($"Avenue {z}", new Vector2(FindSide(z, -1), z), new Vector2(FindSide(z, 1), z))));
        roads.AddRange(new[] { -180f, 180 }.Select(z => CreateStreet($"Avenue {z}", new Vector2(-240, z), new Vector2(240, z))));
        All = roads;
        foreach (var road in roads)
        {
            for (var i = 0; i < road.Points.Count; i++)
            {
                var cell = GetCell(road.Points[i]);
                if (!s_cells.TryGetValue(cell, out var places))
                {
                    s_cells[cell] = places = [];
                }

                places.Add((road, i));
            }
        }
    }

    public static IReadOnlyList<Road> All { get; }

    public static Road Ring { get; }

    /// <summary>
    /// Finds the nearest place of each road around a position.
    /// </summary>
    public static IEnumerable<RoadPlace> FindAround(Vector2 position)
    {
        var center = GetCell(position);
        var nearest = new Dictionary<Road, RoadPlace>(ReferenceEqualityComparer.Instance);
        for (var x = center.X - 1; x <= center.X + 1; x++)
        {
            for (var y = center.Y - 1; y <= center.Y + 1; y++)
            {
                if (!s_cells.TryGetValue(new Point(x, y), out var places))
                {
                    continue;
                }

                foreach (var (road, index) in places)
                {
                    var distance = Vector2.Distance(road.Points[index], position);
                    if (!nearest.TryGetValue(road, out var known) || distance < known.Distance)
                    {
                        nearest[road] = new RoadPlace(road, index, road.Points[index], distance);
                    }
                }
            }
        }

        return nearest.Values.Select(place => Refine(place, position));
    }

    /// <summary>
    /// Gets how far a position is outside the asphalt. It is negative on a road.
    /// </summary>
    public static float GetExcess(Vector2 position)
    {
        return FindAround(position).Select(place => place.Distance - place.Road.HalfWidth).DefaultIfEmpty(CellSize).Min();
    }

    /// <summary>
    /// Finds the move that brings a position back between the walls, or nothing when it is already there.
    /// </summary>
    public static Vector2? FindWayBack(Vector2 position, float radius)
    {
        RoadPlace? best = null;
        var least = float.PositiveInfinity;
        foreach (var place in FindAround(position))
        {
            var excess = place.Distance - place.Road.HalfWidth - Pavement + radius;
            if (excess < least)
            {
                (best, least) = (place, excess);
            }
        }

        return best is { } nearest && least > 0 ? Vector2.Normalize(nearest.Point - position) * least : null;
    }

    /// <summary>
    /// Follows a road from the place nearest to one point to the place nearest to another, on the shorter side or the longer one of a ring.
    /// </summary>
    public static IEnumerable<Vector2> Follow(Road road, Vector2 from, Vector2 to, bool isBackward = false)
    {
        var (first, last) = (FindIndex(road, from), FindIndex(road, to));
        var step = isBackward ? -1 : 1;
        for (var i = first; i != last; i = (i + step + road.Points.Count) % road.Points.Count)
        {
            yield return road.Points[i];
        }

        yield return road.Points[last];
    }

    private static int FindIndex(Road road, Vector2 position)
    {
        return Enumerable.Range(0, road.Points.Count).MinBy(i => Vector2.DistanceSquared(road.Points[i], position));
    }

    /// <summary>
    /// Measures the distance to the line between the points, because the points alone would make a wall with teeth.
    /// </summary>
    private static RoadPlace Refine(RoadPlace place, Vector2 position)
    {
        var (road, index) = (place.Road, place.Index);
        var count = road.Points.Count;
        var best = place;
        foreach (var next in new[] { index - 1, index + 1 })
        {
            if (!road.IsClosed && (next < 0 || next >= count))
            {
                continue;
            }

            var side = road.Points[(next + count) % count] - place.Point;
            var share = MathHelper.Clamp(Vector2.Dot(position - place.Point, side) / side.LengthSquared(), 0, 1);
            var point = place.Point + (side * share);
            var distance = Vector2.Distance(point, position);
            best = distance < best.Distance ? best with { Point = point, Distance = distance } : best;
        }

        return best;
    }

    private static Point GetCell(Vector2 position)
    {
        return new Point((int)MathF.Floor(position.X / CellSize), (int)MathF.Floor(position.Y / CellSize));
    }

    private static Road CreateStreet(string name, Vector2 from, Vector2 to)
    {
        var count = (int)MathF.Round(Vector2.Distance(from, to) / Spacing);
        return new Road(name, [.. Enumerable.Range(0, count + 1).Select(i => Vector2.Lerp(from, to, i / (float)count))], StreetHalfWidth);
    }

    /// <summary>
    /// Finds where the ring crosses a line to the north or to the south.
    /// </summary>
    private static float FindRing(float x, int side)
    {
        return Ring.Points.Where(point => MathF.Sign(point.Y) == side).MinBy(point => MathF.Abs(point.X - x)).Y;
    }

    private static float FindSide(float z, int side)
    {
        return Ring.Points.Where(point => MathF.Sign(point.X) == side).MinBy(point => MathF.Abs(point.Y - z)).X;
    }

    private static List<Vector2> Smooth(Vector2[] corners)
    {
        var dense = new List<Vector2>();
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b, c, d) = (corners[(i + corners.Length - 1) % corners.Length], corners[i], corners[(i + 1) % corners.Length], corners[(i + 2) % corners.Length]);
            dense.AddRange(Enumerable.Range(0, 200).Select(j => Vector2.CatmullRom(a, b, c, d, j / 200f)));
        }

        return Lines.Resample(dense, Spacing, true);
    }
}
