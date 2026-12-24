using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Works on closed outlines.
/// </summary>
public static class Polygon
{
    /// <summary>
    /// Gets the area, which is positive when the points turn from X to Y.
    /// </summary>
    public static float GetArea(IReadOnlyList<Vector2> points)
    {
        return Enumerable.Range(0, points.Count).Sum(i => Cross(points[i], points[(i + 1) % points.Count])) / 2;
    }

    public static bool Contains(IReadOnlyList<Vector2> points, Vector2 place)
    {
        var isInside = false;
        for (var i = 0; i < points.Count; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Count]);
            if (a.Y > place.Y != b.Y > place.Y && place.X < ((b.X - a.X) * (place.Y - a.Y) / (b.Y - a.Y)) + a.X)
            {
                isInside = !isInside;
            }
        }

        return isInside;
    }

    /// <summary>
    /// Cuts an outline into triangles, one ear after the other. Gives the numbers of their corners.
    /// </summary>
    public static List<int> Triangulate(IReadOnlyList<Vector2> points)
    {
        var left = Enumerable.Range(0, points.Count).ToList();
        if (GetArea(points) < 0)
        {
            left.Reverse();
        }

        var result = new List<int>();
        while (left.Count > 3)
        {
            var ear = Enumerable.Range(0, left.Count).FirstOrDefault(i => IsEar(points, left, i), -1);
            // gives up on an outline that crosses itself, and keeps what is found
            if (ear < 0)
            {
                return result;
            }

            result.AddRange([left[(ear + left.Count - 1) % left.Count], left[ear], left[(ear + 1) % left.Count]]);
            left.RemoveAt(ear);
        }

        result.AddRange(left);
        return result;
    }

    private static bool IsEar(IReadOnlyList<Vector2> points, List<int> left, int index)
    {
        var (before, here, after) = (left[(index + left.Count - 1) % left.Count], left[index], left[(index + 1) % left.Count]);
        var (a, b, c) = (points[before], points[here], points[after]);
        // accepts a flat corner, which many walls of the map have
        return Cross(b - a, c - b) >= 0 && left.All(i => i == before || i == here || i == after || !IsInside(points[i], a, b, c));
    }

    private static bool IsInside(Vector2 place, Vector2 a, Vector2 b, Vector2 c)
    {
        return Cross(b - a, place - a) > 0 && Cross(c - b, place - b) > 0 && Cross(a - c, place - c) > 0;
    }

    private static float Cross(Vector2 a, Vector2 b)
    {
        return (a.X * b.Y) - (a.Y * b.X);
    }
}
